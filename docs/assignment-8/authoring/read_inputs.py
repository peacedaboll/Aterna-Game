from docx import Document
from pathlib import Path
import json,zipfile,hashlib
root=Path(r'C:\Users\genst\Documents\Aterna_Задание_8')
for src in (root/'sources').glob('*.docx'):
 d=Document(src)
 lines=[]
 for i,p in enumerate(d.paragraphs):
  if p.text: lines.append(f'P{i} [{p.style.name}] {p.text}')
 for ti,t in enumerate(d.tables):
  lines.append(f'TABLE {ti}')
  lines += [' | '.join(c.text for c in r.cells) for r in t.rows]
 (root/'work'/(src.stem+'.txt')).write_text('\n'.join(lines),encoding='utf-8')
 print(src.name, 'paragraphs',len(d.paragraphs),'tables',len(d.tables),'images',len(d.inline_shapes))
 print('\n'.join(lines)[:23000])
 print('SECTIONS',[(s.page_width/360000,s.page_height/360000,s.top_margin/360000,s.bottom_margin/360000,s.left_margin/360000,s.right_margin/360000) for s in d.sections])
