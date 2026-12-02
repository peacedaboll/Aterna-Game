using UnityEngine;
using UnityEngine.SceneManagement;
using Aterna.Arama;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

// The secret hero changes his own statistics, never the shared progression flags.
[DefaultExecutionOrder(600)]
public sealed class VesperPlayer:MonoBehaviour
{
    public static bool Selected=>CharacterSelection.IsVesper;
    public const float FirstDamage=420,SecondDamage=650,ThirdDamage=1100;
    public float Damage=>Combo==1?SecondDamage:Combo==2?ThirdDamage*(AramaProgress.Has(RelicTechnique.Edge)?1.2f:1):FirstDamage;
    public int Combo{get;private set;} public int CurrentFrame{get;private set;}
    public float LastSwing{get;private set;}=-100;
    public int CastVersion=>generation;public static Color VoidTint=>new Color(.65f,.5f,1);
    public bool IsEclipsing{get;private set;}
    public float EclipseRemaining=>Mathf.Max(0,nextEclipse-Time.time);
    float nextEclipse;int generation;
    SpriteRenderer art,original;PlayerShooting shooting;PlayerGrapple grapple;Health hp;PlayerCombat combat;PlayerAbilities abilities;Rigidbody2D body;float hurtUntil,nextFocus;InventoryCatalog ownCatalog;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void Boot(){SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded;}
    static void Loaded(Scene scene,LoadSceneMode mode){if(!Selected)return;var p=GameObject.FindGameObjectWithTag("Player");if(p&&!p.GetComponent<VesperPlayer>())p.AddComponent<VesperPlayer>();}
    public float Power {get;private set;}=100;
    public float PactRemaining=>Mathf.Max(0,nextPact-Time.time);
    public float BladesRemaining=>Mathf.Max(0,nextBlades-Time.time);
    public float PhaseRemaining=>Mathf.Max(0,nextPhase-Time.time);
    public bool ChainSelected{get;private set;}
    public bool SelectChain(bool selected){if(!hp||hp.IsDead||GetComponent<PlayerController>().IsControlLocked||IsEclipsing)return false;if(GetComponent<VesperLegacy>())GetComponent<VesperLegacy>().ClearWeapon();ChainSelected=selected;GetComponent<PlayerEquipment>().currentItem=PlayerEquipment.EquippedItem.Sword;combat.CancelForEquipmentChange();return true;}
    public void GainPower(float value){Power=Mathf.Min(100,Power+value);}public void RestorePower(){Power=100;}
    public void MeleeReward(){if(Time.time<nextFocus)return;nextFocus=Time.time+.45f;Power=Mathf.Min(100,Power+6);}
    public float LastChainAt{get;private set;}=-100;public Vector2 LastChainAnchor{get;private set;}
    float nextChain;int lastParries;
    int action=-1;float actionAt=-100,deathAt=-1,landAt=-100;bool airborne;
    public int MotionSheet{get;private set;}public int MotionFrame{get;private set;}
    float nextPact,nextBlades,nextPhase;float castAt=-100,phaseAt=-100;
    void Start()
    {
        shooting=GetComponent<PlayerShooting>();grapple=GetComponent<PlayerGrapple>();hp=GetComponent<Health>();body=GetComponent<Rigidbody2D>();combat=GetComponent<PlayerCombat>();abilities=GetComponent<PlayerAbilities>();original=GetComponent<SpriteRenderer>();
        hp.SetBaseHealth(100);hp.Damaged+=Hurt;
        GetComponent<PlayerEquipment>().currentItem=PlayerEquipment.EquippedItem.Sword;
        var arms=GetComponent<Aterna.Batava.BatavaArms>();if(arms)arms.AcceptSwordSelection();
        var go=new GameObject("Vesper playable drawing");go.transform.SetParent(transform,false);art=go.AddComponent<SpriteRenderer>();art.sortingOrder=original.sortingOrder;
        var inventory=GetComponent<InventoryUI>();if(inventory&&inventory.catalog)
        {
            ownCatalog=Instantiate(inventory.catalog);inventory.catalog=ownCatalog;
            ownCatalog.entries=new[]{
                Entry("sword","ЛКМ","Глефа затмения","Eclipse Glaive",StatsRu+BossStatsRu,StatsEn+BossStatsEn,InventoryCatalog.Category.Equipment,7),
                Entry("vesper-chain","2","Цепь Бездны","Abyss Chain","2 · Теневой скачок к опоре с инерцией. 10 натиска; откат 0,8 с.","2 · Shadow leap to an anchor with launch momentum. 10 onslaught; cooldown 0.8 s.",InventoryCatalog.Category.Equipment,8),
                Entry("vesper-pact","Q","Кровавый договор","Blood Pact","Q · Поглощение врага в радиусе 6: 700 урона и +25 HP при попадании. Цена 45; подготовка 0,7 с, откат 9 с.","Q · Drain an enemy within 6: 700 damage and +25 HP on a hit. Cost 45; channel 0.7 s, cooldown 9 s.",InventoryCatalog.Category.Abilities,9),
                Entry("vesper-blades","R","Серп пустоты","Void Crescent","R · Три серпа по 900 урона. 25 натиска, откат 4 с.","R · Three crescents, 900 damage each. 25 onslaught, cooldown 4 s.",InventoryCatalog.Category.Abilities,6),
                Entry("vesper-phase","Ctrl","Теневой натиск","Shadow Onslaught","Ctrl · Рывок с ударом 1400. 15 натиска, откат 1,5 с. Стены останавливают.","Ctrl · Charging strike for 1400. 15 onslaught, cooldown 1.5 s. Stops at walls.",InventoryCatalog.Category.Abilities,7),
                Entry("vesper-eclipse","F","Затмение","Eclipse","F · 3000 урона в радиусе 6. 60 натиска, откат 10 с. Урон прерывает.","F · 3000 damage within radius 6. 60 onslaught, cooldown 10 s. Damage interrupts.",InventoryCatalog.Category.Abilities,9),
                Entry("vesper-root-memory","","Память Корня","Root Memory","При находке возвращает здоровье и натиск.","Restores health and onslaught when found.",InventoryCatalog.Category.Relics,9),
                Entry("vesper-copper-memory","","Память Меди","Copper Memory","При находке возвращает здоровье и натиск.","Restores health and onslaught when found.",InventoryCatalog.Category.Relics,9),
                Entry("vesper-dial-memory","","Память Стрелки","Dial Memory","При находке возвращает здоровье и натиск.","Restores health and onslaught when found.",InventoryCatalog.Category.Relics,9),
                Entry("vesper-regulator","","Регулятор бездны","Abyss Regulator","Серпы: откат 3,5 с вместо 4 с.","Crescents cooldown: 3.5 s instead of 4 s.",InventoryCatalog.Category.Relics,9),
                Entry("vesper-hourglass","","Песок бездны","Abyss Sand","Цепь удерживает противовес на 0,6 с дольше.","The chain holds counterweights for 0.6 s longer.",InventoryCatalog.Category.Relics,9),
                Entry("vesper-silver-thread","","Серебряная связка","Silver Binding","Теневой натиск: откат 1,1 с вместо 1,5 с.","Shadow Onslaught cooldown: 1.1 s instead of 1.5 s.",InventoryCatalog.Category.Relics,7),
                Entry("vesper-retrograde","","Эхо стрелки","Hand Echo","Парирование возвращает 8 натиска.","A parry restores 8 onslaught.",InventoryCatalog.Category.Relics,9),
                Entry("vesper-wall","Space","Шаг по тени","Shadow Rebound","Shift · Теневая поступь через печать. Space у стены · отскок. ПКМ · стойка глефы; первые 0,18 с — парирование.","Shift · Shadow passage through a seal. Space at a wall · rebound. RMB · glaive guard; first 0.18 s parries.",InventoryCatalog.Category.Abilities,8)
            };
            if(CharacterSelection.VesperSecondCycleUnlocked)ownCatalog.entries=ownCatalog.entries.Concat(new[]{Entry("vesper-second-cycle","G","Эхо второго круга","Second Cycle Echo","G · волна бездны радиусом 8. 1500 урона, 25 натиска, откат 14 с.","G · abyss wave with an 8 radius. 1500 damage, 25 onslaught, 14 s cooldown.",InventoryCatalog.Category.Abilities,9)}).ToArray();
        }
    }
    InventoryCatalog.Entry Entry(string id,string rune,string ru,string en,string rd,string ed,InventoryCatalog.Category category,int frame)=>new InventoryCatalog.Entry{id=id,rune=rune,russianName=ru,englishName=en,russianDescription=rd+(category==InventoryCatalog.Category.Abilities&&id!="vesper-wall"?BossStatsRu:""),englishDescription=ed+(category==InventoryCatalog.Category.Abilities&&id!="vesper-wall"?BossStatsEn:""),category=category,icon=PersonalIcon(id,frame)};
    Sprite PersonalIcon(string id,int fallback){if(id.EndsWith("-memory")&&FinalArtSet.Current&&FinalArtSet.Current.memories!=null&&FinalArtSet.Current.memories.Length==3)return FinalArtSet.Current.memories[id=="vesper-root-memory"?0:id=="vesper-copper-memory"?1:2];if(id=="vesper-hourglass"&&ClockArt.Current)return ClockArt.Current.kit[3];var set=VesperMotionSet.Current;if(set&&set.icons!=null&&set.icons.Length==6){int i=id=="sword"?0:id=="vesper-chain"||id=="vesper-wall"?1:id=="vesper-pact"?2:id=="vesper-blades"?3:id=="vesper-phase"?4:5;return set.icons[i];}return VesperArt.Current.frames[fallback];}
    bool Ready()=>hp&&!hp.IsDead&&Time.timeScale>0&&!GetComponent<PlayerController>().IsControlLocked&&!IsEclipsing&&!combat.HasAttackPose&&(!grapple||!grapple.IsGrappling)&&(!GetComponent<PlayerDefence>()||!GetComponent<PlayerDefence>().Blocking)&&!AramaSanctuaryZone.Contains(transform.position);
    public bool LegacyReady()=>Ready();public bool TryLegacyPower(float value)=>Ready()&&Spend(value);public void LegacyPose(){action=1;actionAt=Time.time;}public void RefreshLegacyCharge(){nextPhase=Time.time;}
    bool Spend(float cost){if(Power<cost)return false;Power-=cost;return true;}
    float nextRift;public float RiftRemaining=>Mathf.Max(0,nextRift-Time.time);
    public bool TryRift(){if(!AramaProgress.Has(RelicTechnique.Ink)||!Ready()||Time.time<nextRift||!Spend(20))return false;nextRift=Time.time+6;action=2;actionAt=Time.time;StartCoroutine(Rift());return true;}
    IEnumerator Rift(){IsEclipsing=true;int cast=++generation;float side=transform.localScale.x<0?-1:1;Vector2 at=(Vector2)transform.position+Vector2.right*side*3;VesperEclipsePulse.SpawnAt(at,2.2f);yield return new WaitForSeconds(.25f);if(cast==generation&&!hp.IsDead&&!GetComponent<PlayerController>().IsControlLocked)foreach(var victim in FindObjectsOfType<Health>().Where(h=>Hostile(h)&&Vector2.Distance(h.transform.position,at)<3&&CombatVisibility.Clear(transform.position,h.transform.position)))VesperDamage.Hit(victim,450,VesperDamage.Kind.Charge,transform.position);if(cast==generation)IsEclipsing=false;}
    public bool TryShadowAnchor(Vector2 anchor)
    {
        if(!Ready()||Time.time<nextChain||Power<10)return false;
        Vector2 from=transform.position,delta=anchor-from;if(delta.magnitude<1.6f)return false;
        Vector2 destination=anchor-delta.normalized*1.4f;Vector2 travel=destination-from;var b=GetComponent<Collider2D>().bounds;
        foreach(var hit in Physics2D.BoxCastAll(b.center,(Vector2)b.size*.88f,0,travel.normalized,travel.magnitude,1<<3))
        {if(!hit.collider||hit.collider.isTrigger)continue;if(hit.collider.usedByEffector&&travel.y>0)continue;return false;}
        Power-=10;nextChain=Time.time+.8f;LastChainAt=Time.time;LastChainAnchor=anchor;
        body.position=destination;transform.position=destination;Physics2D.SyncTransforms();GetComponent<PlayerController>().ApplyTraversalMotion(new Vector2(Mathf.Clamp(delta.normalized.x*5,-5,5),Mathf.Clamp(delta.normalized.y*3,-3,3)),.12f);
        VesperChainEcho.Spawn(from,anchor);return true;
    }
    public bool TryPassage(){if(!Ready()||PhaseRemaining>0)return false;var passage=FindObjectsOfType<RootPassage>().OrderBy(p=>Vector2.Distance(p.transform.position,transform.position)).FirstOrDefault();if(!passage||Vector2.Distance(passage.transform.position,transform.position)>2.6f||Power<15)return false;if(!passage.TryTraverseActor(gameObject))return false;Power-=15;nextPhase=Time.time+1.5f;return true;}
    bool Hostile(Health e)=>e&&e!=hp&&!e.IsDead&&(e.GetComponent<ClockEnemy>()||e.GetComponent<ClockBoss>()||e.GetComponent<FinalEncounter>()||e.GetComponent<EnemyAI>()||e.GetComponent<AramaEnemy>()||e.GetComponent<RootGuard>()||e.GetComponent<AramaBoss>()||e.GetComponent<AramaFinalBoss>()||e.GetComponent<Aterna.Batava.BatavaActor>()||e.GetComponent<Aterna.Batava.BatavaBoss>()||e.GetComponent<Aterna.Batava.SluiceWarden>()||e.GetComponent<VesperEncounter>());
    public bool TryPact(){if(!Ready()||PactRemaining>0||Power<45)return false;var victim=FindObjectsOfType<Health>().Where(e=>Hostile(e)&&Vector2.Distance(e.transform.position,transform.position)<6&&CombatVisibility.Clear(transform.position,e.transform.position)).OrderBy(e=>Vector2.Distance(e.transform.position,transform.position)).FirstOrDefault();if(!victim)return false;Spend(45);action=0;actionAt=Time.time;nextPact=Time.time+9;StartCoroutine(Pact(victim));return true;}
    IEnumerator Pact(Health victim){IsEclipsing=true;int cast=++generation;VesperChainEcho.Spawn(transform.position,victim.transform.position);yield return new WaitForSeconds(.7f);if(cast==generation&&!hp.IsDead&&!GetComponent<PlayerController>().IsControlLocked&&Hostile(victim)&&Vector2.Distance(transform.position,victim.transform.position)<6&&CombatVisibility.Clear(transform.position,victim.transform.position)&&VesperDamage.Hit(victim,700,VesperDamage.Kind.Pact,transform.position))hp.Heal(25);if(cast==generation)IsEclipsing=false;}
    public bool TryBlades(){if(!Ready()||BladesRemaining>0||!Spend(25))return false;action=1;actionAt=Time.time;nextBlades=Time.time+(AramaProgress.Has("city.counterweight-cache")?3.5f:4);castAt=Time.time;float side=transform.localScale.x<0?-1:1;foreach(float angle in (AramaProgress.Has(RelicTechnique.ThornArm)?new[]{-18f,-6f,6f,18f}:new[]{-12f,0,12f}))VesperCrescent.Spawn(transform.position,Quaternion.Euler(0,0,angle)*(Vector2.right*side),hp,900);return true;}
    public bool TryPhase(){if(!Ready()||PhaseRemaining>0||!Spend(15))return false;action=2;actionAt=Time.time;nextPhase=Time.time+(AramaProgress.Has(RelicTechnique.CopperArm)?.8f:AramaProgress.Has("city.silver-thread")?1.1f:1.5f);phaseAt=Time.time;float side=transform.localScale.x<0?-1:1;GetComponent<PlayerController>().ApplyTraversalMotion(new Vector2(side*20,Mathf.Max(0,body.velocity.y)),.22f);StartCoroutine(ChargeHit());BriarBurst.Spawn(transform.position,Vector2.right*-side,12,VoidTint);return true;}
    IEnumerator ChargeHit(){var hit=new HashSet<Health>();for(float t=0;t<.22f;t+=Time.fixedDeltaTime){foreach(var c in Physics2D.OverlapCircleAll(transform.position,2)){var enemy=c.GetComponentInParent<Health>();if(enemy&&enemy!=hp&&hit.Add(enemy)&&CombatVisibility.Clear(transform.position,c.bounds.center))VesperDamage.Hit(enemy,1400,VesperDamage.Kind.Charge,transform.position);}yield return new WaitForFixedUpdate();}}
    void StrikeArea(float radius,float damage){var hit=new HashSet<Health>();foreach(var c in Physics2D.OverlapCircleAll(transform.position,radius)){var enemy=c.GetComponentInParent<Health>();if(enemy&&enemy!=hp&&hit.Add(enemy)&&CombatVisibility.Clear(transform.position,c.bounds.center))VesperDamage.Hit(enemy,damage,VesperDamage.Kind.Eclipse,transform.position);var bramble=c.GetComponentInParent<TechniqueBramble>();if(bramble)bramble.Break();}}
    public void Swing(){Combo=Time.time-LastSwing<.85f?(Combo+1)%3:0;LastSwing=Time.time;}
    void Hurt(float amount){hurtUntil=Time.time+.22f;generation++;IsEclipsing=false;}
    void Update(){if(!hp||hp.IsDead||Time.timeScale<=0||GetComponent<PlayerController>().IsControlLocked)return;var defence=GetComponent<PlayerDefence>();if(defence&&defence.Parries>lastParries){if(AramaProgress.Has("city.retrograde"))Power=Mathf.Min(100,Power+8*(defence.Parries-lastParries));lastParries=defence.Parries;}Power=Mathf.Min(100,Power+Time.deltaTime*3);var e=GetComponent<PlayerEquipment>();if(Input.GetKeyDown(KeyCode.Alpha2)||Input.GetKeyDown(KeyCode.Keypad2))SelectChain(true);if(Input.GetKeyDown(KeyCode.Alpha1)||Input.GetKeyDown(KeyCode.Keypad1))SelectChain(false);if(ChainSelected&&Input.GetMouseButtonDown(0)&&(!UnityEngine.EventSystems.EventSystem.current||!UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject()))GetComponent<PlayerGrapple>().TryShadowChain(Camera.main.ScreenToWorldPoint(Input.mousePosition));if(e.currentItem==PlayerEquipment.EquippedItem.Gun)e.currentItem=PlayerEquipment.EquippedItem.Sword;if(Input.GetKeyDown(KeyCode.LeftShift))TryPassage();if(Input.GetKeyDown(KeyCode.F))TryEclipse();if(Input.GetKeyDown(KeyCode.Q))TryPact();if(Input.GetKeyDown(KeyCode.R))TryBlades();if(Input.GetKeyDown(KeyCode.LeftControl))TryPhase();if(Input.GetKeyDown(KeyCode.G))TrySecondCycle();}
    float nextSecondCycle;public float SecondCycleRemaining=>Mathf.Max(0,nextSecondCycle-Time.time);
    public bool TrySecondCycle(){if(!CharacterSelection.VesperSecondCycleUnlocked||!Ready()||Time.time<nextSecondCycle||!Spend(25))return false;nextSecondCycle=Time.time+14;action=3;actionAt=Time.time;StartCoroutine(SecondCycle());return true;}
    IEnumerator SecondCycle(){IsEclipsing=true;int cast=++generation;VesperEclipsePulse.SpawnAt((Vector2)transform.position+Vector2.up,3.8f);yield return new WaitForSeconds(.35f);if(cast==generation&&!hp.IsDead&&!GetComponent<PlayerController>().IsControlLocked)StrikeArea(8,1500);if(cast==generation)IsEclipsing=false;}
    public bool TryEclipse(){if(!Ready()||EclipseRemaining>0||!Spend(60))return false;action=3;actionAt=Time.time;nextEclipse=Time.time+10;StartCoroutine(Eclipse());return true;}
    IEnumerator Eclipse(){IsEclipsing=true;int cast=++generation;VesperEclipsePulse.Spawn(this,cast);yield return new WaitForSeconds(.55f);if(cast==generation&&!hp.IsDead&&!GetComponent<PlayerController>().IsControlLocked){StrikeArea(6,3000);BriarBurst.Spawn(transform.position,Vector2.up,24,VoidTint);if(AramaProgress.Has(VesperLegacy.Heart)){yield return new WaitForSeconds(.25f);if(cast==generation&&!hp.IsDead&&!GetComponent<PlayerController>().IsControlLocked)StrikeArea(6,1500);}}if(cast==generation)IsEclipsing=false;}
    void LateUpdate(){if(!art||!VesperArt.Current||VesperArt.Current.frames.Length<12)return;original.enabled=false;if(DrawMotion())return;int index=0;if(hp.IsDead)index=11;else if(Time.time<hurtUntil)index=10;else if(abilities.IsBusy||IsEclipsing||Time.time-castAt<.22f)index=9;else if(Time.time-phaseAt<.25f)index=7;else if(shooting&&Time.time-shooting.LastShotAt<.18f)index=9;else if(Time.time-LastChainAt<.45f||grapple&&grapple.IsGrappling)index=8;else if(combat.HasAttackPose)index=Time.time-LastSwing<.1f?4:5+Combo;else if(!GetComponent<PlayerController>().IsGrounded)index=8;else if(Mathf.Abs(body.velocity.x)>.3f)index=1+(int)(Time.time*9)%3;art.sprite=VesperArt.Current.frames[index];bool rootLeft=transform.localScale.x<0;bool aimLeft=grapple&&grapple.IsGrappling?grapple.GrapplePoint.x<transform.position.x:shooting&&Time.time-shooting.LastShotAt<.18f?shooting.LastShotDirection.x<0:rootLeft;art.flipX=aimLeft!=rootLeft;CurrentFrame=index;var set=VesperArt.Current;bool measured=set.paintBounds!=null&&set.paintBounds.Length==set.frames.Length;var standing=measured?set.paintBounds[0]:set.frames[0].bounds;float scale=2.6f/(standing.size.y*Mathf.Abs(transform.lossyScale.y));float foot=transform.InverseTransformPoint(GetComponent<Collider2D>().bounds.min).y;float low=measured?set.paintBounds[index].min.y:0;art.transform.localScale=Vector3.one*scale;art.transform.localPosition=new Vector3(-standing.center.x*scale,foot-low*scale,0);}
    bool DrawMotion()
    {
        var set=VesperMotionSet.Current;if(!set)return false;var control=GetComponent<PlayerController>();var guard=GetComponent<PlayerDefence>();int sheet=0,frame=0;
        bool air=!control.IsGrounded;if(airborne&&!air)landAt=Time.time;airborne=air;
        float age=Time.time-actionAt;float duration=action==0?.7f:action==1?.45f:action==2?.32f:.8f;
        if(hp.IsDead){if(deathAt<0)deathAt=Time.time;sheet=2;frame=12+Mathf.Min(3,(int)((Time.time-deathAt)*4));}
        else if(Time.time<hurtUntil){sheet=1;frame=14;}
        else if(guard&&guard.Blocking){sheet=1;frame=guard.Parried&&Time.time-guard.HeldSince<.24f?13:12;}
        else if(guard&&Time.time-guard.LastWallJump<.2f)frame=15;
        else if(guard&&air&&guard.WallSide!=0&&body.velocity.y<=0)frame=14;
        else if(action>=0&&age<duration){sheet=3;frame=action*4+Mathf.Min(3,(int)(age/duration*4));}
        else if(combat.HasAttackPose){sheet=1;frame=Combo*4+Mathf.Min(3,(int)((Time.time-LastSwing)/.43f*4));}
        else if(Time.time-LastChainAt<.28f){sheet=3;frame=9+Mathf.Min(2,(int)((Time.time-LastChainAt)*10));}
        else if(air)frame=body.velocity.y>1.3f?10:body.velocity.y> -1?11:12;
        else if(Time.time-landAt<.14f)frame=13;
        else if(Mathf.Abs(body.velocity.x)>.25f)frame=4+(int)(Time.time*11)%6;
        else frame=(int)(Time.time*4)%4;
        float foot=transform.InverseTransformPoint(GetComponent<Collider2D>().bounds.min).y;
        art.enabled=true;art.flipX=false;MotionSheet=sheet;MotionFrame=frame;CurrentFrame=hp.IsDead?11:air?8:Mathf.Abs(body.velocity.x)>.25f?1:0;
        return set.Draw(art,sheet,frame,2.6f/Mathf.Abs(transform.lossyScale.y),foot);
    }
    void OnDestroy(){if(hp)hp.Damaged-=Hurt;if(original)original.enabled=true;if(ownCatalog)Destroy(ownCatalog);}
    public const string BossStatsRu="\nБоссы: 6% обычного урона. Один серп ≤6% HP; натиск ≤18%; F ≤25% HP. Финал: 2,5% урона, любой приём ≤8% общего запаса HP боя.";
    public const string BossStatsEn="\nBosses: 6% normal damage. Each crescent ≤6% HP; charge ≤18%; F ≤25% HP. Finale: 2.5% damage, every hit ≤8% of encounter total HP.";
    public static string BossStats=>RootwaysText.Pick(BossStatsRu,BossStatsEn);
    public static string StatsRu=>"ВЕСПЕР · "+DifficultyRules.PlayerHealth(true)+" HP · ГЛЕФА ЗАТМЕНИЯ\nКомбо: 420 → 650 → 1100\nНатиск: 100 · восстановление 3/с · попадание глефой +6\nQ Договор · R Серпы · Ctrl Натиск · F Затмение\nПКМ Защита · Space у стены Отскок";
    public static string StatsEn=>"VESPER · "+DifficultyRules.PlayerHealth(true)+" HP · ECLIPSE GLAIVE\nCombo: 420 → 650 → 1100\nOnslaught: 100 · regenerates 3/s · glaive hit +6\nQ Pact · R Crescents · Ctrl Charge · F Eclipse\nRMB Guard · Space at wall Rebound";
    public static string Stats=>RootwaysText.Pick(StatsRu,StatsEn);
}
