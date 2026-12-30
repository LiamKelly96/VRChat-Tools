"""Puts pictures on one sheet, so a lot can be looked at in one go. Part of a picture can be cut out by adding ,left,top,right,bottom from 0 to 1.
   python3 photo_sheet.py out.jpg 3 photo_day_*.png
   python3 photo_sheet.py out.jpg 2 door.png,.2,.3,.7,.9 roof.png"""
import sys
from PIL import Image, ImageDraw
if len(sys.argv)<4: sys.exit(__doc__)
out,cols,names=sys.argv[1],int(sys.argv[2]),sys.argv[3:]; w=1920//cols; h=w*9//16
sheet=Image.new('RGB',(cols*w,-(-len(names)//cols)*h)); d=ImageDraw.Draw(sheet)
for i,x in enumerate(names):
    f,*box=x.split(','); im=Image.open(f).convert('RGB'); W,H=im.size
    if box: l,t,r,b=map(float,box); im=im.crop((int(l*W),int(t*H),int(r*W),int(b*H)))
    im.thumbnail((w,h)); at=(i%cols*w,i//cols*h); sheet.paste(im,at); d.text((at[0]+5,at[1]+4),f.replace('\\','/').split('/')[-1].rsplit('.',1)[0],fill='white',stroke_width=2,stroke_fill='black')
sheet.save(out,quality=88); print(out,sheet.size)
