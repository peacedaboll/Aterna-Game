from pathlib import Path
from docx import Document
from lxml import etree
from PIL import Image,ImageOps,ImageDraw
import pypdfium2 as fitz,json,hashlib,zipfile,collections
root=Path(r'C:\Users\genst\Documents\Aterna_Задание_8'); ref=root/'sources'/'Итоговый_отчет_GameLibrary4 гтв.docx'
d=Document(ref)
for i in [0,7,9,16,19,24,32,39,40,48,121]:
 p=d.paragraphs[i]; print(i,p.style.name,p.alignment,p.paragraph_format.first_line_indent,p.paragraph_format.line_spacing,p.paragraph_format.space_before,p.paragraph_format.space_after,[(r.text[:18],r.font.name,r.font.size.pt if r.font.size else None,r.bold) for r in p.runs[:3]])
for s in d.sections: print('SECT',s._sectPr.xml[:500])
for src in [root/'sources'/'Aterna_old_ARIS.drawio',root/'sources'/'Aterna_old_UML.drawio']:
 t=etree.parse(str(src)); print(src.name)
 for dg in t.findall('diagram'):
  cells=dg.findall('.//mxCell'); print(dg.get('name'),len(cells),collections.Counter((c.get('style') or '') for c in cells if c.get('vertex')=='1').most_common(3))
  (root/'work'/(src.stem+'_'+str(list(t.getroot()).index(dg))+'.xml')).write_bytes(etree.tostring(dg,pretty_print=True))
 for_all=[{'name':dg.get('name'),'cells':[dict(c.attrib) for c in dg.findall('.//mxCell')]} for dg in t.findall('diagram')]
 (root/'work'/(src.stem+'_model.json')).write_text(json.dumps(for_all,ensure_ascii=False,indent=2),encoding='utf-8')
pdf=fitz.PdfDocument(str(root/'work'/'reference.pdf')); out=root/'work'/'reference-render';out.mkdir(exist_ok=True)
for i,p in enumerate(pdf):
 p.render(scale=1.3).to_pil().save(out/f'page-{i+1}.png')
for start in range(0,len(pdf),12):
 sheet=Image.new('RGB',(1400,4*455),'#ddd');draw=ImageDraw.Draw(sheet)
 for j in range(start,min(start+12,len(pdf))):
  im=Image.open(out/f'page-{j+1}.png');im.thumbnail((450,420));x=(j-start)%3*466;y=(j-start)//3*455;sheet.paste(im,(x,y+25));draw.text((x+10,y+5),str(j+1),fill='black')
 sheet.save(out/f'contact-{start//12+1}.jpg')
print('Reference rendered',len(pdf),'pages')
