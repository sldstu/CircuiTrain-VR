"""Arrange Blender-rendered originals in a labeled full-resolution presentation image."""
import argparse
import json
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont

parser=argparse.ArgumentParser()
parser.add_argument('--project',required=True)
args=parser.parse_args()
root=Path(args.project).resolve()
folder=root/'SourceArt/FullQualityGallery'
entries=json.loads((folder/'gallery_manifest.json').read_text(encoding='utf-8'))
assert len(entries)==12
tile_w,tile_h=960,1152
margin,gap=80,20
row_header,label_h=95,95
header,footer=180,75
width=margin*2+tile_w*6+gap*5
height=header+2*(row_header+tile_h+label_h)+footer
canvas=Image.new('RGB',(width,height),(22,28,38))
draw=ImageDraw.Draw(canvas)
font_path='C:/Windows/Fonts/segoeui.ttf'
bold_path='C:/Windows/Fonts/segoeuib.ttf'
title=ImageFont.truetype(bold_path,70)
section=ImageFont.truetype(bold_path,48)
label=ImageFont.truetype(font_path,42)
small=ImageFont.truetype(font_path,31)
draw.text((margin,45),'CIRCUITRAIN  |  Characters and Bosses',font=title,fill=(242,242,246))
draw.text((margin,130),'Original high-resolution models and source textures',font=small,fill=(185,194,207))
for i,entry in enumerate(entries):
    row,col=divmod(i,6)
    y=header+row*(row_header+tile_h+label_h)
    x=margin+col*(tile_w+gap)
    if col==0:
        draw.text((margin,y+18),'CHARACTERS' if row==0 else 'BOSSES',font=section,fill=(242,169,0))
    image=Image.open(root/entry['render']).convert('RGBA')
    canvas.paste(image,(x,y+row_header),image)
    draw.text((x+tile_w/2,y+row_header+tile_h+20),entry['label'],font=label,fill=(236,239,244),anchor='mt')
draw.text((margin,height-52),'Display sizes adjusted for comparison. Original model proportions and textures retained.',font=small,fill=(163,177,196))
output=folder/'CircuiTrain_All_Characters_and_Bosses_FullQuality.png'
canvas.save(output)
print(output)
