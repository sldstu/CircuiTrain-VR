"""Prepare Blender to display the finished full-resolution gallery in a new window."""
import argparse
import bpy
import sys
from pathlib import Path

parser=argparse.ArgumentParser()
parser.add_argument('--project',required=True)
args=parser.parse_args(sys.argv[sys.argv.index('--')+1:])
folder=Path(args.project).resolve()/'SourceArt/FullQualityGallery'
image=bpy.data.images.load(str(folder/'CircuiTrain_All_Characters_and_Bosses_FullQuality.png'),check_existing=True)
image.pack()
screen=bpy.context.window.screen
main=max(screen.areas,key=lambda a:a.width*a.height)
main.type='IMAGE_EDITOR'
image_space=next(space for space in main.spaces if space.type=='IMAGE_EDITOR')
image_space.image=image
image_space.show_region_ui=False
note=bpy.data.texts.new('About the full quality render')
note.write('All six characters and six bosses rendered from original GLBs without mesh reduction.\nThis window shows the completed render gallery. Scroll to zoom; middle mouse to pan; Home to fit.\nThe twelve individual full-detail render images and source paths are alongside this file.\n')
bpy.ops.wm.save_as_mainfile(filepath=str(folder/'All_Characters_and_Bosses_FullQuality.blend'))
def fit():
    window=bpy.context.window
    if not window:
        return 1
    area=next((a for a in window.screen.areas if a.type=='IMAGE_EDITOR'),None)
    if area:
        region=next((r for r in area.regions if r.type=='WINDOW'),None)
        with bpy.context.temp_override(window=window,area=area,region=region):
            bpy.ops.image.view_all(fit_view=True)
    return None
bpy.app.timers.register(fit,first_interval=2)
