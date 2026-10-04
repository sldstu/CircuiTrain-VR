"""Start the review animation in the explicitly opened visible Blender window."""
import bpy

def start():
    window = bpy.context.window
    if window is None:
        return 1.0
    area = next((a for a in window.screen.areas if a.type=='VIEW_3D'),None)
    if area is None:
        return 1.0
    with bpy.context.temp_override(window=window, area=area):
        if not window.screen.is_animation_playing:
            bpy.ops.screen.animation_play()
    return None

bpy.app.timers.register(start,first_interval=3.0)
