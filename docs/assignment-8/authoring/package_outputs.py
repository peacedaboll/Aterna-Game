from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import zipfile,json,hashlib
r=Path(r'C:\Users\genst\Documents\Aterna_Задание_8')
# A compact preview of the actual original browser screenshots.
canvas=Image.new('RGB',(960,520),'#ededed');d=ImageDraw.Draw(canvas);font=ImageFont.truetype(r'C:\Windows\Fonts\arial.ttf',20)
for i,(name,label) in enumerate([('UML_01_UseCase.jpg','Исходная UML'),('ARIS_01_Tree.jpg','Исходная ARIS')]):
 im=Image.open(r/'sources'/name);im.thumbnail((475,475));canvas.paste(im,(i*480,40));d.text((i*480+12,10),label,font=font,fill='#111')
canvas.save(r/'Исходные_диаграммы_просмотр.jpg',quality=90)
archive=r/'Aterna_Задание_8_комплект.zip'
with zipfile.ZipFile(archive,'w',zipfile.ZIP_DEFLATED) as z:
 for p in r.rglob('*'):
  if p.is_file() and p!=archive and 'work' not in p.relative_to(r).parts:z.write(p,p.relative_to(r))
with zipfile.ZipFile(archive) as z:
 assert z.testzip() is None
 print('ZIP files:',len(z.namelist()))
for p in [r/'Aterna_Итоговый_отчёт_Задание_8.docx',r/'Aterna_Итоговый_отчёт_Задание_8.pdf',archive]:print(p.name,p.stat().st_size,hashlib.sha256(p.read_bytes()).hexdigest()[:16])
