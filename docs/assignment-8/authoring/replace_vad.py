from pathlib import Path
from lxml import etree as E
import json,hashlib
r=Path(r'C:/Users/genst/Documents/Aterna_Задание_8');w=r/'work';out=r/'diagrams'
source=(w/'build_diagrams.py').read_text(encoding='utf-8')
ns={};exec(source.split('graphs=[]')[0],ns)
Graph=ns['Graph'];g=Graph('ARIS_02_EPC_Training','ARIS 2. EPC обучения и выхода на карту',1040,1140,True)
seq=[('a','Персонаж выбран','event'),('b','Загрузить Traning\nдля выбранного героя','round'),('c','Тренировочная сцена готова','event'),('d','Освоить управление и бой:\nпобедить 5 стражей, пройти\nпереправу и применить R','round'),('e','Состояние целей обновлено','event'),('f','Проверить условия\nзавершения тренировки','round')]
for i,(id,t,k) in enumerate(seq):g.n(id,t,330,80+i*120,380,80,k,21)
for i in range(len(seq)-1):g.e(seq[i][0],seq[i+1][0])
g.n('x','XOR',490,795,60,60,'xor',18);g.e('f','x')
g.n('no','Есть невыполненные цели',30,815,340,65,'event',20)
g.e('x','no',points=[(490,825),(370,825)])
g.e('no','d',points=[(200,815),(200,480),(330,480)])
g.n('yes','Условия выполнены',650,890,340,65,'event',20)
g.e('x','yes',points=[(520,855),(520,870),(820,870),(820,890)])
g.n('save','Подтвердить выход у портала (E),\nсохранить результат и открыть Map',610,990,410,70,'round',20);g.e('yes','save')
g.n('done','Карта доступна',90,990,350,70,'event',21);g.e('save','done',points=[(610,1025),(440,1025)])
g.n('note','Показан основной путь прохождения. Удержание L позволяет пропустить обучение.',35,1080,970,45,'text',18)
dg=g.save()
p=out/'Aterna_Итоговые_ARIS.drawio';tree=E.parse(str(p));root=tree.getroot()
for old in list(root):
 if old.get('id')=='ARIS_02_VAD':root.replace(old,dg);break
else:raise RuntimeError('VAD sheet not found')
p.write_bytes(E.tostring(root,encoding='utf-8',xml_declaration=True,pretty_print=True))
p=out/'index.json';idx=json.loads(p.read_text(encoding='utf-8'))
for i,e in enumerate(idx):
 if e['key']=='ARIS_02_VAD':idx[i]={'key':g.key,'title':g.title,'width':g.w,'height':g.h}
p.write_text(json.dumps(idx,ensure_ascii=False,indent=2),encoding='utf-8')
(out/'ARIS_02_VAD.png').unlink()
print(out/(g.key+'.png'))
