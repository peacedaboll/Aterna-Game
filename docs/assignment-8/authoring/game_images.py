from pathlib import Path
from PIL import Image,ImageDraw
root=Path(r'C:\Users\genst\Documents\Aterna_Задание_8'); shots=Path(r'C:\MyGameAterna\Gam For Unity\docs\repair-2026-11-30\screens')
names=['encore-character-name.png','final-node-map.png','training-single-guidance.png','1201-arama-54.png','1201-arama-350.png','showcase-Batava-96.png','showcase-CTown-160.png','phase-three-arena-3.png','1201-vesper-stats.png','inventory-final-4x3.png','intro-False.png','1202-title-Spared.png']
out=root/'work'/'game-contact.jpg'; sheet=Image.new('RGB',(1400,4*320),'#ddd');dr=ImageDraw.Draw(sheet)
for i,n in enumerate(names):
 p=shots/n
 if p.exists():
  im=Image.open(p);im.thumbnail((450,275));x=i%3*466;y=i//3*320;sheet.paste(im,(x,y+25));dr.text((x+5,y+5),n,fill='black')
sheet.save(out)
