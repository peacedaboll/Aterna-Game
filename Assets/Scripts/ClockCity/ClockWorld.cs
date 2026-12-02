using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using Aterna.Arama;

[DefaultExecutionOrder(-60)]
public sealed class ClockWorld:MonoBehaviour
{
    public bool finale;public static bool MapOpen{get;private set;}public static int MapClosedFrame{get;private set;}=-1;
    public GameObject Player{get;private set;}public TMP_Text hint,objective;Canvas map,chapterCanvas;float notice;ClockInteraction[] interactions;ClockBoss[] bosses;FinalEncounter[] finalBosses;FinalTrial[] trials;float surveyAt;
    void Awake(){MapOpen=false;MapClosedFrame=-1;Player=GameObject.FindGameObjectWithTag("Player");}
    void Start()
    {
        interactions=FindObjectsOfType<ClockInteraction>();bosses=FindObjectsOfType<ClockBoss>();finalBosses=FindObjectsOfType<FinalEncounter>();trials=FindObjectsOfType<FinalTrial>();
        if(finale&&!ClockProgress.FinaleUnlocked){SceneManager.LoadScene("Map");return;}
        var rest=interactions.FirstOrDefault(i=>i.kind==ClockInteraction.Kind.Rest&&i.id==(finale?ClockProgress.Finale.checkpoint:ClockProgress.City.checkpoint));
        Vector3 spawn=rest?rest.transform.position+Vector3.left*1.8f+Vector3.up*1.33f:new Vector3(0,1.33f);
        Player.GetComponent<AramaTraversal>().SetCheckpoint(spawn);Player.GetComponent<AramaTraversal>().ReturnToCheckpoint();
        var canvas=AternaUIStyle.Canvas("Clock chapter interface",31);chapterCanvas=canvas;var h=AternaUIStyle.Box(canvas.transform,"Interaction",new Vector2(0,-355),new Vector2(1000,60),AternaUIStyle.Ink);AternaUIStyle.Frame(h,null);hint=AternaUIStyle.Label(h.transform,"Hint",Vector2.zero,new Vector2(950,45),22,null);
        objective=AternaUIStyle.Label(canvas.transform,"Chapter progress",new Vector2(0,465),new Vector2(900,50),24,null);
        Notify(finale?RootwaysText.Pick("НУЛЕВОЙ ЧАС","ZERO HOUR"):RootwaysText.Pick("ГОРОД ПОГАСШИХ ЧАСОВ","CITY OF EXTINGUISHED CLOCKS"));
    }
    public void Notify(string message){FindObjectOfType<PlayerHUD>()?.ShowNotification(message);}
    public bool UseNearest()
    {
        if(!Player||Player.GetComponent<Health>().IsDead||Player.GetComponent<PlayerController>().IsControlLocked||Time.timeScale<=0)return false;
        var item=Nearest();return item&&item.Use();
    }
    ClockInteraction Nearest(){ClockInteraction result=null;float best=2.9f*2.9f;foreach(var item in interactions){if(!item||!item.isActiveAndEnabled||!item.Available)continue;float d=(Player.transform.position-item.transform.position-Vector3.up).sqrMagnitude;if(d<best&&CombatVisibility.Clear(Player.transform.position,item.transform.position+Vector3.up)){best=d;result=item;}}return result;}
    void Survey(){if(finale||!Player)return;string room=ClockMaps.CityRoom(Player.transform.position);if(!ClockProgress.City.rooms.Contains(room)){ClockProgress.City.rooms.Add(room);ClockProgress.Save();}}
    string FinalGoalText(){foreach(var trial in trials)if(trial&&!trial.Ready&&Player.transform.position.x>trial.left&&Player.transform.position.x<trial.right&&Mathf.Abs(Player.transform.position.y-trial.floor)<15){if(trial.id==3)return RootwaysText.Pick("Отрази натиск в зале схождения","Repel the assault in the convergence hall");return RootwaysText.Pick(new[]{"Ростки ","Клапаны ","Стрелки "}[trial.id],new[]{"Growths ","Valves ","Hands "}[trial.id])+trial.Goals+" / "+trial.required;}return RootwaysText.Pick("Печати ","Seals ")+ClockProgress.Finale.trials.Count+" / 3";}
    void Update()
    {
        if(!Player)return;if(Time.time>surveyAt){surveyAt=Time.time+.4f;Survey();}var hp=Player.GetComponent<Health>();
        if(MapOpen){if(Input.GetKeyDown(KeyCode.M)||Input.GetKeyDown(KeyCode.Escape)||hp.IsDead)CloseMap();return;}
        bool available=!hp.IsDead&&Time.timeScale>0&&!Player.GetComponent<PlayerController>().IsControlLocked;
        if(objective){bool fight=(bosses.Any(b=>b.Engaged)||finalBosses.Any(b=>b.Engaged));objective.gameObject.SetActive(available&&!fight);objective.text=finale?FinalGoalText():RootwaysText.Pick("Циферблаты ","Dials ")+ClockProgress.City.dials.Count+" / 3";}
        if(hint){var nearest=available?Nearest():null;bool drop=available&&Player.GetComponent<PlayerController>().OnOneWayPlatform&&(bosses.Any(b=>b&&b.Engaged)||finalBosses.Any(b=>b&&b.Engaged));hint.transform.parent.gameObject.SetActive(nearest||drop);if(nearest)hint.text=nearest.Prompt;else if(drop)hint.text=RootwaysText.Pick("S + Пробел · спуститься сквозь платформу","S + Space · drop through platform");}
        if(!available)return;
        if(Input.GetKeyDown(KeyCode.M)){OpenMap();return;}if(Input.GetKeyDown(KeyCode.E))UseNearest();
    }
    public bool Leave()
    {
        if(!finale&&(!ClockProgress.City.widow||bosses.Any(b=>b.widow&&!b.DeathFinished)))return false;
        CampaignProgress.StoreOwnedEquipment(Player);if(!finale){ClockProgress.City.completed=true;ClockProgress.Save();}Time.timeScale=1;SceneManager.LoadScene("Map");return true;
    }
    public void OpenMap()
    {
        if(MapOpen||Time.timeScale<=0||!Player||Player.GetComponent<Health>().IsDead||Player.GetComponent<PlayerController>().IsControlLocked)return;
        MapOpen=true;Time.timeScale=0;map=AternaUIStyle.Canvas("Clock geographic map",170);var panel=AternaUIStyle.Box(map.transform,"Map panel",Vector2.zero,new Vector2(1430,850),AternaUIStyle.Ink);AternaUIStyle.Frame(panel,null);AternaUIStyle.Label(panel.transform,"Title",new Vector2(0,350),new Vector2(1300,80),30,null).text=finale?RootwaysText.Pick("НУЛЕВОЙ ЧАС","ZERO HOUR"):RootwaysText.Pick("ГОРОД ПОГАСШИХ ЧАСОВ","CITY OF EXTINGUISHED CLOCKS");
        Survey();if(finale)ClockMaps.Final(panel.transform,Player);else ClockMaps.City(panel.transform,Player,interactions);
        AternaUIStyle.Label(panel.transform,"Legend",new Vector2(0,-350),new Vector2(1250,45),22,null).text=finale?RootwaysText.Pick("Белый · вы    Золото · открытый путь    Серый · закрыт    M / Esc · закрыть","White · you    Gold · open route    Grey · locked    M / Esc · close"):RootwaysText.Pick("Белый · вы    Золото · фонари и циферблаты    M / Esc · закрыть","White · you    Gold · lanterns and dials    M / Esc · close");
    }
    public void CloseMap(){if(map)Destroy(map.gameObject);MapOpen=false;MapClosedFrame=Time.frameCount;Time.timeScale=1;}
    void OnDisable(){if(MapOpen)CloseMap();}
    void OnDestroy(){if(chapterCanvas)Destroy(chapterCanvas.gameObject);}
}
