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
    public float Damage=>Combo==1?SecondDamage:Combo==2?ThirdDamage:FirstDamage;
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
    public float LastChainAt{get;private set;}=-100;public Vector2 LastChainAnchor{get;private set;}
    float nextChain;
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
                Entry("sword","ЛКМ","Глефа затмения","Eclipse Glaive",Stats,Stats,InventoryCatalog.Category.Equipment,7),
                Entry("vesper-chain","2","Цепь Бездны","Abyss Chain","2 · Теневой скачок к опоре с инерцией. 10 натиска; откат 0,8 с.","2 · Shadow leap to an anchor with launch momentum. 10 onslaught; cooldown 0.8 s.",InventoryCatalog.Category.Equipment,8),
                Entry("vesper-pact","Q","Кровавый договор","Blood Pact","Q · Поглощение врага в радиусе 6: 700 урона и +25 HP при попадании. Цена 45; подготовка 0,7 с, откат 9 с.","Q · Drain an enemy within 6: 700 damage and +25 HP on a hit. Cost 45; channel 0.7 s, cooldown 9 s.",InventoryCatalog.Category.Abilities,9),
                Entry("vesper-blades","R","Серп пустоты","Void Crescent","R · Три серпа по 900 урона. 25 натиска, откат 4 с.","R · Three crescents, 900 damage each. 25 onslaught, cooldown 4 s.",InventoryCatalog.Category.Abilities,6),
                Entry("vesper-phase","Ctrl","Теневой натиск","Shadow Onslaught","Ctrl · Рывок с ударом 1400. 15 натиска, откат 1,5 с. Стены останавливают.","Ctrl · Charging strike for 1400. 15 onslaught, cooldown 1.5 s. Stops at walls.",InventoryCatalog.Category.Abilities,7),
                Entry("vesper-eclipse","F","Затмение","Eclipse","F · 3000 урона в радиусе 6. 60 натиска, откат 10 с. Урон прерывает.","F · 3000 damage within radius 6. 60 onslaught, cooldown 10 s. Damage interrupts.",InventoryCatalog.Category.Abilities,9),
                Entry("vesper-wall","Space","Шаг по тени","Shadow Rebound","Shift · Теневая поступь через печать. Space у стены · отскок. ПКМ · стойка глефы; первые 0,18 с — парирование.","Shift · Shadow passage through a seal. Space at a wall · rebound. RMB · glaive guard; first 0.18 s parries.",InventoryCatalog.Category.Abilities,8)
            };
        }
    }
    InventoryCatalog.Entry Entry(string id,string rune,string ru,string en,string rd,string ed,InventoryCatalog.Category category,int frame)=>new InventoryCatalog.Entry{id=id,rune=rune,russianName=ru,englishName=en,russianDescription=rd,englishDescription=ed,category=category,icon=VesperArt.Current.frames[frame]};
    bool Ready()=>hp&&!hp.IsDead&&Time.timeScale>0&&!GetComponent<PlayerController>().IsControlLocked&&!IsEclipsing&&!combat.HasAttackPose&&(!grapple||!grapple.IsGrappling)&&(!GetComponent<PlayerDefence>()||!GetComponent<PlayerDefence>().Blocking)&&!AramaSanctuaryZone.Contains(transform.position);
    bool Spend(float cost){if(Power<cost)return false;Power-=cost;return true;}
    public bool TryShadowAnchor(Vector2 anchor)
    {
        if(!Ready()||Time.time<nextChain||Power<10)return false;
        Vector2 from=transform.position,delta=anchor-from;if(delta.magnitude<1.6f)return false;
        Vector2 destination=anchor-delta.normalized*1.4f;Vector2 travel=destination-from;var b=GetComponent<Collider2D>().bounds;
        foreach(var hit in Physics2D.BoxCastAll(b.center,(Vector2)b.size*.88f,0,travel.normalized,travel.magnitude,1<<3))
        {if(!hit.collider||hit.collider.isTrigger)continue;if(hit.collider.usedByEffector&&travel.y>0)continue;return false;}
        Power-=10;nextChain=Time.time+.8f;LastChainAt=Time.time;LastChainAnchor=anchor;
        body.position=destination;transform.position=destination;Physics2D.SyncTransforms();GetComponent<PlayerController>().ApplyBossKnockback(delta.normalized*18+Vector2.up*6,.4f);
        VesperChainEcho.Spawn(from,anchor);return true;
    }
    public bool TryPassage(){if(!Ready()||PhaseRemaining>0)return false;var passage=FindObjectsOfType<RootPassage>().OrderBy(p=>Vector2.Distance(p.transform.position,transform.position)).FirstOrDefault();if(!passage||Vector2.Distance(passage.transform.position,transform.position)>2.6f||Power<15)return false;if(!passage.TryTraverseActor(gameObject))return false;Power-=15;nextPhase=Time.time+1.5f;return true;}
    bool Hostile(Health e)=>e&&e!=hp&&!e.IsDead&&(e.GetComponent<ClockEnemy>()||e.GetComponent<ClockBoss>()||e.GetComponent<EnemyAI>()||e.GetComponent<AramaEnemy>()||e.GetComponent<RootGuard>()||e.GetComponent<AramaBoss>()||e.GetComponent<AramaFinalBoss>()||e.GetComponent<Aterna.Batava.BatavaActor>()||e.GetComponent<Aterna.Batava.BatavaBoss>()||e.GetComponent<Aterna.Batava.SluiceWarden>()||e.GetComponent<VesperEncounter>());
    public bool TryPact(){if(!Ready()||PactRemaining>0||Power<45)return false;var victim=FindObjectsOfType<Health>().Where(e=>Hostile(e)&&Vector2.Distance(e.transform.position,transform.position)<6&&CombatVisibility.Clear(transform.position,e.transform.position)).OrderBy(e=>Vector2.Distance(e.transform.position,transform.position)).FirstOrDefault();if(!victim)return false;Spend(45);nextPact=Time.time+9;StartCoroutine(Pact(victim));return true;}
    IEnumerator Pact(Health victim){IsEclipsing=true;int cast=++generation;VesperChainEcho.Spawn(transform.position,victim.transform.position);yield return new WaitForSeconds(.7f);if(cast==generation&&!hp.IsDead&&!GetComponent<PlayerController>().IsControlLocked&&Hostile(victim)&&Vector2.Distance(transform.position,victim.transform.position)<6&&CombatVisibility.Clear(transform.position,victim.transform.position)&&victim.TryTakeDamage(700))hp.Heal(25);if(cast==generation)IsEclipsing=false;}
    public bool TryBlades(){if(!Ready()||BladesRemaining>0||!Spend(25))return false;nextBlades=Time.time+4;castAt=Time.time;float side=transform.localScale.x<0?-1:1;foreach(float angle in new[]{-12f,0,12f})VesperCrescent.Spawn(transform.position,Quaternion.Euler(0,0,angle)*(Vector2.right*side),hp,900);return true;}
    public bool TryPhase(){if(!Ready()||PhaseRemaining>0||!Spend(15))return false;nextPhase=Time.time+1.5f;phaseAt=Time.time;float side=transform.localScale.x<0?-1:1;GetComponent<PlayerController>().ApplyBossKnockback(new Vector2(side*20,Mathf.Max(0,body.velocity.y)),.22f);StartCoroutine(ChargeHit());BriarBurst.Spawn(transform.position,Vector2.right*-side,12,VoidTint);return true;}
    IEnumerator ChargeHit(){var hit=new HashSet<Health>();for(float t=0;t<.22f;t+=Time.fixedDeltaTime){foreach(var c in Physics2D.OverlapCircleAll(transform.position,2)){var enemy=c.GetComponentInParent<Health>();if(enemy&&enemy!=hp&&hit.Add(enemy)&&CombatVisibility.Clear(transform.position,c.bounds.center))enemy.TryTakeDamage(1400);}yield return new WaitForFixedUpdate();}}
    void StrikeArea(float radius,float damage){var hit=new HashSet<Health>();foreach(var c in Physics2D.OverlapCircleAll(transform.position,radius)){var enemy=c.GetComponentInParent<Health>();if(enemy&&enemy!=hp&&hit.Add(enemy)&&CombatVisibility.Clear(transform.position,c.bounds.center))enemy.TryTakeDamage(damage);var bramble=c.GetComponentInParent<TechniqueBramble>();if(bramble)bramble.Break();}}
    public void Swing(){Combo=Time.time-LastSwing<.85f?(Combo+1)%3:0;LastSwing=Time.time;}
    void Hurt(float amount){hurtUntil=Time.time+.22f;generation++;IsEclipsing=false;}
    void Update(){if(!hp||hp.IsDead||Time.timeScale<=0||GetComponent<PlayerController>().IsControlLocked)return;Power=Mathf.Min(100,Power+Time.deltaTime*9);var e=GetComponent<PlayerEquipment>();e.hasGrappleHook=true;if(e.currentItem==PlayerEquipment.EquippedItem.Gun)e.currentItem=PlayerEquipment.EquippedItem.Sword;if(Input.GetKeyDown(KeyCode.LeftShift))TryPassage();if(Input.GetKeyDown(KeyCode.F))TryEclipse();if(Input.GetKeyDown(KeyCode.Q))TryPact();if(Input.GetKeyDown(KeyCode.R))TryBlades();if(Input.GetKeyDown(KeyCode.LeftControl))TryPhase();}
    public bool TryEclipse(){if(!Ready()||EclipseRemaining>0||!Spend(60))return false;nextEclipse=Time.time+10;StartCoroutine(Eclipse());return true;}
    IEnumerator Eclipse(){IsEclipsing=true;int cast=++generation;VesperEclipsePulse.Spawn(this,cast);yield return new WaitForSeconds(.55f);if(cast==generation&&!hp.IsDead&&!GetComponent<PlayerController>().IsControlLocked){StrikeArea(6,3000);BriarBurst.Spawn(transform.position,Vector2.up,24,VoidTint);}if(cast==generation)IsEclipsing=false;}
    void LateUpdate(){if(!art||!VesperArt.Current||VesperArt.Current.frames.Length<12)return;original.enabled=false;int index=0;if(hp.IsDead)index=11;else if(Time.time<hurtUntil)index=10;else if(abilities.IsBusy||IsEclipsing||Time.time-castAt<.22f)index=9;else if(Time.time-phaseAt<.25f)index=7;else if(shooting&&Time.time-shooting.LastShotAt<.18f)index=9;else if(Time.time-LastChainAt<.45f||grapple&&grapple.IsGrappling)index=8;else if(combat.HasAttackPose)index=Time.time-LastSwing<.1f?4:5+Combo;else if(!GetComponent<PlayerController>().IsGrounded)index=8;else if(Mathf.Abs(body.velocity.x)>.3f)index=1+(int)(Time.time*9)%3;art.sprite=VesperArt.Current.frames[index];bool rootLeft=transform.localScale.x<0;bool aimLeft=grapple&&grapple.IsGrappling?grapple.GrapplePoint.x<transform.position.x:shooting&&Time.time-shooting.LastShotAt<.18f?shooting.LastShotDirection.x<0:rootLeft;art.flipX=aimLeft!=rootLeft;CurrentFrame=index;var set=VesperArt.Current;bool measured=set.paintBounds!=null&&set.paintBounds.Length==set.frames.Length;var standing=measured?set.paintBounds[0]:set.frames[0].bounds;float scale=2.6f/(standing.size.y*Mathf.Abs(transform.lossyScale.y));float foot=transform.InverseTransformPoint(GetComponent<Collider2D>().bounds.min).y;float low=measured?set.paintBounds[index].min.y:0;art.transform.localScale=Vector3.one*scale;art.transform.localPosition=new Vector3(-standing.center.x*scale,foot-low*scale,0);}
    void OnDestroy(){if(hp)hp.Damaged-=Hurt;if(original)original.enabled=true;if(ownCatalog)Destroy(ownCatalog);}
    public static string Stats=>RootwaysText.Pick("ВЕСПЕР · 100 HP · ГЛЕФА ЗАТМЕНИЯ\nКомбо: 420 → 650 → 1100\nНатиск: 100 · восстановление 9/с\nQ Договор · R Серпы · Ctrl Натиск · F Затмение\nПКМ Защита · Space у стены Отскок","VESPER · 100 HP · ECLIPSE GLAIVE\nCombo: 420 → 650 → 1100\nOnslaught: 100 · regenerates 9/s\nQ Pact · R Crescents · Ctrl Charge · F Eclipse\nRMB Guard · Space at wall Rebound");
}
