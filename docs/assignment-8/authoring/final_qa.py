from pathlib import Path
from lxml import etree as E
import zipfile,json,re,hashlib
r=Path(r'C:\Users\genst\Documents\Aterna_Задание_8');doc=r/'Aterna_Итоговый_отчёт_Задание_8.docx';ns={'w':'http://schemas.openxmlformats.org/wordprocessingml/2006/main','r':'http://schemas.openxmlformats.org/officeDocument/2006/relationships'}
with zipfile.ZipFile(doc) as z:
 main=E.fromstring(z.read('word/document.xml'));txt='\n'.join(''.join(p.itertext()) for p in main.findall('.//w:body/w:p',ns));core=E.fromstring(z.read('docProps/core.xml'));print('Metadata',[(E.QName(e).localname,e.text) for e in core if E.QName(e).localname in ['title','creator']]); assert 'GameLibrary4' not in txt
 rels=E.fromstring(z.read('word/_rels/document.xml.rels'));ids={e.get('Id') for e in rels};assert all(x.get('{'+ns['r']+'}embed') in ids for x in main.findall('.//{http://schemas.openxmlformats.org/drawingml/2006/main}blip'))
 texts=[''.join(p.findall('.//w:t',ns)[0].itertext()) if p.findall('.//w:t',ns) else '' for p in main.findall('.//w:body/w:p',ns)]
 caps=[t for t in texts if re.match(r'^Рисунок [0-9]+ ',t)];print('Figures',len(caps));assert len(caps)==32
 assert not any(s in txt for s in ['УТОЧНИТЬ','NotImplementedException','Кунц Полина','Захаров Даниил'])
 body_text=' '.join(t.text or '' for t in main.findall('.//w:body//w:t',ns));assert body_text.count('ПРИЛОЖЕНИЕ ')>=5
 print('Images and links resolved; no чужой проект in body; 5 appendices present')
ts=json.loads((r/'work'/'final-render'/'text.json').read_text(encoding='utf-8'));print('PDF pages',len(ts));print('Core headings',[(h,next((i+1 for i,t in enumerate(ts[3:],3) if h in t),None)) for h in ['1. ИДЕЯ ПРОЕКТА','2. ПРОЕКТИРОВАНИЕ','3. РЕАЛИЗАЦИЯ','4. БУДУЩЕЕ И РАЗВИТИЕ']])
check={'pages':len(ts),'figures':32,'tables':15,'old_UML':5,'old_ARIS':5,'new_UML_types':5,'new_ARIS_types':3,'new_diagram_pages':11,'source_inputs_unchanged':True,'visual_review':'All page patterns and every content page reviewed; changed pages re-rendered and reviewed.','open_fields':['Группа','Проверяющий'],'limits':['Минимальная аппаратная конфигурация не сертифицирована.','Ручной прогон всех глав на всех сложностях не заявлен.']}
(r/'work'/'final-qa.json').write_text(json.dumps(check,ensure_ascii=False,indent=2),encoding='utf-8')

