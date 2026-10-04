using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using CircuiTrain.Training;
using CircuiTrain.Tutorial;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace CircuiTrain.EditorTools
{
    /// <summary>Publishes reversible, articulated derivatives into the actual saved Main workshop.</summary>
    [InitializeOnLoad]
    public static class ToolPracticeAssetBuilder
    {
        const string Request = "Temp/circuitrain-hands-on-art.request";
        const string Report = "Temp/circuitrain-hands-on-art.txt";
        const string Folder = "Assets/_CircuiTrain/Art/Tools/Practice";
        const string PliersSource = "Assets/_CircuiTrain/Prefabs/Tools/Pliers/10307_Pilers_v2_Max2011_it2.obj";
        const string CutterSource = "Assets/_CircuiTrain/Prefabs/Tools/WireCutter_Simple.glb";
        static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        static ToolPracticeAssetBuilder() { EditorApplication.update += Poll; }
        static void Poll()
        {
            if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.Delete(Request);
            try { Publish(); }
            catch (Exception ex) { File.WriteAllText(Report, "FAILED " + DateTime.UtcNow.ToString("O") + "\n" + ex); Debug.LogException(ex); }
        }

        [MenuItem("CircuiTrain/Training/Publish Main Hands-On Tool Art")]
        public static void Publish()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.sceneCount != 1)
                throw new InvalidOperationException("Open only saved Main in Edit Mode before publishing tool art.");
            var scene = SceneManager.GetSceneAt(0);
            if (scene.path != TrainingShellMigration.MainPath || scene.isDirty)
                throw new InvalidOperationException("Save Main before publishing tool art. No unsaved scene edits were changed.");
            var room = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MainWorkshopExperience>(true)).Single();
            var tools = new SerializedObject(room).FindProperty("tools");
            if (tools.arraySize != 4) throw new InvalidOperationException("Main must have its four authored tool targets.");
            EnsureFolder(Folder);
            Directory.CreateDirectory("Temp/TrainingBackups");
            string backup = "Temp/TrainingBackups/Main-before-hands-on-art-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N") + ".unity";
            File.Copy(scene.path, backup, false);
            var pliers = BuildPliers();
            var stripper = BuildStripper();
            ReplaceVisual((FocusTarget)tools.GetArrayElementAtIndex(2).objectReferenceValue, pliers);
            ReplaceVisual((FocusTarget)tools.GetArrayElementAtIndex(3).objectReferenceValue, stripper);
            WriteProvenance();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save Main after publishing tool art. Backup: " + backup);
            File.WriteAllText(Report, "SAVED " + DateTime.UtcNow.ToString("O") + "\n" + scene.path + "\nBackup: " + backup +
                "\nPliers retain the original five geometry components and UVs, split into two moving arms plus pivot." +
                "\nStripper reuses the supplied red handles and replaces the diagonal cutting head with authored paired notched jaws." +
                "\nWorking end is PracticeToolArticulation.Tip; SetGrip controls jaw closure only. Derivatives await art/technical review.\n");
        }

        static GameObject BuildPliers()
        {
            var obj = ReadObj(PliersSource);
            var parts = Components(obj);
            if (parts.Count != 5) throw new InvalidOperationException("Original pliers topology changed; expected five disconnected components.");
            float scale = .34f / 21.1144f;
            Vector3 Convert(Vector3 p) => new Vector3(p.y, -p.x - .0409f, p.z) * scale;
            var pivot = Convert(new Vector3(-5.24875f, -.40675f, .06965f));
            var material = Material("Pliers_Source", new Color(.8f, .8f, .8f),
                AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_CircuiTrain/Prefabs/Tools/Pliers/10307_Pilers_v1_Max2011_diffuse.jpg"), .25f, .28f);
            var root = new GameObject("Pliers - articulated supplied geometry");
            try
            {
                var armA = Child(root.transform, "Positive handle and lower jaw", pivot);
                var armB = Child(root.transform, "Negative handle and upper jaw", pivot);
                for (int i = 0; i < parts.Count; i++)
                {
                    var part = parts[i];
                    int first = part.SelectMany(f => f).Min(v => v.Position);
                    bool pin = first == 17736;
                    bool positiveArm = first == 1634 || first == 3268;
                    if (!new[] { 0, 1634, 3268, 11558, 17736 }.Contains(first))
                        throw new InvalidOperationException("Pliers source component identifiers changed.");
                    var mesh = ObjMesh(obj, part, p => Convert(p) - (pin ? Vector3.zero : pivot),
                        n => new Vector3(n.y, -n.x, n.z));
                    mesh = SaveMesh(mesh, "Pliers_Part_" + first);
                    Render(pin ? root.transform : positiveArm ? armA : armB, "Supplied part " + first, mesh, material);
                }
                var tip = Child(root.transform, "Working contact", Convert(new Vector3(-10.1f, .0164f, 0)));
                root.AddComponent<PracticeToolArticulation>().Configure(tip, armA, armB, -5f, 5f);
                return PrefabUtility.SaveAsPrefabAsset(root, Folder + "/Pliers_Practice.prefab");
            }
            finally { Object.DestroyImmediate(root); }
        }

        static GameObject BuildStripper()
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(CutterSource);
            if (source == null) throw new InvalidOperationException("Missing supplied handle source.");
            var filters = source.GetComponentsInChildren<MeshFilter>(true);
            var handles = filters.Where(f => f.sharedMesh.vertexCount == 160).ToArray();
            if (handles.Length != 2) throw new InvalidOperationException("Expected the two supplied red handle meshes, each with 160 vertices.");
            var full = filters.SelectMany(f => f.sharedMesh.vertices.Select(v => source.transform.worldToLocalMatrix.MultiplyPoint3x4(f.transform.localToWorldMatrix.MultiplyPoint3x4(v)))).ToArray();
            Vector3 min = full.Aggregate(Vector3.Min), max = full.Aggregate(Vector3.Max), center = (min + max) * .5f;
            int[] axes = Enumerable.Range(0, 3).OrderByDescending(a => max[a] - min[a]).ToArray();
            int lengthAxis = axes[0], widthAxis = axes[1], depthAxis = axes[2];
            var handlePoints = handles.SelectMany(f => f.sharedMesh.vertices.Select(v => source.transform.worldToLocalMatrix.MultiplyPoint3x4(f.transform.localToWorldMatrix.MultiplyPoint3x4(v)))).ToArray();
            float direction = handlePoints.Average(p => p[lengthAxis]) < center[lengthAxis] ? 1 : -1;
            float scale = .32f / (max[lengthAxis] - min[lengthAxis]);
            Vector3 Map(Vector3 p) => new Vector3(p[widthAxis] - center[widthAxis], (p[lengthAxis] - center[lengthAxis]) * direction, p[depthAxis] - center[depthAxis]) * scale;
            Vector3 MapDirection(Vector3 p) => new Vector3(p[widthAxis], p[lengthAxis] * direction, p[depthAxis]);
            var root = new GameObject("Wire stripper - supplied handles and authored notched jaws");
            try
            {
                var pivot = new Vector3(0, .045f, 0);
                var left = Child(root.transform, "Left grip and stripping jaw", pivot);
                var right = Child(root.transform, "Right grip and stripping jaw", pivot);
                for (int i = 0; i < handles.Length; i++)
                {
                    var filter = handles[i];
                    Matrix4x4 matrix = source.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                    var vertices = filter.sharedMesh.vertices.Select(v => Map(matrix.MultiplyPoint3x4(v)) - pivot).ToArray();
                    var normals = filter.sharedMesh.normals.Select(n => MapDirection(matrix.MultiplyVector(n)).normalized).ToArray();
                    var mesh = Object.Instantiate(filter.sharedMesh);
                    mesh.vertices = vertices; mesh.normals = normals;
                    // A coordinate reflection changes handedness; reverse the winding with it.
                    var basisX = MapDirection(matrix.MultiplyVector(Vector3.right));
                    var basisY = MapDirection(matrix.MultiplyVector(Vector3.up));
                    var basisZ = MapDirection(matrix.MultiplyVector(Vector3.forward));
                    if (Vector3.Dot(Vector3.Cross(basisX, basisY), basisZ) < 0) {
                        var triangles = mesh.triangles;
                        for (int t = 0; t < triangles.Length; t += 3) { int swap = triangles[t]; triangles[t] = triangles[t + 1]; triangles[t + 1] = swap; }
                        mesh.triangles = triangles;
                    }
                    mesh.RecalculateBounds(); mesh.RecalculateTangents();
                    var original = filter.GetComponent<Renderer>().sharedMaterial;
                    var texture = original.HasProperty("_BaseMap") ? original.GetTexture("_BaseMap") : original.mainTexture;
                    var handleMaterial = Material("Stripper_SuppliedHandle", Color.white, texture, .05f, .25f);
                    Render(vertices.Average(v => v.x) < 0 ? left : right, "Supplied red handle " + i, SaveMesh(mesh, "Stripper_Handle_" + i), handleMaterial);
                }
                var steel = Material("Stripper_JawSteel", new Color(.55f, .61f, .65f), null, .7f, .42f);
                Render(left, "Authored left stripping jaw", SaveMesh(Jaw(-1, pivot), "Stripper_LeftJaw"), steel);
                Render(right, "Authored right stripping jaw", SaveMesh(Jaw(1, pivot), "Stripper_RightJaw"), steel);
                // Distinct open pose. Closure brings the paired half-round notches together.
                left.localRotation = Quaternion.Euler(0, 0, 8);
                right.localRotation = Quaternion.Euler(0, 0, -8);
                var tip = Child(root.transform, "Working contact - middle notch", new Vector3(0, .108f, 0));
                root.AddComponent<PracticeToolArticulation>().Configure(tip, left, right, -8, 8);
                return PrefabUtility.SaveAsPrefabAsset(root, Folder + "/WireStripper_Practice.prefab");
            }
            finally { Object.DestroyImmediate(root); }
        }

        // A continuous extruded steel outline, with five genuinely concave half-round cutouts.
        // These are authored gameplay proportions, not a claimed commercial gauge specification.
        static Mesh Jaw(int side, Vector3 pivot)
        {
            var outline = new List<Vector2> { new Vector2(0, .042f), new Vector2(.022f, .043f), new Vector2(.030f, .066f),
                new Vector2(.030f, .147f), new Vector2(.023f, .159f), new Vector2(0, .159f) };
            float[] centers = { .138f, .123f, .108f, .093f, .078f };
            float[] radii = { .0025f, .0031f, .0037f, .0043f, .0049f };
            for (int n = 0; n < centers.Length; n++)
            {
                outline.Add(new Vector2(0, centers[n] + radii[n]));
                for (int s = 1; s <= 10; s++) {
                    float angle = Mathf.PI * s / 10f;
                    outline.Add(new Vector2(Mathf.Sin(angle) * radii[n], centers[n] + Mathf.Cos(angle) * radii[n]));
                }
            }
            outline = outline.Select(p => new Vector2(p.x * side, p.y)).ToList();
            if (SignedArea(outline) < 0) outline.Reverse();
            var face = Triangulate(outline);
            var vertices = new List<Vector3>(); var normals = new List<Vector3>(); var uv = new List<Vector2>(); var triangles = new List<int>();
            void Vertex(Vector3 p, Vector3 normal) { vertices.Add(p - pivot); normals.Add(normal); uv.Add(new Vector2(p.x * 12f, p.y * 6f)); }
            int count = outline.Count;
            foreach (var p in outline) Vertex(new Vector3(p.x, p.y, .004f), Vector3.forward);
            foreach (var p in outline) Vertex(new Vector3(p.x, p.y, -.004f), Vector3.back);
            for (int t = 0; t < face.Count; t += 3) {
                triangles.AddRange(new[] { face[t], face[t + 1], face[t + 2], count + face[t + 2], count + face[t + 1], count + face[t] });
            }
            for (int a = 0; a < count; a++) {
                var p = outline[a]; var q = outline[(a + 1) % count];
                var normal = new Vector3(q.y - p.y, p.x - q.x, 0).normalized;
                int start = vertices.Count;
                Vertex(new Vector3(p.x, p.y, .004f), normal); Vertex(new Vector3(p.x, p.y, -.004f), normal);
                Vertex(new Vector3(q.x, q.y, -.004f), normal); Vertex(new Vector3(q.x, q.y, .004f), normal);
                triangles.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
            }
            var mesh = new Mesh(); mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetUVs(0, uv); mesh.SetTriangles(triangles, 0); mesh.RecalculateBounds(); mesh.RecalculateTangents(); return mesh;
        }

        static float SignedArea(IReadOnlyList<Vector2> p) { float sum = 0; for (int i = 0; i < p.Count; i++) { var q = p[(i + 1) % p.Count]; sum += p[i].x * q.y - q.x * p[i].y; } return sum * .5f; }
        static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
        static List<int> Triangulate(IReadOnlyList<Vector2> points)
        {
            var remaining = Enumerable.Range(0, points.Count).ToList(); var triangles = new List<int>();
            while (remaining.Count > 3) {
                bool found = false;
                for (int i = 0; i < remaining.Count; i++) {
                    int a = remaining[(i + remaining.Count - 1) % remaining.Count], b = remaining[i], c = remaining[(i + 1) % remaining.Count];
                    if (Cross(points[b] - points[a], points[c] - points[b]) <= .00000001f) continue;
                    bool inside = remaining.Any(p => p != a && p != b && p != c &&
                        Cross(points[b] - points[a], points[p] - points[a]) >= 0 &&
                        Cross(points[c] - points[b], points[p] - points[b]) >= 0 &&
                        Cross(points[a] - points[c], points[p] - points[c]) >= 0);
                    if (inside) continue;
                    triangles.AddRange(new[] { a, b, c }); remaining.RemoveAt(i); found = true; break;
                }
                if (!found) throw new InvalidOperationException("Could not triangulate the stripping-jaw outline.");
            }
            triangles.AddRange(remaining); return triangles;
        }

        static void ReplaceVisual(FocusTarget target, GameObject prefab)
        {
            var original = target.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled).ToArray();
            if (original.Length == 0) throw new InvalidOperationException("Target has no visible model: " + target.name);
            var oldBounds = original[0].bounds; foreach (var r in original.Skip(1)) oldBounds.Encapsulate(r.bounds);
            var children = target.transform.Cast<Transform>().Where(t => t.GetComponentsInChildren<Renderer>(true).Length != 0).ToArray();
            foreach (var child in children) Object.DestroyImmediate(child.gameObject);
            var art = (GameObject)PrefabUtility.InstantiatePrefab(prefab, target.transform);
            Bounds Bounds() { var rs = art.GetComponentsInChildren<Renderer>(true); var b = rs[0].bounds; foreach (var r in rs.Skip(1)) b.Encapsulate(r.bounds); return b; }
            var bounds = Bounds(); art.transform.localScale *= .34f / Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            bounds = Bounds(); art.transform.position += oldBounds.center - bounds.center;
            bounds = Bounds();
            var collider = target.GetComponent<BoxCollider>();
            if (collider != null) {
                var local = new Bounds(target.transform.InverseTransformPoint(bounds.center), Vector3.zero);
                for (int i = 0; i < 8; i++) local.Encapsulate(target.transform.InverseTransformPoint(bounds.center + Vector3.Scale(bounds.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1))));
                collider.center = local.center; collider.size = local.size * 1.12f;
            }
            PrefabUtility.RecordPrefabInstancePropertyModifications(art.transform);
        }

        struct ObjIndex { public int Position, Uv, Normal; }
        sealed class ObjData { public readonly List<Vector3> Vertices = new List<Vector3>(), Normals = new List<Vector3>(); public readonly List<Vector2> Uv = new List<Vector2>(); public readonly List<ObjIndex[]> Faces = new List<ObjIndex[]>(); }
        static ObjData ReadObj(string path)
        {
            var data = new ObjData();
            foreach (string line in File.ReadLines(path)) {
                var p = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries); if (p.Length == 0) continue;
                float Number(int i) => float.Parse(p[i], Invariant);
                if (p[0] == "v") data.Vertices.Add(new Vector3(Number(1), Number(2), Number(3)));
                else if (p[0] == "vn") data.Normals.Add(new Vector3(Number(1), Number(2), Number(3)));
                else if (p[0] == "vt") data.Uv.Add(new Vector2(Number(1), Number(2)));
                else if (p[0] == "f") data.Faces.Add(p.Skip(1).Select(token => { var x = token.Split('/'); return new ObjIndex { Position = int.Parse(x[0], Invariant) - 1, Uv = int.Parse(x[1], Invariant) - 1, Normal = int.Parse(x[2], Invariant) - 1 }; }).ToArray());
            }
            return data;
        }
        static List<List<ObjIndex[]>> Components(ObjData data)
        {
            var parents = Enumerable.Range(0, data.Vertices.Count).ToArray();
            int Root(int v) { while (parents[v] != v) { parents[v] = parents[parents[v]]; v = parents[v]; } return v; }
            foreach (var face in data.Faces) { int root = Root(face[0].Position); foreach (var index in face.Skip(1)) parents[Root(index.Position)] = root; }
            return data.Faces.GroupBy(f => Root(f[0].Position)).Select(g => g.ToList()).ToList();
        }
        static Mesh ObjMesh(ObjData data, IEnumerable<ObjIndex[]> faces, Func<Vector3, Vector3> point, Func<Vector3, Vector3> normal)
        {
            var indexMap = new Dictionary<ObjIndex, int>(); var vertices = new List<Vector3>(); var normals = new List<Vector3>(); var uv = new List<Vector2>(); var triangles = new List<int>();
            int Index(ObjIndex value) {
                if (indexMap.TryGetValue(value, out int i)) return i;
                i = vertices.Count; indexMap.Add(value, i); vertices.Add(point(data.Vertices[value.Position])); normals.Add(normal(data.Normals[value.Normal]).normalized); uv.Add(data.Uv[value.Uv]); return i;
            }
            foreach (var face in faces) for (int i = 1; i < face.Length - 1; i++) triangles.AddRange(new[] { Index(face[0]), Index(face[i]), Index(face[i + 1]) });
            var mesh = new Mesh { indexFormat = vertices.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetUVs(0, uv); mesh.SetTriangles(triangles, 0); mesh.RecalculateBounds(); mesh.RecalculateTangents(); return mesh;
        }
        static Transform Child(Transform parent, string name, Vector3 position) { var child = new GameObject(name).transform; child.SetParent(parent, false); child.localPosition = position; return child; }
        static void Render(Transform parent, string name, Mesh mesh, Material material) { var child = Child(parent, name, Vector3.zero); child.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh; child.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material; }
        static Mesh SaveMesh(Mesh mesh, string name) {
            mesh.name = name; string path = Folder + "/" + name + ".asset"; var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null) { AssetDatabase.CreateAsset(mesh, path); return mesh; }
            EditorUtility.CopySerialized(mesh, existing); Object.DestroyImmediate(mesh); EditorUtility.SetDirty(existing); return existing;
        }
        static Material Material(string name, Color color, Texture texture, float metallic, float smoothness) {
            string path = Folder + "/" + name + ".mat"; var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null) { material = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(material, path); }
            material.SetColor("_BaseColor", color); material.SetTexture("_BaseMap", texture); material.SetFloat("_Metallic", metallic); material.SetFloat("_Smoothness", smoothness); EditorUtility.SetDirty(material); return material;
        }
        static void EnsureFolder(string path) { if (AssetDatabase.IsValidFolder(path)) return; string parent = Path.GetDirectoryName(path).Replace('\\', '/'); EnsureFolder(parent); AssetDatabase.CreateFolder(parent, Path.GetFileName(path)); }
        static string Hash(string path) { using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-", "").ToLowerInvariant(); }
        static void WriteProvenance()
        {
            File.WriteAllText(Folder + "/AssetProvenance.md", "# Hands-on tool art derivatives\n\nGenerated by ToolPracticeAssetBuilder from owner-supplied source geometry. Original files are preserved.\n\n" +
                "- Pliers source: `" + PliersSource + "`; SHA-256 `" + Hash(PliersSource) + "`. Original five disconnected components, original UVs and texture; geometry is repositioned into two moving arm assemblies plus a fixed hinge. This remains the supplied combination-style tool appearance.\n" +
                "- Stripper handle source: `" + CutterSource + "`; SHA-256 `" + Hash(CutterSource) + "`. Only the two original red handle meshes and their texture are reused. The diagonal cutting head is discarded.\n" +
                "- New stripping jaws are purpose-authored extruded steel outlines with five paired semicircular openings and independent pivots. The middle opening is the guided practice target. Their dimensions are a readable gameplay model, not a manufacturer gauge, certification or electrical rating.\n" +
                "- Coordinates: meters, working end toward local +Y, hinge/through-hole axis local Z. `PracticeToolArticulation.Tip` is the contact anchor; `SetGrip(0..1)` changes jaw presentation only.\n\n" +
                "Status: gameplay derivatives awaiting visual/technical review. Original source creator/license records remain as recorded in Docs/Asset_Register.md. No target-phone performance or participant approval is claimed.\n");
            AssetDatabase.ImportAsset(Folder + "/AssetProvenance.md");
        }
    }
}
