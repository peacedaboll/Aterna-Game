from pathlib import Path
from PIL import Image,ImageChops,ImageDraw
import json
r=Path(r'C:\Users\genst\Documents\Aterna_Задание_8\work'); changed=[]
for p in (r/'final-render').glob('page-*.png'):
 old=r/'namefix-before'/p.name
 if old.exists() and ImageChops.difference(Image.open(old).convert('RGB'),Image.open(p).convert('RGB')).getbbox():changed.append(int(p.stem.split('-')[1]))
changed.sort();print('Changed pages:',changed);(r/'namefix-changed.json').write_text(json.dumps(changed))
for start in range(0,len(changed),6):
 sh=Image.new('RGB',(1400,2*650),'#ddd');d=ImageDraw.Draw(sh)
 for j,no in enumerate(changed[start:start+6]):
  im=Image.open(r/'final-render'/f'page-{no}.png');im.thumbnail((450,610));x=j%3*466;y=j//3*650;sh.paste(im,(x,y+25));d.text((x+10,y+5),str(no),fill='black')
 sh.save(r/f'namefix-contact-{start//6+1}.jpg')
