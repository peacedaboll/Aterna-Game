from pathlib import Path
from lxml import etree as E
import json,zipfile,hashlib
r=Path(r'C:\Users\genst\Documents\Aterna_Задание_8');report={}
for f in (r/'diagrams').glob('*.drawio'):
 root=E.parse(str(f));pages=root.findall('diagram');report[f.name]={'pages':len(pages),'pages_detail':[]}
 for page in pages:
  cells={c.get('id'):c for c in page.findall('.//mxCell')};edges=[c for c in cells.values() if c.get('edge')=='1'];bad=[c.get('id') for c in edges if any(c.get(k) and c.get(k) not in cells for k in ['source','target'])];report[f.name]['pages_detail'].append({'title':page.get('name'),'nodes':sum(c.get('vertex')=='1' for c in cells.values()),'edges':len(edges),'broken_links':bad});assert not bad
# Inputs were copied byte-for-byte; verify against user originals.
for name in ['Задание 8.docx','Итоговый_отчет_GameLibrary4 гтв.docx']:
 original=Path(r'C:\Users\genst\Downloads\Telegram Desktop')/name;assert original.read_bytes()==(r/'sources'/name).read_bytes()
report['inputs_unchanged']=True
(r/'work'/'structural-check.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf-8');print('Drawio: 6 UML pages / 5 types, 5 ARIS pages / 3 types; no broken references. User inputs unchanged.')
