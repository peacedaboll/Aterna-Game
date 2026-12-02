from pathlib import Path
from lxml import etree as E
import zipfile
root=Path(r'C:\Users\genst\Documents\Aterna_Задание_8');ns={'w':'http://schemas.openxmlformats.org/wordprocessingml/2006/main'}
for src in [root/'sources'/'Итоговый_отчет_GameLibrary4 гтв.docx',root/'Aterna_Итоговый_отчёт_Задание_8.docx']:
 print(src.name)
 with zipfile.ZipFile(src) as z:
  t=E.fromstring(z.read('word/document.xml'))
  for s in t.findall('.//w:sectPr',ns):print(E.tostring(s).decode()[-1600:])
