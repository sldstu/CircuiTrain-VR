"""Make detailed, lighter derivatives of the owner's Tripo environment props.

Run with Blender's background Python:
    blender --background --factory-startup --python Tools/EnvironmentPipeline/optimize_props.py -- \
        <source.glb> <output.glb> <target_triangles> <texture_size> <height_m> [<review.png>]

The source GLB is never modified. The prop is scaled to its real height (metres), rebuilt as an even voxel
surface, reduced by edge collapse to the target triangle count, given a fresh UV layout, and the source's colour,
roughness/metal and surface detail are baked onto it from the full-detail original (Tripo's
own UV islands are too small to survive the reduction). A JSON report is written next to the
output, and an optional review render shows the result from the front three-quarter view.
"""
import bpy
import json
import math
import os
import sys
import time
from mathutils import Vector

args = sys.argv[sys.argv.index("--") + 1:]
source_path, output, target, size, height = args[0], args[1], int(args[2]), int(args[3]), float(args[4])
review = args[5] if len(args) > 5 else None
started = time.time()


def select(obj):
    for o in bpy.context.scene.objects:
        o.select_set(o == obj)
    bpy.context.view_layer.objects.active = obj


def triangles(o):
    return sum(len(p.vertices) - 2 for p in o.data.polygons)


bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=source_path)
meshes = [o for o in bpy.context.scene.objects if o.type == "MESH"]
for o in bpy.context.scene.objects:
    o.select_set(o in meshes)
bpy.context.view_layer.objects.active = meshes[0]
if len(meshes) > 1:
    bpy.ops.object.join()
source = bpy.context.view_layer.objects.active
world = source.matrix_world.copy()
source.parent = None
source.matrix_world = world
select(source)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

# Real size, standing on its base, centred on its footprint.
lo = Vector([min(v.co[k] for v in source.data.vertices) for k in range(3)])
hi = Vector([max(v.co[k] for v in source.data.vertices) for k in range(3)])
scale = height / (hi.z - lo.z)
offset = Vector(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z))
for v in source.data.vertices:
    v.co = (v.co - offset) * scale
source.data.update()
source.name = "FullDetailSource"
largest_extent = max(hi - lo) * scale
before = triangles(source)

low = source.copy()
low.data = source.data.copy()
bpy.context.collection.objects.link(low)
name = os.path.splitext(os.path.basename(output))[0]
low.name = name
low.data.name = name
select(low)
# Rebuild an even surface first: Tripo's raw triangles reduce into slivers whose texture islands
# are too small to hold colour. The voxel size keeps every board, rod and strand of the prop.
low.data.remesh_voxel_size = largest_extent / 420
low.data.use_remesh_preserve_volume = True
bpy.ops.object.voxel_remesh()
if triangles(low) > target:
    mod = low.modifiers.new("Reduce", "DECIMATE")
    mod.decimate_type = "COLLAPSE"
    mod.ratio = target / triangles(low)
    mod.use_collapse_triangulate = True
    bpy.ops.object.modifier_apply(modifier=mod.name)
after = triangles(low)
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.select_all(action="SELECT")
bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=0.004)
bpy.ops.object.mode_set(mode="OBJECT")
bpy.ops.object.shade_smooth_by_angle(angle=math.radians(40))

# Bake the full-detail surface onto the reduced one.
material = bpy.data.materials.new(name + "_Baked")
material.use_nodes = True
low.data.materials.clear()
low.data.materials.append(material)
tree = material.node_tree
tree.nodes.clear()
out = tree.nodes.new("ShaderNodeOutputMaterial")
bsdf = tree.nodes.new("ShaderNodeBsdfPrincipled")
tree.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
original = source.data.materials[0]
nodes = original.node_tree.nodes
original_output = next(n for n in nodes if n.type == "OUTPUT_MATERIAL")
original_socket = original_output.inputs["Surface"].links[0].from_socket
images = {}
for n in nodes:
    if n.type == "TEX_IMAGE" and n.image:
        lower = n.image.name.lower()
        role = "Normal" if "normal" in lower else ("BaseColor" if "base" in lower or "color" in lower else "RoughMetal")
        images[role] = n
emission = nodes.new("ShaderNodeEmission")
scene = bpy.context.scene
scene.render.engine = "CYCLES"
scene.cycles.samples = 8
scene.cycles.device = "CPU"
largest = max(hi - lo) * scale
scene.render.bake.use_selected_to_active = True
scene.render.bake.cage_extrusion = largest * 0.028
scene.render.bake.max_ray_distance = largest * 0.07
scene.render.bake.margin = 6
baked = {}
for role in ["BaseColor", "RoughMetal", "Normal"]:
    if role != "Normal" and role not in images:
        continue
    image = bpy.data.images.new(name + "_" + role, width=size, height=size, alpha=False)
    if role != "BaseColor":
        image.colorspace_settings.name = "Non-Color"
    tex = tree.nodes.new("ShaderNodeTexImage")
    tex.image = image
    for n in tree.nodes:
        n.select = False
    tex.select = True
    tree.nodes.active = tex
    if role != "Normal":
        original.node_tree.links.new(images[role].outputs["Color"], emission.inputs["Color"])
        original.node_tree.links.new(emission.outputs[0], original_output.inputs["Surface"])
    else:
        original.node_tree.links.new(original_socket, original_output.inputs["Surface"])
    select(low)
    source.select_set(True)
    bpy.context.view_layer.objects.active = low
    print("BAKE", name, role, flush=True)
    bpy.ops.object.bake(type="NORMAL" if role == "Normal" else "EMIT")
    image.pack()
    baked[role] = tex
tree.links.new(baked["BaseColor"].outputs["Color"], bsdf.inputs["Base Color"])
normal = tree.nodes.new("ShaderNodeNormalMap")
tree.links.new(baked["Normal"].outputs["Color"], normal.inputs["Color"])
tree.links.new(normal.outputs["Normal"], bsdf.inputs["Normal"])
if "RoughMetal" in baked:
    # glTF's metallic-roughness layout: green is roughness, blue is metal.
    split = tree.nodes.new("ShaderNodeSeparateColor")
    tree.links.new(baked["RoughMetal"].outputs["Color"], split.inputs[0])
    tree.links.new(split.outputs["Green"], bsdf.inputs["Roughness"])
    tree.links.new(split.outputs["Blue"], bsdf.inputs["Metallic"])
bpy.data.objects.remove(source, do_unlink=True)

dims = list(low.dimensions)
os.makedirs(os.path.dirname(output), exist_ok=True)
select(low)
bpy.ops.export_scene.gltf(filepath=output, export_format="GLB", use_selection=True, export_image_format="AUTO")

if review:
    scene.render.engine = "BLENDER_EEVEE_NEXT" if "BLENDER_EEVEE_NEXT" in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items] else "BLENDER_EEVEE"
    scene.render.resolution_x = 900
    scene.render.resolution_y = 700
    world_data = bpy.data.worlds.new("Review")
    world_data.use_nodes = True
    world_data.node_tree.nodes["Background"].inputs[0].default_value = (0.75, 0.75, 0.78, 1)
    scene.world = world_data
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
    sun.data.energy = 3.0
    sun.rotation_euler = (math.radians(50), 0, math.radians(30))
    scene.collection.objects.link(sun)
    centre = Vector((0, 0, dims[2] / 2))
    reach = max(dims)
    cam = bpy.data.objects.new("Camera", bpy.data.cameras.new("Camera"))
    scene.collection.objects.link(cam)
    scene.camera = cam
    cam.location = (reach * 1.3, -reach * 1.6, dims[2] / 2 + reach * 0.8)
    cam.rotation_euler = (centre - cam.location).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = review
    bpy.ops.render.render(write_still=True)

report = {"source": source_path.replace("\\", "/"), "output": os.path.basename(output), "triangles_before": before, "triangles_after": after,
          "texture_size": size, "height_m": height, "dimensions_m": [round(d, 4) for d in dims],
          "method": "Voxel surface rebuild, edge-collapse reduction, smart UV unwrap, selected-to-active base colour, roughness/metal and normal bake",
          "seconds": round(time.time() - started, 1)}
with open(os.path.splitext(output)[0] + ".json", "w") as f:
    json.dump(report, f, indent=2)
print("REPORT", json.dumps(report))
