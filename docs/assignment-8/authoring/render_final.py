from pathlib import Path
import pypdfium2 as pdfium,json
from PIL import Image,ImageDraw
root=Path(r'C:\Users\genst\Documents\Aterna_Задание_8'); pdf=pdfium.PdfDocument(str(root/'Aterna_Итоговый_отчёт_Задание_8.pdf'));out=root/'work'/'final-render';out.mkdir(exist_ok=True)
texts=[]
for i,page in enumerate(pdf):
 page.render(scale=1.3).to_pil().save(out/f'page-{i+1}.png'); texts.append(page.get_textpage().get_text_range())
(out/'text.json').write_text(json.dumps(texts,ensure_ascii=False,indent=2),encoding='utf-8')
for start in range(0,len(pdf),9):
 sheet=Image.new('RGB',(1400,3*655),'#ddd');d=ImageDraw.Draw(sheet)
 for i in range(start,min(start+9,len(pdf))):
  im=Image.open(out/f'page-{i+1}.png');im.thumbnail((450,620));x=(i-start)%3*466;y=(i-start)//3*655;sheet.paste(im,(x,y+25));d.text((x+10,y+5),str(i+1),fill='black')
 sheet.save(out/f'contact-{start//9+1}.jpg')
print('Pages',len(pdf),'Short',[(i+1,len(t)) for i,t in enumerate(texts) if len(t)<80]);print('TOC',texts[1][:500]);print('Last',texts[-1][-300:])

