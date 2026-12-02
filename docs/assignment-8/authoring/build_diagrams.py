from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
from lxml import etree as E
import math,json,html
ROOT=Path(r'C:\Users\genst\Documents\Aterna_Задание_8'); OUT=ROOT/'diagrams';OUT.mkdir(exist_ok=True)
S=2
FONT=r'C:\Windows\Fonts\arial.ttf';BOLD=r'C:\Windows\Fonts\arialbd.ttf'
class Graph:
 def __init__(self,key,title,w=900,h=950,aris=False):self.key=key;self.title=title;self.w=w;self.h=h;self.aris=aris;self.nodes={};self.edges=[]
 def n(self,id,text,x,y,w=230,h=75,kind='rect',size=20,fill=None):self.nodes[id]=dict(id=id,text=text,x=x,y=y,w=w,h=h,kind=kind,size=size,fill=fill);return id
 def e(self,a,b,label='',points=None,dash=False,arrow=True,start=None,end=None):self.edges.append(dict(a=a,b=b,label=label,points=points,dash=dash,arrow=arrow,start=start,end=end))
 def anchor(self,n,where):
  x,y,w,h=[n[k] for k in ['x','y','w','h']];return {'t':(x+w/2,y),'b':(x+w/2,y+h),'l':(x,y+h/2),'r':(x+w,y+h/2)}[where]
 def path(self,e):
  a=self.nodes[e['a']];b=self.nodes[e['b']]
  if e['points'] is not None:return e['points']
  ac=(a['x']+a['w']/2,a['y']+a['h']/2);bc=(b['x']+b['w']/2,b['y']+b['h']/2)
  if abs(ac[0]-bc[0])<35:s,t='b','t' if ac[1]<bc[1] else 'b';s='b' if ac[1]<bc[1] else 't'
  elif abs(ac[1]-bc[1])<35:s,t=('r','l') if ac[0]<bc[0] else ('l','r')
  else:s,t=('b','t') if ac[1]<bc[1] else ('t','b')
  p=self.anchor(a,e['start'] or s);q=self.anchor(b,e['end'] or t)
  if p[0]==q[0] or p[1]==q[1]:return [p,q]
  mid=(p[1]+q[1])/2;return [p,(p[0],mid),(q[0],mid),q]
 def save(self):
  bg='#17191c' if self.aris else '#ffffff';ink='#eeeeee' if self.aris else '#20252b'
  im=Image.new('RGB',(self.w*S,self.h*S),bg);d=ImageDraw.Draw(im)
  def line(pts,fill=ink,width=2,dash=False):
   for p,q in zip(pts,pts[1:]):
    if dash:
     length=math.dist(p,q);steps=max(1,int(length/8))
     for j in range(0,steps,2):
      t=j/steps;u=min((j+1)/steps,1);d.line([(int((p[0]+(q[0]-p[0])*t)*S),int((p[1]+(q[1]-p[1])*t)*S)),(int((p[0]+(q[0]-p[0])*u)*S),int((p[1]+(q[1]-p[1])*u)*S))],fill=fill,width=width*S)
    else:d.line([(x*S,y*S) for x,y in [p,q]],fill=fill,width=width*S)
  def text(txt,x,y,w,h,size=20,color=ink,bold=False):
   f=ImageFont.truetype(BOLD if bold else FONT,size*S);rows=[]
   for raw in txt.split('\n'):
    words=raw.split(' ');row=''
    for word in words:
     trial=(row+' '+word).strip()
     if d.textlength(trial,font=f)>max(20,(w-16)*S) and row:rows.append(row);row=word
     else:row=trial
    rows.append(row)
   lh=size*1.22;yy=y+(h-len(rows)*lh)/2
   for row in rows:
    xx=x+(w-d.textlength(row,font=f)/S)/2;d.text((xx*S,yy*S),row,font=f,fill=color,stroke_width=0);yy+=lh
  text(self.title,15,12,self.w-30,44,25,ink,True)
  # Frames are behind connectors and nodes.
  for n in self.nodes.values():
   if n['kind'] in ['frame','alt']:
    box=[n['x']*S,n['y']*S,(n['x']+n['w'])*S,(n['y']+n['h'])*S];d.rectangle(box,outline=ink,width=S)
    if n['kind']=='alt':d.rectangle([n['x']*S,n['y']*S,(n['x']+55)*S,(n['y']+30)*S],outline=ink,width=S);text(n['text'],n['x'],n['y'],55,30,18,ink,True)
    else:text(n['text'],n['x']+5,n['y']+2,n['w']-10,32,17,ink,True)
  for e in self.edges:
   pts=self.path(e);line(pts,dash=e['dash'])
   if e['arrow'] and len(pts)>1:
    a,b=pts[-2:];ang=math.atan2(b[1]-a[1],b[0]-a[0]);left=(b[0]-11*math.cos(ang-.4),b[1]-11*math.sin(ang-.4));right=(b[0]-11*math.cos(ang+.4),b[1]-11*math.sin(ang+.4));line([left,b,right])
   if e['label']:
    a,b=max(zip(pts,pts[1:]),key=lambda v:math.dist(*v));x=(a[0]+b[0])/2;y=(a[1]+b[1])/2;f=ImageFont.truetype(FONT,16*S);tw=d.textlength(e['label'],font=f)/S+12;d.rectangle([(x-tw/2)*S,(y-19)*S,(x+tw/2)*S,(y+2)*S],fill=bg);text(e['label'],x-tw/2,y-19,tw,23,16)
  for n in self.nodes.values():
   k=n['kind'];x,y,w,h=[n[z] for z in ['x','y','w','h']];box=[x*S,y*S,(x+w)*S,(y+h)*S]
   if k in ['frame','alt']:continue
   fill=n['fill'] or ('#42b83e' if self.aris else '#ffffff');color='#111111' if self.aris else ink
   if k=='event':fill='#ff269d'
   if k in ['xor']:fill='#f2e7d4'
   if k=='root':fill='#ffce9f'
   if k=='text':text(n['text'],x,y,w,h,n['size']);continue
   if k in ['start','finish']:
    d.ellipse(box,fill=ink)
    if k=='finish':d.ellipse([(x+3)*S,(y+3)*S,(x+w-3)*S,(y+h-3)*S],fill=bg);d.ellipse([(x+6)*S,(y+6)*S,(x+w-6)*S,(y+h-6)*S],fill=ink)
    continue
   if k=='actor':
    cx=x+w/2;d.ellipse([(cx-13)*S,y*S,(cx+13)*S,(y+26)*S],outline=ink,width=2*S);line([(cx,y+26),(cx,y+70)]);line([(cx-28,y+43),(cx+28,y+43)]);line([(cx,y+70),(cx-26,y+100)]);line([(cx,y+70),(cx+26,y+100)]);text(n['text'],x,y+105,w,50,18);continue
   if k in ['hex','event']:
    poly=[(x+w*.15,y),(x+w*.85,y),(x+w,y+h/2),(x+w*.85,y+h),(x+w*.15,y+h),(x,y+h/2)];d.polygon([(a*S,b*S) for a,b in poly],fill=fill,outline=ink,width=S)
   elif k=='vad':
    poly=[(x,y),(x+w-20,y),(x+w,y+h/2),(x+w-20,y+h),(x,y+h),(x+20,y+h/2)];d.polygon([(a*S,b*S) for a,b in poly],fill=fill,outline=ink,width=S)
   elif k in ['diamond']:
    d.polygon([(x*S,(y+h/2)*S),((x+w/2)*S,y*S),((x+w)*S,(y+h/2)*S),((x+w/2)*S,(y+h)*S)],fill=fill,outline=ink,width=S)
   elif k in ['ellipse','xor']:d.ellipse(box,fill=fill,outline=ink,width=2*S)
   elif k=='package':
    d.rectangle(box,fill=fill,outline=ink,width=2*S);d.rectangle([x*S,(y-17)*S,(x+70)*S,y*S],fill=fill,outline=ink,width=2*S)
   else:d.rounded_rectangle(box,radius=(12 if k=='round' or self.aris else 0)*S,fill=fill,outline=ink,width=2*S)
   if k=='class':
    title,body=n['text'].split('\n',1);line([(x,y+40),(x+w,y+40)]);text(title,x,y,w,40,19,ink,True);text(body,x+3,y+42,w-6,h-45,n['size'],ink)
   else:text(n['text'],x,y,w,h,n['size'],color,k in ['root','xor'])
  im.save(OUT/(self.key+'.png'))
  dg=E.Element('diagram',id=self.key,name=self.title);m=E.SubElement(dg,'mxGraphModel',dx=str(self.w),dy=str(self.h),grid='0',page='0',pageWidth=str(self.w),pageHeight=str(self.h),background=bg);r=E.SubElement(m,'root');E.SubElement(r,'mxCell',id='0');E.SubElement(r,'mxCell',id='1',parent='0')
  for n in self.nodes.values():
   k=n['kind'];fill=n['fill'] or ('#42b83e' if self.aris else '#ffffff');font='#111111' if self.aris else '#20252b';shape='rounded=0;'
   if k=='event':fill='#ff269d';shape='shape=hexagon;'
   if k=='root':fill='#ffce9f'
   if k=='xor':fill='#f2e7d4';shape='ellipse;'
   if k=='ellipse':shape='ellipse;'
   if k=='round':shape='rounded=1;'
   if k=='actor':shape='shape=umlActor;verticalLabelPosition=bottom;verticalAlign=top;';fill='none'
   if k=='package':shape='shape=folder;tabWidth=70;tabHeight=17;'
   if k=='vad':shape='shape=chevron;size=0.15;'
   if k=='diamond':shape='rhombus;'
   if k in ['start','finish']:shape='ellipse;';fill=ink
   if k=='finish':shape='shape=doubleEllipse;';fill=ink
   if k in ['text','frame','alt']:fill='none';font=ink
   if k=='text':shape='text;strokeColor=none;'
   if k in ['frame','alt']:shape='rounded=0;verticalAlign=top;'
   if k=='alt':shape='shape=umlFrame;verticalAlign=top;align=left;spacingLeft=8;spacingTop=4;'
   value=html.escape(n['text']).replace('\n','<br>')
   if k=='class':
    t,b=value.split('<br>',1);value='<b>'+t+'</b><hr>'+b
   stroke='none' if k=='text' else ink
   style=shape+f'whiteSpace=wrap;html=1;fontFamily=Arial;fontSize={n["size"]};fontColor={font};fillColor={fill};strokeColor={stroke};strokeWidth=1.5;'
   c=E.SubElement(r,'mxCell',id=n['id'],value=value,style=style,vertex='1',parent='1');E.SubElement(c,'mxGeometry',x=str(n['x']),y=str(n['y']),width=str(n['w']),height=str(n['h']),attrib={'as':'geometry'})
  for i,e in enumerate(self.edges):
   pts=self.path(e);style=f'endArrow={"open" if e["arrow"] else "none"};html=1;strokeColor={ink};fontColor={ink};fontFamily=Arial;fontSize=16;labelBackgroundColor={bg};dashed={int(e["dash"])};'
   links={}
   if e['a']!=e['b']:
    a,b=self.nodes[e['a']],self.nodes[e['b']];links={'source':e['a'],'target':e['b']};style+=f'exitX={(pts[0][0]-a["x"])/a["w"]};exitY={(pts[0][1]-a["y"])/a["h"]};entryX={(pts[-1][0]-b["x"])/b["w"]};entryY={(pts[-1][1]-b["y"])/b["h"]};exitPerimeter=0;entryPerimeter=0;'
   c=E.SubElement(r,'mxCell',id='edge'+str(i),value=e['label'],edge='1',parent='1',style=style,**links);geo=E.SubElement(c,'mxGeometry',relative='1',attrib={'as':'geometry'});E.SubElement(geo,'mxPoint',x=str(pts[0][0]),y=str(pts[0][1]),attrib={'as':'sourcePoint'});E.SubElement(geo,'mxPoint',x=str(pts[-1][0]),y=str(pts[-1][1]),attrib={'as':'targetPoint'});
   if len(pts)>2:
    arr=E.SubElement(geo,'Array',attrib={'as':'points'});
    for x,y in pts[1:-1]:E.SubElement(arr,'mxPoint',x=str(x),y=str(y))
  return dg

graphs=[]
g=Graph('UML_01_UseCase','UML 1. Варианты использования',900,880);g.n('bound','Aterna',245,75,625,770,'frame');g.n('user','Игрок',30,370,150,155,'actor')
labels=['Выбрать героя и пройти обучение','Выбрать главу на карте','Исследовать и находить тайники','Сражаться и применять приёмы','Менять снаряжение в инвентаре','Отдохнуть и сохранить прогресс','Пройти финал и увидеть концовку','Изменить настройки и выйти']
for i,t in enumerate(labels):g.n('u'+str(i),t,340,125+i*87,440,64,'ellipse',21);g.e('user','u'+str(i),arrow=False,points=[(105,430),(340,157+i*87)])
graphs.append(g)
g=Graph('UML_02_ClassPlayer','UML 2. Классы игровых компонентов',940,960)
g.n('pc','PlayerController\n+ IsControlLocked : bool\n+ TryJump() : bool\n+ BeginBossGrab(Vector2) : bool\n+ ApplyTraversalMotion(...)',30,95,390,220,'class',18)
g.n('hp','Health\n+ CurrentHealth : float\n+ MaxHealth : float\n+ TryTakeDamage(float) : bool\n+ Heal(float)\n+ Died : event Action',525,95,385,220,'class',18)
g.n('combat','PlayerCombat\n+ Damage : float\n+ IsAttacking : bool\n+ RequestAttack()\n+ CancelForEquipmentChange()',30,415,390,190,'class',18)
g.n('eq','PlayerEquipment\n+ currentItem : EquippedItem\n+ Revision : int\n+ TryEquip(...) : bool\n+ UnlockGrappleHook()',525,415,385,190,'class',18)
g.n('ab','PlayerAbilities\n+ Focus : int\n+ IsBusy : bool\n+ TryHeal() : bool\n+ TryHeavy() : bool',30,680,390,165,'class',18)
g.n('vp','VesperPlayer\n+ Selected : bool {static}\n+ Damage : float\n+ ChainSelected : bool\n+ SelectChain(bool) : bool',525,680,385,165,'class',18)
for a,b in [('pc','hp'),('combat','eq'),('ab','vp')]:g.e(a,b,'использует',dash=True)
g.e('combat','pc',dash=True);g.e('ab','combat',dash=True);g.e('ab','hp',points=[(420,760),(475,760),(475,260),(525,260)],dash=True)
g.n('note','Компоненты находятся на GameObject героя. Показаны зависимости, а не наследование.',20,875,900,60,'text',19)
graphs.append(g)
g=Graph('UML_03_ClassProgress','UML 2. Классы прогресса кампании',940,900)
for id,txt,x,y in [('sel','CharacterSelection\n+ PlayDestination : string\n+ VesperUnlocked : bool\n+ SelectVesper() : bool\n+ SelectWanderer()',25,90),('bat','BatavaProgress\n+ Current : Data\n+ Save()\n+ vesperSpared / vesperKilled\n(поля вложенного Data)',520,90),('ara','AramaProgress\n+ Has(string) : bool\n+ Collect(string)\n+ AwardExperience(...)\n+ Completed : bool',25,365),('clk','ClockProgress\n+ City : CityData\n+ Finale : FinalData\n+ FinaleUnlocked : bool\n+ SaveFinal()',520,365),('journal','CampaignSaveJournal\n+ Read(key, valid) : string\n+ Capture()\n+ Clear()',270,625)]:g.n(id,txt,x,y,390,175 if id!='journal' else 150,'class',18)
g.e('sel','bat','читает судьбу',dash=True);g.e('clk','ara','проверяет главу',dash=True);g.e('clk','bat',dash=True)
g.e('ara','journal',dash=True);g.e('clk','journal',dash=True)
g.n('note','Все пять классов статические. JSON-модели Data, CityData и FinalData хранят состояние глав.',15,810,910,60,'text',19)
graphs.append(g)
g=Graph('UML_04_Sequence','UML 3. Последовательность лечения',940,930)
xs=[100,340,580,820];names=['Игрок','PlayerAbilities','PlayerController','Health']
for i,(x,n) in enumerate(zip(xs,names)):
 g.n(str(i),n,x-100,90,200,65,'rect',19);g.n('end'+str(i),'',x,800,1,1,'text');g.e(str(i),'end'+str(i),points=[(x,155),(x,800)],dash=True,arrow=False)
g.n('alt','alt',50,310,865,500,'alt');g.n('a','',100,225,1,1,'text')
g.e('a','a','Q / TryHeal()',points=[(100,220),(340,220)])
g.e('a','a','IsControlLocked?',points=[(340,280),(580,280)])
g.n('guard','[приём открыт, Focus ≥ 2, HP < MaxHealth]',65,345,835,35,'text',17)
g.e('a','a','Focus -= 2; восстановление 12 с',points=[(340,405),(470,405),(470,450),(340,450)])
g.e('a','a','Cast(true), ожидание анимации',points=[(340,505),(470,505),(470,550),(340,550)])
g.e('a','a','Heal(2 или 3)',points=[(340,610),(820,610)])
g.e('a','a',points=[(50,685),(915,685)],arrow=False)
g.e('a','a','[иначе] отказ без расхода Focus',points=[(340,745),(100,745)],dash=True)
g.n('note','Урон во время Cast прерывает лечение через Health.Damaged → Cancel().\nЭто альтернативное событие, а не обязательный шаг успешного сценария.',25,820,890,85,'text',19)
graphs.append(g)
g=Graph('UML_05_State','UML 4. Состояния игровой сессии',1000,1100)
g.n('s','',455,75,22,22,'start');g.n('menu','Menu\nГлавное меню',335,125,260,75,'round');g.e('s','menu')
g.n('choice','ChoiseCharacter\nВыбор персонажа',35,280,280,85,'round');g.n('map','Map\nВыбор главы',610,280,280,85,'round')
g.e('menu','choice','Играть [нет выбора]',points=[(335,165),(175,165),(175,280)]);g.e('menu','map','Играть [выбор сохранён]',points=[(595,165),(750,165),(750,280)])
g.n('train','Traning\nОбучение выбранного героя',35,465,280,85,'round');g.e('choice','train','подтвердить');g.e('train','map','завершить',points=[(315,505),(750,505),(750,365)])
g.n('level','Arama / Batava / CTown\nИсследование и бой',575,625,350,85,'round');g.e('map','level','выбрать любую главу')
g.e('level','map',points=[(925,665),(970,665),(970,325),(890,325)])
g.n('backlabel','Завершить\nили вернуться',760,530,205,60,'text',17)
g.n('final','ZeroHour\nФинальные испытания',60,625,350,85,'round');g.e('map','final','[три главы завершены]',points=[(610,325),(465,325),(465,585),(235,585),(235,625)])
g.n('credits','Концовка → Титры → Надпись\n→ Дополнительный диалог',60,805,350,90,'round');g.e('final','credits','победить')
g.n('quit','Приложение закрыто',570,935,320,65,'round');g.e('credits','quit','[Веспер казнён]',points=[(410,850),(510,850),(510,968),(570,968)])
g.n('endstate','',720,1040,24,24,'finish');g.e('quit','endstate')
g.e('credits','map','[остальные ветки]',points=[(60,850),(15,850),(15,230),(825,230),(825,280)])
g.n('note','Esc из выбора героя и карты возвращает в Menu.\nВо время титров и дополнительной концовки переходы заблокированы.',430,735,490,80,'text',18)
graphs.append(g)
g=Graph('UML_06_Package','UML 5. Логические пакеты проекта',940,900)
nodes=[('ui','UI и Settings\nМеню, пауза, инвентарь\nTextMeshPro, AternaUIStyle',30,110),('player','Combat и Inventory\nPlayerController, Health\nСнаряжение и способности',525,110),('arama','Arama\nКорневые маршруты\nРегент, Матерь, прогресс',30,350),('batava','Batava и Secret\nКолокола, прилив\nВеспер, отдельный герой',525,350),('clock','ClockCity\nCTown и ZeroHour\nИспытания, FinalEnding',30,600),('audio','Audio и Resources\nAternaAudio, музыка\nСпрайты, клипы, UI',525,600)]
for id,t,x,y in nodes:g.n(id,t,x,y,380,155,'package',20)
g.e('ui','player',dash=True);g.e('arama','player',points=[(220,350),(220,310),(715,310),(715,265)],dash=True);g.e('batava','player',dash=True);g.e('clock','audio',dash=True);g.e('batava','audio',dash=True)
g.n('note','Группы отражают каталоги и назначение кода, не отдельные сборки DLL.\nВ Scripts также есть общие статические классы кампании и сохранения.',20,795,900,80,'text',20)
graphs.append(g)
g=Graph('ARIS_01_FunctionTree','ARIS 1. Дерево функций Aterna',1020,900,True);g.n('root','Aterna',350,80,280,65,'root',24)
groups=[('a','Управлять сессией',['Выбирать героя','Изменять настройки','Продолжать с карты']),('b','Исследовать главы',['Открывать маршруты','Находить реликвии','Решать загадки']),('c','Вести бой',['Применять оружие','Защищаться','Побеждать боссов']),('d','Сохранять развитие',['Хранить предметы','Запоминать победы','Выбирать концовку'])]
for i,(id,t,children) in enumerate(groups):
 x=25+i*245;g.n(id,t,x,245,225,80,'round',21);g.e('root',id,arrow=False)
 for j,c in enumerate(children):g.n(id+str(j),c,x,435+j*135,225,75,'round',20);g.e(id,id+str(j),points=[(x,285),(x-12,285),(x-12,472+j*135),(x,472+j*135)],arrow=False)
g.n('note','Связь означает «состоит из функций». Порядок выполнения по дереву не задаётся.',25,815,930,60,'text',20);graphs.append(g)
g=Graph('ARIS_02_VAD','ARIS 2. Цепочка создания ценности VAD',900,840,True)
steps=['Освоить управление','Исследовать три главы','Получить новые возможности','Преодолеть испытания финала','Увидеть последствия выбора']
for i,t in enumerate(steps):g.n(str(i),t,190,100+i*125,520,75,'vad',23)
for i in range(4):g.e(str(i),str(i+1))
g.n('support','Обеспечивающие функции: сохранение, настройки, звук,\nлокализация, карта и доступность инвентаря.',35,735,830,85,'round',20);graphs.append(g)
g=Graph('ARIS_03_EPC_Start','ARIS 3. EPC запуска и выбора героя',960,1120,True)
main=[('e0','Игра запущена','event'),('f0','Показать главное меню','round'),('e1','Меню доступно','event'),('f1','Проверить сохранённый выбор','round')]
for i,(id,t,k) in enumerate(main):g.n(id,t,330,80+i*105,300,65,k,21)
for i in range(3):g.e(main[i][0],main[i+1][0])
g.n('xor','XOR',450,495,60,60,'xor',18);g.e('f1','xor')
g.n('yes','Герой уже выбран',650,600,270,65,'event',20);g.n('no','Герой не выбран',50,600,270,65,'event',20);g.e('xor','yes');g.e('xor','no')
g.n('pick','Открыть выбор и подтвердить\nдоступного персонажа',40,705,290,80,'round',20);g.e('no','pick');g.n('chosen','Персонаж подтверждён',40,825,290,65,'event',20);g.e('pick','chosen')
g.n('train','Провести обучение героя',40,930,290,65,'round',20);g.e('chosen','train');g.n('done','Тренировка завершена',40,1030,290,65,'event',20);g.e('train','done')
g.n('merge','XOR',665,835,60,60,'xor',18);g.e('yes','merge');g.e('done','merge',points=[(330,1062),(600,1062),(600,865),(665,865)])
g.n('open','Открыть карту',600,930,280,65,'round',21);g.e('merge','open');g.n('map','Карта доступна',600,1030,280,65,'event',21);g.e('open','map')
graphs.append(g)
g=Graph('ARIS_04_EPC_Chapter','ARIS 3. EPC завершения главы',940,1170,True)
seq=[('a','Глава выбрана','event'),('b','Загрузить мир и предметы','round'),('c','Игровая сцена готова','event'),('d','Исследовать, сражаться,\nактивировать короткие пути','round'),('e','Босс главы побеждён','event'),('f','Подтвердить выход из главы','round'),('h','Глава завершена','event'),('i','Сохранить предметы и флаг главы','round'),('j','Прогресс записан','event'),('k','Проверить завершение трёх глав','round')]
for z,(id,t,k) in enumerate(seq):g.n(id,t,55,80+z*88,400,58,k,19)
for z in range(len(seq)-1):g.e(seq[z][0],seq[z+1][0])
g.n('x','XOR',600,770,60,60,'xor',18);g.e('k','x',points=[(455,901),(520,901),(520,800),(600,800)])
g.n('closed','Не все три главы завершены',515,610,390,65,'event',20);g.n('ready','Все три главы завершены',515,880,390,65,'event',20);g.e('x','closed',points=[(630,770),(630,675)]);g.e('x','ready')
g.n('map','Вернуться к доступным главам',515,495,390,65,'round',20);g.e('closed','map');g.n('reveal','Открыть ZeroHour на карте',515,980,390,55,'round',20);g.e('ready','reveal')
g.n('mapped','Карта доступна',515,390,390,60,'event',20);g.e('map','mapped');g.n('revealed','Финальная глава доступна',515,1090,390,60,'event',20);g.e('reveal','revealed')
g.n('note','Победа и выход различаются. Смерть игрока\nвозвращает его к контрольной точке; она\nне помечает главу завершённой.',500,95,405,150,'text',21)
graphs.append(g)
g=Graph('ARIS_05_EPC_Ending','ARIS 3. EPC концовки кампании',980,1190,True)
seq=[('a','Финальный босс побеждён','event'),('b','Выбрать ветку по герою и судьбе Веспера','round'),('c','Ветка концовки определена','event'),('d','Показать вступление и полные титры','round'),('e','Титры завершены','event'),('f','Показать и погасить Aterna - 2027?','round'),('h','Надпись погашена','event'),('i','Показать дополнительный диалог','round')]
for z,(id,t,k) in enumerate(seq):g.n(id,t,45,75+z*105,460,65,k,20)
for z in range(len(seq)-1):g.e(seq[z][0],seq[z+1][0])
g.n('x','XOR',650,770,60,60,'xor',18);g.e('i','x',points=[(505,842),(570,842),(570,800),(650,800)])
g.n('kill','Угроза после казни показана',550,915,385,65,'event',20);g.n('quit','Затемнить экран и закрыть игру',550,1010,385,55,'round',20);g.e('x','kill');g.e('kill','quit')
g.n('other','Иная концовка показана',550,600,385,65,'event',20);g.e('x','other',points=[(680,770),(680,665)]);g.n('return','Затемнить экран и вернуться на карту',550,480,385,80,'round',20);g.e('other','return')
g.n('returned','Карта доступна',550,370,385,60,'event',20);g.e('return','returned');g.n('exited','Приложение закрыто',550,1120,385,60,'event',20);g.e('quit','exited')
g.n('note','Диалоги: героиня не встретила Веспера;\nгероиня пощадила; героиня казнила;\nВеспер прошёл финал.\nВторой цикл открывается только последней веткой.',545,95,400,190,'text',21)
graphs.append(g)
roots={k:E.Element('mxfile',host='app.diagrams.net',type='device',version='26.0.0') for k in ['UML','ARIS']}
for g in graphs:roots['ARIS' if g.aris else 'UML'].append(g.save())
for k,r in roots.items():(OUT/f'Aterna_Итоговые_{k}.drawio').write_bytes(E.tostring(r,encoding='utf-8',xml_declaration=True,pretty_print=True))
(OUT/'index.json').write_text(json.dumps([{'key':g.key,'title':g.title,'width':g.w,'height':g.h} for g in graphs],ensure_ascii=False,indent=2),encoding='utf-8')
print('Created',len(graphs),'diagrams; UML types=5; ARIS types=3')
