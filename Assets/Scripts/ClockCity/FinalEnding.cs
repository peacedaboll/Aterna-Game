using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using Aterna.Arama;

public sealed class FinalEnding:MonoBehaviour
{
    public enum EndingRoute { Unmet, Spared, Executed, Vesper }
    public const float CreditsDuration=32f;
    static FinalEnding instance;
    public static bool ReplayRequested;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]static void ResetReplay(){ReplayRequested=false;}
    public static bool Active=>instance&&instance.running;
    public bool Credits{get;private set;}
    public bool Running=>running;
    public bool PostCredits{get;private set;}
    public bool TitleVisible{get;private set;}
    public bool CreditsFinished{get;private set;}
    public bool QuitRequested{get;private set;}
    public int StoryStep{get;private set;}
    public float CreditsElapsed=>rollTime;
    public EndingRoute Route{get;private set;}
    public event Action<string,string> DialogueShown;
    bool running,outroComplete;float rollTime;
    Canvas canvas;TMP_Text words,speaker,hint;RectTransform painting,roll;
    PlayerController player;Coroutine story;Image shade;
    void Awake(){instance=this;}
    void Start(){player=FindObjectOfType<PlayerController>();if(ClockProgress.Finale.bossDefeated&&(!ClockProgress.Finale.completed||ReplayRequested)){ReplayRequested=false;Begin();}}
    public static EndingRoute SelectRoute(bool secretHero,bool spared,bool killed)=>killed?EndingRoute.Executed:secretHero&&spared?EndingRoute.Vesper:spared?EndingRoute.Spared:EndingRoute.Unmet;
    public void Begin()
    {
        if(running||!player||player.GetComponent<Health>().IsDead||!ClockProgress.Finale.bossDefeated)return;
        var fate=Aterna.Batava.BatavaProgress.Current;Route=SelectRoute(VesperPlayer.Selected,fate.vesperSpared,fate.vesperKilled);
        running=true;Time.timeScale=1;player.SetCinematicControl(true);story=StartCoroutine(Epilogue());
    }
    void CreateStage()
    {
        canvas=AternaUIStyle.Canvas("Unknown cliffhanger",110);canvas.gameObject.AddComponent<GraphicRaycaster>();
        var backdrop=AternaUIStyle.Box(canvas.transform,"Unknown",Vector2.zero,new Vector2(1920,1080),Color.white);backdrop.sprite=Resources.Load<Sprite>("Ending/Archivist");painting=backdrop.rectTransform;
        if(backdrop.sprite){float aspect=backdrop.sprite.rect.width/backdrop.sprite.rect.height;painting.sizeDelta=aspect>16f/9?new Vector2(1080*aspect,1080):new Vector2(1920,1920/aspect);}
        AternaUIStyle.Box(canvas.transform,"Letterbox top",new Vector2(0,510),new Vector2(2200,90),Color.black);AternaUIStyle.Box(canvas.transform,"Letterbox bottom",new Vector2(0,-510),new Vector2(2200,90),Color.black);
        var card=AternaUIStyle.Box(canvas.transform,"Dialogue",new Vector2(0,-340),new Vector2(1500,200),AternaUIStyle.Ink);AternaUIStyle.Frame(card,null);
        speaker=AternaUIStyle.Label(card.transform,"Speaker",new Vector2(0,61),new Vector2(1380,36),23,null);speaker.color=AternaUIStyle.Gold;
        words=AternaUIStyle.Label(card.transform,"Dialogue words",new Vector2(0,-5),new Vector2(1360,95),32,null);words.gameObject.AddComponent<DialogueMotion>();
        hint=AternaUIStyle.Label(canvas.transform,"Story controls",new Vector2(0,-490),new Vector2(1200,36),18,null);hint.text="";
        shade=AternaUIStyle.Box(canvas.transform,"Fade",Vector2.zero,new Vector2(5000,3500),Color.black);shade.raycastTarget=true;
    }
    IEnumerator Fade(float from,float to,float duration)
    {
        for(float t=0;t<duration;t+=Time.unscaledDeltaTime){shade.color=new Color(0,0,0,Mathf.Lerp(from,to,t/duration));yield return null;}shade.color=new Color(0,0,0,to);
    }
    IEnumerator Line(string name,string text,float duration=2)
    {
        StoryStep++;speaker.text=name;words.text=text;DialogueShown?.Invoke(name,text);
        yield return new WaitForSecondsRealtime(text.Length*.022f+duration);
    }
    IEnumerator Epilogue()
    {
        CreateStage();hint.text=RootwaysText.Pick("E: титры","E: credits");yield return Fade(1,0,1.8f);
        yield return Line("?",RootwaysText.Pick("Три печати сняты. Наконец-то.","Three seals broken. At last."));
        EncounterCameraShake.Play(.5f,.07f);Aterna.Audio.AternaAudio.Play(Aterna.Audio.SoundCue.Gate);
        if(Route==EndingRoute.Vesper){yield return Line(RootwaysText.Pick("ВЕСПЕР","VESPER"),RootwaysText.Pick("Рад тебя видеть, мой друг.","Good to see you, my friend."));yield return Line("?",RootwaysText.Pick("И я тебя, Веспер. Прошло слишком много времени.","And you, Vesper. It has been too long."));}
        else{yield return Line(RootwaysText.Pick("СТРАННИЦА","WANDERER"),RootwaysText.Pick("Кто ты?","Who are you?"));yield return Line("?",RootwaysText.Pick("Ты открыла дверь изнутри. Теперь я могу вернуться.","You opened the door from within. Now I can return."));}
        yield return Line("?",RootwaysText.Pick("Не оборачивайся.","Do not turn around."),1.3f);
        yield return Fade(0,1,.6f);ShowCredits();
    }
    // E can leave the opening dialogue, but never advances credits, the title or the extra ending.
    public void Advance()
    {
        if(!running||Credits||PostCredits||TitleVisible)return;
        if(story!=null)StopCoroutine(story);ShowCredits();
    }
    void ShowCredits()
    {
        if(Credits)return;Credits=true;ClockProgress.Finale.completed=true;ClockProgress.Finale.checkpoint=2;ClockProgress.SaveFinal();CampaignProgress.StoreOwnedEquipment(player.gameObject);
        if(canvas)Destroy(canvas.gameObject);painting=null;canvas=AternaUIStyle.Canvas("Aterna rolling credits",110);
        AternaUIStyle.Box(canvas.transform,"Credits background",Vector2.zero,new Vector2(5000,3500),new Color(.012f,.018f,.035f));
        var viewport=AternaUIStyle.Box(canvas.transform,"Credits viewport",Vector2.zero,new Vector2(1400,900),Color.clear);viewport.gameObject.AddComponent<RectMask2D>();
        var content=new GameObject("Animated credits",typeof(RectTransform));content.transform.SetParent(viewport.transform,false);roll=content.GetComponent<RectTransform>();roll.anchorMin=roll.anchorMax=new Vector2(.5f,.5f);roll.sizeDelta=new Vector2(1200,1850);roll.anchoredPosition=new Vector2(0,-1400);
        string[] roles={"ATERNA",RootwaysText.Pick("Сценарий","Story"),RootwaysText.Pick("Геймдизайн и уровни","Game and level design"),RootwaysText.Pick("Постановка и проверка на прочность","Direction and stress testing"),RootwaysText.Pick("Человек, который ещё раз переделал всё","The one who rebuilt it all again"),"Моральная поддержка и не только"};
        for(int i=0;i<roles.Length;i++){float y=800-i*285;AternaUIStyle.Label(roll,"Role "+i,new Vector2(0,y),new Vector2(1140,70),i==0?64:31,null).text=roles[i];if(i>0)AternaUIStyle.Label(roll,"Credit "+i,new Vector2(0,y-85),new Vector2(1100,80),40,null).text=i==5?"Митина Валерия":"Меняйлов Павел";}
        rollTime=0;story=StartCoroutine(CreditSequence());
    }
    IEnumerator CreditSequence()
    {
        while(rollTime<CreditsDuration){rollTime=Mathf.Min(CreditsDuration,rollTime+Time.unscaledDeltaTime);roll.anchoredPosition=new Vector2(0,Mathf.Lerp(-1400,1320,rollTime/CreditsDuration));yield return null;}
        CreditsFinished=true;shade=AternaUIStyle.Box(canvas.transform,"Credits fade",Vector2.zero,new Vector2(5000,3500),Color.clear);yield return Fade(0,1,.65f);
        Destroy(canvas.gameObject);canvas=AternaUIStyle.Canvas("Aterna continuation title",110);AternaUIStyle.Box(canvas.transform,"Black",Vector2.zero,new Vector2(5000,3500),Color.black);
        var title=AternaUIStyle.Label(canvas.transform,"Continuation title",Vector2.zero,new Vector2(1600,140),64,null);title.text="Aterna - 2027?";title.color=new Color(.94f,.90f,.78f);var group=title.gameObject.AddComponent<CanvasGroup>();group.alpha=0;TitleVisible=true;
        for(float t=0;t<1;t+=Time.unscaledDeltaTime){group.alpha=t;yield return null;}group.alpha=1;yield return new WaitForSecondsRealtime(6);
        for(float t=0;t<1.2f;t+=Time.unscaledDeltaTime){group.alpha=1-t/1.2f;yield return null;}group.alpha=0;TitleVisible=false;
        yield return SpecialEnding();
    }
    IEnumerator SpecialEnding()
    {
        Destroy(canvas.gameObject);CreateStage();PostCredits=true;yield return Fade(1,.12f,.8f);
        string heroine=RootwaysText.Pick("СТРАННИЦА","WANDERER");
        if(Route==EndingRoute.Executed){yield return Line("?",RootwaysText.Pick("Зря ты его убила... Ты за это заплатишь.","You should not have killed him... You will pay for it."),3.5f);}
        else if(Route==EndingRoute.Vesper){yield return Line("?",RootwaysText.Pick("Как в старые добрые?","Like old times?"),2.4f);yield return Line(RootwaysText.Pick("ВЕСПЕР","VESPER"),RootwaysText.Pick("Мы это ещё посмотрим!","We will see about that!"),2.5f);}
        else if(Route==EndingRoute.Spared){
            yield return Line("?",RootwaysText.Pick("Ты осознаешь свой выбор?","Do you understand your choice?"));
            yield return Line(heroine,RootwaysText.Pick("Ты про того, кто напал на меня?","You mean the one who attacked me?"));
            yield return Line("?",RootwaysText.Pick("Да","Yes"),1.2f);
            yield return Line(heroine,RootwaysText.Pick("Он тебе покажет!","He will show you!"));
            yield return Line("?",RootwaysText.Pick("Он со мной заодно","He is on my side"),2.5f);
        }else{
            yield return Line("?",RootwaysText.Pick("Рано или поздно ты поймёшь","Sooner or later you will understand"));
            yield return Line(heroine,RootwaysText.Pick("Что?","What?"),1.3f);
            yield return Line("?",RootwaysText.Pick("Тебе ещё предстоит это узнать","You have yet to find out"),2.5f);
        }
        yield return Fade(.12f,1,1.3f);yield return new WaitForSecondsRealtime(1.6f);outroComplete=true;
        if(Route==EndingRoute.Executed){QuitRequested=true;PlayerPrefs.Save();Application.Quit();yield break;}
        if(Route==EndingRoute.Vesper){PlayerPrefs.SetInt(CharacterSelection.SecondCycleKey,1);PlayerPrefs.Save();}
        ReturnToMap();
    }
    void Update(){if(!running)return;if(painting)painting.localScale=Vector3.one*(1.025f+.008f*Mathf.Sin(Time.unscaledTime*.25f));if(Input.GetKeyDown(KeyCode.E))Advance();}
    public void ReturnToMap(){if(!outroComplete||QuitRequested)return;if(player)player.SetCinematicControl(false);running=false;Time.timeScale=1;SceneManager.LoadScene("Map");}
    void OnDestroy(){if(player)player.SetCinematicControl(false);if(canvas)Destroy(canvas.gameObject);if(instance==this)instance=null;}
}
public static class CampaignCinematic
{
    public static bool Active=>VesperEncounter.StoryActive||FinalEnding.Active;
}