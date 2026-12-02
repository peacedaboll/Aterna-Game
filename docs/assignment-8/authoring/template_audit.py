from pathlib import Path
from docx import Document
import json,hashlib,zipfile
root=Path(r'C:\Users\genst\Documents\Aterna_Задание_8');ref=root/'sources'/'Итоговый_отчет_GameLibrary4 гтв.docx';d=Document(ref)
a={'reference':str(ref),'sha256':hashlib.sha256(ref.read_bytes()).hexdigest(),'pages':72,'sections':[], 'styles':{}}
for s in d.sections:
 a['sections'].append({x:getattr(s,x)/360000 if getattr(s,x) is not None else None for x in ['page_width','page_height','top_margin','bottom_margin','left_margin','right_margin','header_distance','footer_distance']})
for n in ['Normal','Заг','Подзаг2','Подзаг3','Рис','Таблица','Heading 1']:
 s=d.styles[n];a['styles'][n]=s.element.xml
with zipfile.ZipFile(ref) as z:a['parts']={n:{'size':len(z.read(n)),'sha256':hashlib.sha256(z.read(n)).hexdigest()} for n in z.namelist()}
(root/'work'/'template-evidence.json').write_text(json.dumps(a,ensure_ascii=False,indent=2),encoding='utf-8')
for k,v in a['styles'].items():print(k,v[-2200:])
