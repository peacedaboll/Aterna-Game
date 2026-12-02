from pathlib import Path
from PIL import Image,ImageDraw
root=Path(r'C:\Users\genst\Documents\Aterna_Задание_8'); files=list((root/'diagrams').glob('*.png')); sheet=Image.new('RGB',(1400,4*490),'#ddd');d=ImageDraw.Draw(sheet)
for i,p in enumerate(files):
 im=Image.open(p);im.thumbnail((450,450));x=i%3*466;y=i//3*490;sheet.paste(im,(x,y+30));d.text((x+5,y+5),p.stem,fill='black')
sheet.save(root/'work'/'diagrams-contact.jpg')
