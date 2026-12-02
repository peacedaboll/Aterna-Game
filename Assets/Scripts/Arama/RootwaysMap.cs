using UnityEngine;
using UnityEngine.UI;
using TMPro;
namespace Aterna.Arama
{
 public sealed class RootwaysMap:MonoBehaviour
 {
  public TMP_FontAsset mapFont;
  GameObject returnLink, descentLink;
  static RootwaysMap instance;
  public static bool IsOpen=>instance&&instance.panel&&instance.panel.activeSelf;
  public static int LastCloseFrame {get;private set;}=-1;
  GameObject panel,canvasObject;Image[] boxes,forestBoxes;TMP_Text[] labels,forestLabels;TMP_Text title,legend;AramaDepths depths;Health hp;PlayerController control;int current=-1,forestCurrent=-1;
  readonly string[] forestKeys={"entrance","ruins","grove","ravine","pendulum","bridge","bellwood","arena","aftermath","nodes","heart","dawn"};
  readonly string[] forestRu={"Вход","Западные руины","Роща","Ущелье","Маятники","Мост","Колокольный\nлес","Регент","Восточная арка","Сад узлов","Матерь корней","Рассветная арка"};
  readonly string[] forestEn={"Entrance","Western ruins","Grove","Ravine","Pendulums","Bridge","Bellwood","Regent","Eastern arch","Node garden","Mother of Roots","Dawn Arch"};
  readonly string[] keys={"return","sanctuary","underpass","garden","shieldhall","rootwell"};
  readonly string[] russian={"Западный подъём","Святилище\nФонарь","Под старым мостом","Сад семян","Зал стража","Корневой колодец\nФонарь"};
  readonly string[] english={"Western ascent","Sanctuary\nLantern","Under the bridge","Seed garden","Shield hall","Rootwell\nLantern"};
  void Awake(){instance=this;LastCloseFrame=-1;depths=GetComponent<AramaDepths>();hp=GetComponent<Health>();control=GetComponent<PlayerController>();Build();}
  void Update(){
   if(InventoryUI.IsOpen||InventoryUI.LastCloseFrame==Time.frameCount)return;
   if(depths.IsInside){float x=transform.position.x;current=x<85?0:x<114?1:x<141?2:x<168?3:x<213?4:5;AramaProgress.Discover(keys[current]);}else current=-1;float px=transform.position.x;forestCurrent=depths.IsInside?-1:px<10?0:px<45?1:px<61?2:px<100?3:px<133?4:px<156?5:px<177?6:px<212?7:px<258?8:px<330?9:px<376?10:11;if(forestCurrent>=0)AramaProgress.Discover("forest-"+forestKeys[forestCurrent]);
   if(Input.GetKeyDown(KeyCode.M)){if(IsOpen)Close();else Open();}
   if(IsOpen&&Input.GetKeyDown(KeyCode.Escape))Close();
  }
  public bool Open(){if(!hp||hp.IsDead||control.IsControlLocked||Time.timeScale<=0)return false;var hud=FindObjectOfType<PlayerHUD>();if(hud)hud.CloseCharacterPanel();title.text=RootwaysText.Pick("АРАМА — КОРНЕВЫЕ ПУТИ","ARAMA — ROOTWAYS");legend.text=RootwaysText.Pick("Золото: вы здесь · Бирюза: посещено · Серый: рассказ Хранителя\nЛесная роща ← западный подъём                         Корневой колодец ← арена\nM / ESC — закрыть карту","Gold: you are here · Teal: visited · Grey: Keeper's sketch\nForest grove ← western ascent                         Rootwell ← arena\nM / ESC — close map");
    returnLink.SetActive(AramaProgress.RootStepUnlocked||AramaProgress.Visited("return"));descentLink.SetActive(AramaProgress.RootStepUnlocked||AramaProgress.Visited("rootwell"));
    legend.text=AramaJourney.Direction+"\n\n"+legend.text;for(int i=0;i<forestKeys.Length;i++){bool visited=AramaProgress.Visited("forest-"+forestKeys[i]);forestBoxes[i].color=i==forestCurrent?new Color(.45f,.33f,.1f):visited?new Color(.09f,.28f,.25f):new Color(.1f,.12f,.18f);forestLabels[i].text=visited?RootwaysText.Pick(forestRu[i],forestEn[i]):"?";}
    bool sketch=AramaProgress.Has(LanternKeeper.Helped);for(int i=0;i<6;i++){bool visited=AramaProgress.Visited(keys[i]);boxes[i].color=i==current?new Color(.45f,.33f,.1f):visited?new Color(.09f,.28f,.25f):new Color(.1f,.12f,.18f);labels[i].text=visited||sketch?RootwaysText.Pick(russian[i],english[i]):"?";}panel.SetActive(true);Time.timeScale=0;return true;}
  public void Close(){if(!panel||!panel.activeSelf)return;panel.SetActive(false);LastCloseFrame=Time.frameCount;Time.timeScale=1;}
  void Build(){var canvasGo=new GameObject("Rootways area map");canvasObject=canvasGo;var canvas=canvasGo.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=170;var scaler=canvasGo.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
   panel=new GameObject("Area map panel",typeof(RectTransform));panel.transform.SetParent(canvasGo.transform,false);var rect=panel.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;AternaUIStyle.Frame(panel.AddComponent<Image>(),AternaUISkin.Current?AternaUISkin.Current.panel:null,3);BuildForest();for(int i=1;i<forestKeys.Length;i++){var edge=Link("Surface path",new[]{new Vector2((i-1-(forestKeys.Length-1)*.5f)*130,160),new Vector2((i-(forestKeys.Length-1)*.5f)*130,160)},Vector2.zero,"");edge.SetActive(true);edge.transform.SetAsFirstSibling();}
   title=Text(panel.transform,new Vector2(0,330),new Vector2(1400,90),38);legend=Text(panel.transform,new Vector2(0,-230),new Vector2(1500,200),24);boxes=new Image[6];labels=new TMP_Text[6];for(int i=0;i<6;i++){var go=new GameObject("Room "+keys[i],typeof(RectTransform));go.transform.SetParent(panel.transform,false);var r=go.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2((i-2.5f)*230,-40);r.sizeDelta=new Vector2(205,130);boxes[i]=go.AddComponent<Image>();labels[i]=Text(go.transform,Vector2.zero,new Vector2(185,110),25);if(i<5)Text(panel.transform,new Vector2((i-2)*230,-40),new Vector2(30,40),25).text="·";}
   returnLink=Link("Western return connection",new[]{new Vector2(-575,25),new Vector2(-575,95),new Vector2(-455,95),new Vector2(-455,117.5f)},new Vector2(-575,65),"↑");
   descentLink=Link("Rootwell descent connection",new[]{new Vector2(575,25),new Vector2(575,95),new Vector2(325,95),new Vector2(325,117.5f)},new Vector2(625,70),"SHIFT ↓");panel.SetActive(false);
  }
  GameObject Link(string name,Vector2[] points,Vector2 labelAt,string caption){var root=new GameObject(name,typeof(RectTransform));root.transform.SetParent(panel.transform,false);var rect=root.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);rect.anchoredPosition=Vector2.zero;for(int i=1;i<points.Length;i++){var segment=new GameObject("Path",typeof(RectTransform));segment.transform.SetParent(root.transform,false);var r=segment.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.anchoredPosition=(points[i-1]+points[i])*.5f;r.sizeDelta=new Vector2(Vector2.Distance(points[i-1],points[i]),3);r.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(points[i].y-points[i-1].y,points[i].x-points[i-1].x)*Mathf.Rad2Deg);var image=segment.AddComponent<Image>();image.color=new Color(.2f,.65f,.55f);image.raycastTarget=false;}var label=Text(root.transform,labelAt,new Vector2(100,30),16);label.text=caption;root.SetActive(false);return root;}
  void BuildForest(){forestBoxes=new Image[forestKeys.Length];forestLabels=new TMP_Text[forestKeys.Length];for(int i=0;i<forestKeys.Length;i++){var go=new GameObject("Forest room "+forestKeys[i],typeof(RectTransform));go.transform.SetParent(panel.transform,false);var r=go.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2((i-(forestKeys.Length-1)*.5f)*130,160);r.sizeDelta=new Vector2(120,85);forestBoxes[i]=go.AddComponent<Image>();forestLabels[i]=Text(go.transform,Vector2.zero,new Vector2(110,80),20);forestLabels[i].enableAutoSizing=true;forestLabels[i].fontSizeMin=16;forestLabels[i].fontSizeMax=20;}}
  TMP_Text Text(Transform parent,Vector2 p,Vector2 size,float font){var go=new GameObject("Map label",typeof(RectTransform));go.transform.SetParent(parent,false);var rect=go.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);rect.anchoredPosition=p;rect.sizeDelta=size;var text=go.AddComponent<TextMeshProUGUI>();text.font=mapFont?mapFont:TMP_Settings.defaultFontAsset;text.fontSize=font;text.alignment=TextAlignmentOptions.Center;text.color=new Color(.93f,.9f,.77f);text.enableWordWrapping=true;return text;}
  void OnDestroy(){Close();if(canvasObject)Destroy(canvasObject);if(instance==this)instance=null;}
 }
}




