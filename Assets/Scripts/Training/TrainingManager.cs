using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using Aterna.Arama;

public sealed class TrainingManager : MonoBehaviour
{
    public TMP_FontAsset font;
    public int CurrentKills { get; private set; }
    public int RequiredKills => 5;
    public int OptionalKills {get;private set;}
    public bool ObjectiveCompleted => CurrentKills>=RequiredKills && CrossedGap && (UsedHeavy||CampaignProgress.TrainingCompleted);
    public bool CrossedGap { get; private set; }
    public bool UsedHook { get; private set; }
    public bool UsedHeavy { get; private set; }
    public Vector2 SafePosition { get; private set; } = new Vector2(0,1.33f);
    public int Falls { get; private set; }
    public string Hint => hint ? hint.text : "";
    GameObject player,ui; Health hp; Rigidbody2D body; PlayerGrapple grapple;
    PlayerEquipment equipment; PlayerAbilities abilities; TrainingStudent student;
    TMP_Text objective,hint,exitSign; RootwaysLabel exitLabel; float skipHeld,restAt; bool loading;
    string Pick(string ru,string en)=>RootwaysText.Pick(ru,en);
    void Start()
    {
        player=GameObject.FindGameObjectWithTag("Player");hp=player.GetComponent<Health>();body=player.GetComponent<Rigidbody2D>();
        grapple=player.GetComponent<PlayerGrapple>();equipment=player.GetComponent<PlayerEquipment>();abilities=player.GetComponent<PlayerAbilities>();student=player.GetComponent<TrainingStudent>();
        var sign=GameObject.Find("Exit sign");if(sign){exitSign=sign.GetComponent<TMP_Text>();exitLabel=sign.GetComponent<RootwaysLabel>();}
        BuildUI();Refresh();
    }
    void Update()
    {
        if(!player||hp.IsDead||loading)return;
        if(Time.timeScale<=0){skipHeld=0;return;}
        float x=body.position.x;
        if(grapple.IsGrappling&&Mathf.Abs(grapple.GrapplePoint.x-52)<1||player.GetComponent<VesperPlayer>()&&Mathf.Abs(player.GetComponent<VesperPlayer>().LastChainAnchor.x-52)<1&&player.GetComponent<VesperPlayer>().LastChainAt>0)UsedHook=true;
        if(UsedHook&&x>=59)CrossedGap=true;
        if(abilities.HeavyRemaining>0||player.GetComponent<VesperPlayer>()&&player.GetComponent<VesperPlayer>().BladesRemaining>0)UsedHeavy=true;
        if(x>20&&x<45)SafePosition=new Vector2(21,1.33f);
        if(CrossedGap&&x>59)SafePosition=new Vector2(60,1.33f);
        if(body.position.y < -6)ReturnFromFall();
        if(Input.GetKeyDown(KeyCode.E))
        {
            if(Mathf.Abs(x-40)<3)TakeHook();
            else if(Mathf.Abs(x-64)<3)Rest();
            else if(Mathf.Abs(x-101)<3)TryLeave();
        }
        skipHeld=Input.GetKey(KeyCode.L)?skipHeld+Time.unscaledDeltaTime:0;
        if(skipHeld>=1.2f)SkipTraining();
        Refresh();
    }
    bool CanAct()=>player&&hp&&!hp.IsDead&&Time.timeScale>0&&!player.GetComponent<PlayerController>().IsControlLocked&&!abilities.IsBusy;
    public bool TakeHook()
    {
        if(!CanAct()||Mathf.Abs(body.position.x-40)>=3)return false;
        if(VesperPlayer.Selected)return player.GetComponent<VesperPlayer>().SelectChain(true);
        if(!equipment.hasGrappleHook)equipment.UnlockGrappleHook();
        AramaProgress.Collect(AramaProgress.CleaveRune);
        abilities.RestAtLantern("training-hook");return true;
    }
    public bool Rest()
    {
        if(!CanAct()||Mathf.Abs(body.position.x-64)>=3||Time.time<restAt)return false;
        if(VesperPlayer.Selected){restAt=Time.time+2;hp.Heal(hp.MaxHealth);player.GetComponent<VesperPlayer>().RestorePower();return true;}
        restAt=Time.time+2;student.healingUnlocked=true;AramaProgress.Collect(LanternKeeper.Helped);hp.Heal(hp.MaxHealth);abilities.RefillFocus();return true;
    }
    public void ReturnFromFall()
    {
        if(!CanAct())return;
        grapple.StopGrapple();body.velocity=Vector2.zero;body.position=SafePosition;player.transform.position=SafePosition;Falls++;
    }
    public void RegisterEnemyKilled(){CurrentKills=Mathf.Min(CurrentKills+1,RequiredKills);Refresh();}
    public void CompleteOptionalFoe(){OptionalKills++;if(OptionalKills==2){hp.SetBonusHealth(2);hp.Heal(1000);abilities.RefillFocus();}Refresh();}
    public bool TryLeave()
    {
        if(!CanAct()||!ObjectiveCompleted||Mathf.Abs(body.position.x-101)>=3)return false;
        CampaignProgress.CompleteTraining(player);loading=true;Time.timeScale=1;SceneManager.LoadScene("Map");return true;
    }
    public void SkipTraining()
    {
        if(!CanAct())return;loading=true;Time.timeScale=1;SceneManager.LoadScene("Map");
    }
    void Refresh()
    {
        if(!hint||!player)return;
        if(exitLabel){exitLabel.russian=ObjectiveCompleted?"E · КАРТА":"ВЫХОД";exitLabel.english=ObjectiveCompleted?"E · WORLD MAP":"EXIT";}
        if(exitSign)exitSign.text=ObjectiveCompleted?Pick("E · КАРТА","E · WORLD MAP"):Pick("ВЫХОД","EXIT");
        float x=body.position.x;
        objective.text=Pick("Стражи ","Sentinels ")+CurrentKills+" / "+RequiredKills+"   ·   "+Pick("Испытание ","Trial ")+OptionalKills+" / 2";
        string message;
        if(x<19)message=Pick("A / D: движение · Пробел: прыжок","A / D: move · Space: jump");
        else if(x<35)message=Pick("1: меч · ЛКМ: удар\nАтакуй после замаха противника.","1: sword · LMB: attack\nStrike after the enemy's windup.");
        else if(x<45)message=equipment.hasGrappleHook?Pick("2: крюк · ЛКМ по кольцу","2: hook · LMB on a ring"):Pick("E: взять крюк","E: take the grapple");
        else if(x<61)message=Pick("ЛКМ по кольцу: притянуться · Пробел: отпустить","LMB on a ring: pull · Space: release");
        else if(x<72)message=student.healingUnlocked?Pick("R: размах (1) · Q: лечение (2)","R: cleave (1) · Q: heal (2)"):Pick("E: отдых у фонаря","E: rest at the lantern");
        else if(x<96)message=Pick("Попадания мечом возвращают сосредоточение · R расходует 1 · Q расходует 2","Sword hits restore focus · R costs 1 · Q costs 2");
        else message=ObjectiveCompleted?Pick("E: выйти на карту","E: return to the map"):Pick("Победи 5 стражей, пройди переправу и примени R","Defeat 5 sentinels, cross the gap and use R");
        if(x>11&&x<27&&body.position.y>3)message=Pick("Верхние руины · 2 стража · награда: +2 здоровья","Upper ruins · 2 sentinels · reward: +2 health");
        if(VesperPlayer.Selected){if(x<19)message=Pick("A / D · движение · Space · прыжок и отскок у стены","A / D · move · Space · jump and wall rebound");else if(x<35)message=Pick("ЛКМ · комбо глефой · ПКМ · блок и парирование","LMB · glaive combo · RMB · guard and parry");else if(x<61)message=Pick("2 · Цепь Бездны · ЛКМ по кольцу · короткий теневой перенос","2 · Abyss Chain · LMB on ring · short shadow transfer");else if(x<96)message=Pick("1 · глефа · R · серпы · Q · договор · Ctrl · натиск · F · затмение","1 · glaive · R · crescents · Q · pact · Ctrl · charge · F · eclipse");else message=ObjectiveCompleted?Pick("E · выйти на карту","E · leave for map"):Pick("Одолей стражей, пройди цепью переправу и примени R","Defeat sentinels, cross with the chain and use R");}
        if(player.GetComponent<PlayerController>().OnOneWayPlatform)message+=Pick("\nS + Пробел · спуститься сквозь платформу","\nS + Space · drop through platform");
        hint.text=message+"\n<size=17>"+Pick("Удерживай L: пропустить обучение","Hold L: skip training")+"</size>";
    }
    void BuildUI()
    {
        ui=new GameObject("Training course guidance");var canvas=ui.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=20;
        var scaler=ui.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        objective=Panel("Course objective",new Vector2(1,1),new Vector2(-300,-85),new Vector2(550,65),25);
        hint=Panel("Contextual lesson",new Vector2(.5f,0),new Vector2(0,130),new Vector2(1220,90),24);
    }
    TMP_Text Panel(string name,Vector2 anchor,Vector2 pos,Vector2 size,int fontSize)
    {
        var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(ui.transform,false);var r=go.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=anchor;r.sizeDelta=size;r.anchoredPosition=pos;
        var image=go.AddComponent<Image>();AternaUIStyle.Frame(image,AternaUISkin.Current?AternaUISkin.Current.panel:null,5);image.raycastTarget=false;
        var label=new GameObject("Label",typeof(RectTransform));label.transform.SetParent(go.transform,false);var lr=label.GetComponent<RectTransform>();lr.anchorMin=Vector2.zero;lr.anchorMax=Vector2.one;lr.offsetMin=new Vector2(24,14);lr.offsetMax=new Vector2(-24,-14);
        var text=label.AddComponent<TextMeshProUGUI>();text.font=font;text.fontSize=fontSize;text.color=new Color(.95f,.91f,.8f);text.alignment=TextAlignmentOptions.Center;text.enableAutoSizing=true;text.fontSizeMin=18;text.fontSizeMax=fontSize;text.raycastTarget=false;return text;
    }
    void OnDestroy(){if(ui)Destroy(ui);}
}

