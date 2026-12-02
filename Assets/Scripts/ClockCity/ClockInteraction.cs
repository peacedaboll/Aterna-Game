using UnityEngine;
using Aterna.Arama;
public sealed class ClockInteraction:MonoBehaviour
{
    public enum Kind{Rest,Phase,Dial,Hand,Chest,Npc,Exit,FinalExit,Transit,FinalGoal}
    public Color tint=Color.white;public Vector2 destination;public Kind kind;public int id;public string key;public SpriteRenderer art;LineRenderer hand;Material ink;LanternRest rest;
    public bool Available=>kind==Kind.Rest?CampaignDifficulty.RestAvailable(GetComponent<LanternRest>()):kind==Kind.Transit?(key=="zero.throne"?ClockProgress.Finale.trials.Count==3:key!=null&&key.StartsWith("zero.")?ClockProgress.FinaleUnlocked:ClockProgress.City.dials.Contains("roof")):kind==Kind.FinalGoal?GetComponent<FinalTrialGoal>()&&!GetComponent<FinalTrialGoal>().Activated&&!GetComponent<FinalTrialGoal>().trial.Ready:kind==Kind.Chest?!AramaProgress.Has(key):kind==Kind.Dial?!ClockProgress.City.dials.Contains(key):kind==Kind.Exit?ClockProgress.City.widow:kind!=Kind.FinalExit||ClockProgress.Finale.completed;
    public string PassageName=>RootwaysText.Pick(key=="zero.root"?"КОРЕНЬ":key=="zero.copper"?"МЕДЬ":key=="zero.dial"?"СТРЕЛКА":key=="zero.throne"?"ЗАЛ СХОЖДЕНИЯ":key=="zero.back"?"К УЗЛУ ПЕЧАТЕЙ":"СЛУЖЕБНЫЙ ХОД",key=="zero.root"?"ROOT":key=="zero.copper"?"COPPER":key=="zero.dial"?"DIAL":key=="zero.throne"?"CONVERGENCE HALL":key=="zero.back"?"TO SEAL NEXUS":"SERVICE PASSAGE");
    public string Prompt=>RootwaysText.Pick("E · ","E · ")+(kind==Kind.FinalGoal?RootwaysText.Pick("привести механизм в действие","operate mechanism"):kind==Kind.Transit?PassageName:kind==Kind.Rest?RootwaysText.Pick("отдохнуть","rest"):kind==Kind.Phase?RootwaysText.Pick("сменить ход часов","reverse clockwork"):kind==Kind.Dial?RootwaysText.Pick("запустить циферблат","start dial"):kind==Kind.Hand?RootwaysText.Pick("повернуть стрелку","turn hand")+" · "+new[]{"XII","III","VI","IX"}[ClockProgress.City.hands[id]]:kind==Kind.Npc?RootwaysText.Pick("часовщик","clockmaker"):kind==Kind.Chest?RootwaysText.Pick("открыть тайник","open cache"):RootwaysText.Pick("карта","map"));
    void Start()
    {
        if(kind==Kind.Rest){rest=GetComponent<LanternRest>();if(!rest)rest=gameObject.AddComponent<LanternRest>();rest.RestCompleted+=SavedRest;}
        if(kind==Kind.Hand){hand=gameObject.AddComponent<LineRenderer>();ink=new Material(Shader.Find("Sprites/Default"));hand.sharedMaterial=ink;hand.positionCount=2;hand.startWidth=.08f;hand.endWidth=.025f;hand.startColor=hand.endColor=new Color(1,.85f,.55f);hand.sortingOrder=8;}
    }
    void SavedRest(){var world=FindObjectOfType<ClockWorld>();if(!world)return;if(world.finale){ClockProgress.Finale.checkpoint=id;ClockProgress.SaveFinal();}else{ClockProgress.City.checkpoint=id;ClockProgress.Save();}world.Player.GetComponent<AramaTraversal>().SetCheckpoint(transform.position+Vector3.left*1.8f+Vector3.up*1.33f);}
    public bool Use()
    {
        if(kind==Kind.Rest&&!CampaignDifficulty.RestAvailable(GetComponent<LanternRest>()))return false;
        var world=FindObjectOfType<ClockWorld>();if(!world||!Available||Time.timeScale<=0||world.Player.GetComponent<Health>().IsDead||world.Player.GetComponent<PlayerController>().IsControlLocked)return false;
        switch(kind)
        {
            case Kind.FinalGoal:return GetComponent<FinalTrialGoal>().Activate();
            case Kind.Transit:foreach(var seal in FindObjectsOfType<BossArenaSeal>())if(seal.Locked)return false;world.Player.GetComponent<PlayerGrapple>()?.StopGrapple();var rb=world.Player.GetComponent<Rigidbody2D>();rb.velocity=Vector2.zero;rb.position=destination;world.Player.transform.position=destination;Physics2D.SyncTransforms();return true;
            case Kind.Rest:return rest&&rest.Rest();
            case Kind.Phase:ClockProgress.City.phase=1-ClockProgress.City.phase;ClockProgress.Save();return true;
            case Kind.Dial:if(key=="crypt"&&!ClockProgress.Calibrated){world.Notify(RootwaysText.Pick("Стрелки ещё не выровнены","The hands are not aligned"));return false;}return ClockProgress.Dial(key);
            case Kind.Hand:ClockProgress.Rotate(id);return true;
            case Kind.Chest:AramaProgress.Collect(key);AramaProgress.DiscoverSecret(key);AramaProgress.AwardExperience(key,15);if(key!=null&&key.StartsWith("zero.")){world.Player.GetComponent<Health>().Heal(1000);var v=world.Player.GetComponent<VesperPlayer>();if(v)v.RestorePower();else world.Player.GetComponent<PlayerAbilities>().RefillFocus();world.Notify(RootwaysText.Pick("Воспоминание возвращает силы","The memory restores your strength"));return true;}world.Notify(key=="city.counterweight-cache"?RootwaysText.Pick("Регулятор · техника восстанавливается быстрее","Regulator · faster technique cooldown"):key=="city.hourglass"&&VesperPlayer.Selected?RootwaysText.Pick("Песок бездны · цепь удерживает противовес дольше","Abyss Sand · longer counterweight hold"):key=="city.silver-thread"&&VesperPlayer.Selected?RootwaysText.Pick("Серебряная связка · натиск восстанавливается быстрее","Silver Binding · faster Onslaught cooldown"):key=="city.hourglass"?RootwaysText.Pick("Песочные часы · Секунда длится дольше","Hourglass · Second Hand lasts longer"):RootwaysText.Pick("Серебряная нить · корневой рывок восстанавливается быстрее","Silver Thread · root dash recovers faster"));return true;
            case Kind.Npc:if(!VesperPlayer.Selected)AramaProgress.Collect(LanternKeeper.Helped);ConversationCard.Show(transform,RootwaysText.Pick("ЧАСОВЩИК","CLOCKMAKER"),RootwaysText.Pick("Запусти три циферблата. Последний находится в крипте.","Three dials. The last is beneath the street. The crypt still bears the hand markings."));return true;
            case Kind.Exit:case Kind.FinalExit:return world.Leave();
        }return false;
    }
    void Update()
    {
        if(art&&(kind==Kind.Dial||kind==Kind.Chest||kind==Kind.Transit))art.color=Available?tint:new Color(tint.r*.4f,tint.g*.65f,tint.b*.65f,.45f);
        if(hand){float angle=-ClockProgress.City.hands[id]*Mathf.PI*.5f;Vector3 pivot=transform.position+Vector3.up*1.6f;hand.SetPosition(0,pivot);hand.SetPosition(1,pivot+new Vector3(-Mathf.Sin(angle),Mathf.Cos(angle))*.55f);}
    }
    void OnDestroy(){if(rest)rest.RestCompleted-=SavedRest;if(ink)Destroy(ink);}
}
