using UnityEngine;
using TMPro;
using Aterna.Arama;
namespace Aterna.Batava
{
    public sealed class BatavaWorld:MonoBehaviour
    {
        public static GameObject Player{get;private set;}
        public static bool MapOpen{get;private set;}
        public static int MapClosedFrame{get;private set;}=-1;
        public TMP_Text objective,mapText;public GameObject mapPanel;public Transform valve;
        Vector3 spawn;float waterGrace;
        void Awake(){MapOpen=false;MapClosedFrame=-1;Player=GameObject.FindGameObjectWithTag("Player");}
        void Start(){if(mapPanel)AternaUIStyle.Frame(mapPanel.GetComponent<UnityEngine.UI.Image>(),AternaUISkin.Current?AternaUISkin.Current.panel:null,3);var checkpoints=FindObjectsOfType<BatavaInteraction>();foreach(var c in checkpoints)if(c.kind==BatavaInteraction.Kind.Lantern&&c.id==BatavaProgress.Current.checkpoint)spawn=c.spawn;SetSpawn(spawn);Player.GetComponent<AramaTraversal>().ReturnToCheckpoint();}
        public void SetSpawn(Vector3 value){spawn=value;Player.GetComponent<AramaTraversal>().SetCheckpoint(value);}
        public void Notify(string message){var hud=FindObjectOfType<PlayerHUD>();if(hud)hud.ShowNotification(message);}
        public void OpenValve(){BatavaProgress.Current.valve=true;BatavaProgress.Save();if(valve)valve.gameObject.SetActive(false);}
        public void WaterReturn(){if(Time.time<waterGrace||Player.GetComponent<Health>().IsDead||Time.timeScale<=0)return;waterGrace=Time.time+1.5f;DifficultyRules.Hazard(Player.GetComponent<Health>());if(!Player.GetComponent<Health>().IsDead)Player.GetComponent<AramaTraversal>().ReturnToCheckpoint();Notify(BatavaProgress.Text("Нужно Погружение","Dive required"));}
        void Update()
        {
            if(!Player)return;var hp=Player.GetComponent<Health>();
            if(objective)objective.gameObject.SetActive(false);
            if(MapOpen){if(Input.GetKeyDown(KeyCode.M)||Input.GetKeyDown(KeyCode.Escape)||hp.IsDead)CloseMap();return;}
            if(hp.IsDead||Time.timeScale<=0||Player.GetComponent<PlayerController>().IsControlLocked)return;
            int zone=BatavaMapDiagram.Zone(Player.transform.position);if(!BatavaProgress.Current.rooms.Contains(zone)){BatavaProgress.Current.rooms.Add(zone);BatavaProgress.Save();}
            if(Input.GetKeyDown(KeyCode.M)){OpenMap();return;}            if(Input.GetKeyDown(KeyCode.E))BatavaUseRouter.Use(Player);
        }
        public void OpenMap()
        {
            if(!Player||MapOpen||Time.timeScale<=0||Player.GetComponent<Health>().IsDead||Player.GetComponent<PlayerController>().IsControlLocked)return;
            MapOpen=true;mapPanel.SetActive(true);Time.timeScale=0;mapText.rectTransform.anchoredPosition=new Vector2(0,350);mapText.rectTransform.sizeDelta=new Vector2(1280,90);mapText.fontSize=30;mapText.text=BatavaProgress.Text("БАТАВА — МЕДНЫЕ ТОПИ","BATAVA — COPPER MARSHES");BatavaMapDiagram.Draw(mapPanel,Player);
        }
        void CloseMap(){MapOpen=false;MapClosedFrame=Time.frameCount;if(mapPanel)mapPanel.SetActive(false);Time.timeScale=1;}
        void OnDisable(){if(MapOpen)CloseMap();Player=null;}
    }
}


