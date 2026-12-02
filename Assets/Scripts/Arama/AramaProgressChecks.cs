#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Aterna.Arama
{
    // Explicit opt-in integration check; never runs during ordinary gameplay.
    public sealed class AramaProgressChecks : MonoBehaviour
    {
        readonly List<string> results=new List<string>();
        string original; bool existed,restored; GameLanguage language;
        string Dir => Path.GetFullPath("docs/art/arama-progression/"+(Application.isEditor?"editor":"windows")+"/");
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap() { if(Environment.GetCommandLineArgs().Contains("-aramaProgressQA")) new GameObject("Arama progression integration check").AddComponent<AramaProgressChecks>(); }
        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);Application.runInBackground=true;Directory.CreateDirectory(Dir);
            existed=PlayerPrefs.HasKey(AramaProgress.SaveKey);original=PlayerPrefs.GetString(AramaProgress.SaveKey);language=GameSettings.RuntimeLanguage;
            PlayerPrefs.DeleteKey(AramaProgress.SaveKey);AramaProgress.Reload();
            var routine=Checks();
            while(true)
            {
                object current;
                try { if(!routine.MoveNext())break;current=routine.Current; }
                catch(Exception e) { results.Add("FAIL "+e);Finish();yield break; }
                yield return current;
            }
            results.Insert(0,"PASS — "+Application.unityVersion+" — "+(Application.isEditor?"Editor":"Windows Development Player"));Finish();
        }
        void Check(bool value,string message) { if(!value)throw new Exception(message);results.Add("PASS "+message); }
        static void Move(Rigidbody2D body,Vector2 p) { body.velocity=Vector2.zero;body.position=p;body.transform.position=p;Physics2D.SyncTransforms(); }
        static T Find<T>() where T:UnityEngine.Object => UnityEngine.Object.FindObjectOfType<T>(true);
        static void Size(int width,int height)
        {
#if UNITY_EDITOR
            var type=Type.GetType("AternaUIReview, Assembly-CSharp-Editor");type.GetMethod("SetSize",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{width,height});
#else
            Screen.SetResolution(width,height,false);
#endif
        }
        void Layout(GameObject panel)
        {
            Canvas.ForceUpdateCanvases();
            foreach(var text in panel.GetComponentsInChildren<TMP_Text>())
            {
                text.ForceMeshUpdate();Check(!text.isTextOverflowing,"Text fits: "+text.name+" at "+Screen.width+"x"+Screen.height);
                var corners=new Vector3[4];text.rectTransform.GetWorldCorners(corners);Check(corners.All(c=>c.x>=-1&&c.y>=-1&&c.x<=Screen.width+1&&c.y<=Screen.height+1),"Text stays on screen: "+text.name);
            }
        }
        IEnumerator Checks()
        {
            SceneManager.LoadScene("Arama");yield return new WaitForSecondsRealtime(1);
            var player=GameObject.FindGameObjectWithTag("Player");var body=player.GetComponent<Rigidbody2D>();var control=player.GetComponent<PlayerController>();var hp=player.GetComponent<Health>();var equipment=player.GetComponent<PlayerEquipment>();
            Check(Find<AramaBoss>().GetComponent<Health>().MaxHealth==350,"Boss has 350 HP; one original Arama scene");
            Check(!AramaProgress.Complete(),"Exit cannot complete level before boss defeat");
            control.enabled=false;Move(body,new Vector2(24,-3.07f));body.velocity=new Vector2(5,7);yield return new WaitForSeconds(1.45f);
            Check(body.position.x>30 && body.position.y>-3.3f,"Real physics jump clears first gap");
            Check(Mathf.Abs(Camera.main.transform.position.y+1.1f)<.02f,"Jump does not move background vertically");
            Move(body,new Vector2(49,-3.07f));yield return new WaitForSeconds(.2f);
            Check(AramaProgress.Checkpoint==1,"Actual checkpoint trigger saves checkpoint");
            var hook=FindObjectsOfType<AramaPersistentPickup>(true).Single(p=>p.itemId==AramaProgress.Hook);
            Move(body,hook.GetComponent<Collider2D>().bounds.center);yield return new WaitForSeconds(.2f);
            Check(equipment.hasGrappleHook&&AramaProgress.Has(AramaProgress.Hook)&&!hook.gameObject.activeSelf,"Actual pickup trigger unlocks and persists hook");
            var gun=FindObjectsOfType<AramaPersistentPickup>(true).Single(p=>p.itemId==AramaProgress.HunterCache);
            Move(body,gun.GetComponent<Collider2D>().bounds.center);yield return new WaitForSeconds(.2f);
            Check(equipment.hasGun&&AramaProgress.Has(AramaProgress.HunterCache),"Existing hunter cache also persists through its actual trigger");
            var shooting=player.GetComponent<PlayerShooting>();
            Check(shooting.Charges==3&&shooting.IsEquipped,"Thornshoot replaces saved Gun slot with three charges");
            Check(FindObjectsOfType<AramaEnemy>().All(e=>e.GetComponents<AramaDamageReaction>().Length==1),"Every enemy has exactly one damage reaction");
            GameSettings.PreviewLanguage(GameLanguage.Russian);yield return null;Layout(Find<BriarHUD>().panel);ScreenCapture.CaptureScreenshot(Dir+"thornshoot-hud-ru.png");yield return new WaitForEndOfFrame();
            Size(1280,960);yield return new WaitForSecondsRealtime(.4f);Layout(Find<BriarHUD>().panel);ScreenCapture.CaptureScreenshot(Dir+"thornshoot-hud-4x3.png");yield return new WaitForEndOfFrame();Size(1600,900);yield return new WaitForSecondsRealtime(.4f);
            player.transform.localScale=new Vector3(-1,1,1);yield return new WaitForEndOfFrame();Check(player.GetComponent<PlayerTechniqueVisual>().CurrentFrame==4,"Equipped launcher uses the new painted holding pose");
            Check(((player.transform.localScale.x<0)^player.GetComponent<SpriteRenderer>().flipX)==(shooting.AimDirection.x<0),"Painted launcher follows aim independently of movement facing");player.transform.localScale=Vector3.one;
            var enemy=FindObjectsOfType<AramaEnemy>().First(e=>e.kind==AramaEnemy.Kind.ThornCrawler);enemy.enabled=false;
            var enemyBody=enemy.GetComponent<Rigidbody2D>();enemyBody.bodyType=RigidbodyType2D.Kinematic;enemyBody.velocity=Vector2.zero;
            enemyBody.position=body.position+new Vector2(3,0);Physics2D.SyncTransforms();var enemyHP=enemy.GetComponent<Health>();float enemyBefore=enemyHP.CurrentHealth;var colliderSize=enemy.GetComponent<Collider2D>().bounds.size;
            Vector2 seedAim=((Vector2)enemy.GetComponent<Collider2D>().bounds.center-body.position-Vector2.up*.15f).normalized;
            Check(shooting.TryFire(seedAim),"A click-sized action fires a thorn seed");Check(!shooting.TryFire(seedAim),"Rapid repeat is blocked by shot cooldown");yield return new WaitForSeconds(.24f);
            Check(enemyHP.CurrentHealth==enemyBefore-15,"Swept thorn seed hits real crawler once for 15 damage");
            Check(enemy.GetComponent<AramaDamageReaction>().Reacting,"Crawler performs hit reaction");ScreenCapture.CaptureScreenshot(Dir+"thornshoot-damage.png");yield return new WaitForEndOfFrame();
            Check(enemy.GetComponent<Collider2D>().bounds.size==colliderSize,"Damage animation preserves collider size");
            yield return new WaitForSeconds(.3f);Check(!enemy.GetComponent<AramaDamageReaction>().Reacting,"Hit reaction recovers without changing collider");
            Check(shooting.TryFire(seedAim),"Second seed fires");yield return new WaitForSeconds(.5f);Check(shooting.TryFire(seedAim),"Third seed fires");
            Check(shooting.Charges==0&&!shooting.TryFire(seedAim),"Empty weapon cannot fire a fourth seed");
            Time.timeScale=0;float growth=shooting.RegrowProgress;yield return new WaitForSecondsRealtime(.4f);Check(shooting.RegrowProgress==growth,"Pause freezes seed regeneration");Time.timeScale=1;
            yield return new WaitForSeconds(2.1f);Check(shooting.Charges>0&&shooting.Charges<=3,"Seed regrows automatically");
            Check(shooting.TryFire(seedAim),"Regrown charge can fire");yield return new WaitForSeconds(.35f);Check(enemyHP.IsDead&&!enemy.GetComponent<Collider2D>().enabled,"Lethal seed disables the enemy hurtbox during its death animation");yield return new WaitForSeconds(.7f);Check(!enemy,"Enemy death animation finishes and destroys its GameObject");
            var wisp=FindObjectsOfType<AramaEnemy>().First(e=>e.kind==AramaEnemy.Kind.LanternWisp);wisp.enabled=false;var wispBody=wisp.GetComponent<Rigidbody2D>();wispBody.position=body.position+new Vector2(3,0);wispBody.velocity=Vector2.zero;Physics2D.SyncTransforms();
            yield return new WaitForSeconds(2.1f);float wispBefore=wisp.GetComponent<Health>().CurrentHealth;
            Time.timeScale=0;Check(!shooting.TryFire(Vector2.right),"Pause blocks firing even with a regrown charge");Time.timeScale=1;
            seedAim=((Vector2)wisp.GetComponent<Collider2D>().bounds.center-body.position-Vector2.up*.15f).normalized;Check(shooting.TryFire(seedAim),"Seed fires toward wisp");yield return new WaitForSeconds(.24f);
            Check(wisp.GetComponent<Health>().CurrentHealth==wispBefore-15&&wisp.GetComponent<AramaDamageReaction>().Reacting,"Seed hits trigger-based wisp and animates damage");
            Find<AramaShortcut>().Open();AramaProgress.Reload();
            Check(AramaProgress.ShortcutOpen&&AramaProgress.Has(AramaProgress.Hook),"Progress reload reads saved JSON");
            control.enabled=true;hp.TakeDamage(1000);yield return new WaitForSecondsRealtime(.8f);
            var gameOver=FindObjectsOfType<GameOverMenu>(true).Single(g=>g.name=="GameOverPanel");
            float landingWait=5f;
            while(!gameOver.gameObject.activeSelf&&landingWait>0f){yield return new WaitForSecondsRealtime(.1f);landingWait-=.1f;}
            Check(gameOver.gameObject.activeSelf&&Time.timeScale==0,"Death opens Game Over even on an untagged support; position="+body.position);
            gameOver.GetComponentsInChildren<Button>().Single(b=>b.onClick.GetPersistentMethodName(0)=="RestartGame").onClick.Invoke();yield return new WaitForSecondsRealtime(.7f);
            player=GameObject.FindGameObjectWithTag("Player");body=player.GetComponent<Rigidbody2D>();control=player.GetComponent<PlayerController>();hp=player.GetComponent<Health>();equipment=player.GetComponent<PlayerEquipment>();control.enabled=false;
            Check(equipment.hasGrappleHook&&equipment.hasGun&&Mathf.Abs(body.position.x-49)<.1f&&Find<AramaShortcut>().IsOpen,"Scene reload restores inventory, checkpoint, shortcut");
            Check(!FindObjectsOfType<AramaPersistentPickup>(true).Single(p=>p.itemId==AramaProgress.Hook).gameObject.activeSelf,"Collected hook does not respawn");
            var boss=Find<AramaBoss>();var bossHP=boss.GetComponent<Health>();var end=Find<AramaEndUI>();Move(body,new Vector2(185,-3.07f));yield return new WaitForSeconds(.2f);
            Check(boss.IsEngaged&&end.GetComponent<BossHealthView>().Visible,"Arena activates encounter and boss HUD");
            hp.CanTakeDamage=false;Move(body,new Vector2(201,1f));yield return new WaitForSeconds(.65f);
            Check(boss.GetComponent<Collider2D>().isTrigger && body.position.y < .3f,
                "Player falls through boss hurtbox instead of standing on its head");
            hp.CanTakeDamage=true;float contactHP=hp.CurrentHealth;
            Move(body,new Vector2(201,-2f));yield return new WaitForSeconds(.12f);
            Check(hp.CurrentHealth==contactHP-1 && Mathf.Abs(body.velocity.x)>6f,
                "Touching boss deals contact damage and physically knocks player away");
            float afterContact=hp.CurrentHealth;yield return new WaitForSeconds(.15f);
            Check(hp.CurrentHealth==afterContact,"Contact damage cannot repeat every physics frame");
            hp.Heal(100);
            bossHP.TakeDamage(25);Move(body,new Vector2(178,-3.07f));yield return new WaitForSeconds(.2f);
            Check(!boss.IsEngaged&&bossHP.CurrentHealth==350&&!AramaProgress.BossDefeated,"Retreat resets boss without saving false victory");
            Move(body,new Vector2(185,-3.07f));
            for(int frame=0;frame<40;frame++){yield return new WaitForSeconds(.17f);Check(boss.visual.color==Color.white,"Boss keeps neutral color without taking damage");}
            Check(boss.AttacksPerformed>=2,"Boss performs root strike and shockwave");
            Check(hp.CurrentHealth<hp.MaxHealth&&!hp.IsDead,"Boss attacks damage actual player");
            hp.Heal(100);
            float timeout = Time.time + 8f;
            while(boss.AttacksPerformed < 3 && Time.time < timeout) yield return null;
            Check(boss.AttacksPerformed >= 3 && body.position.x < 190f && !control.IsControlLocked && !hp.IsDead,
                "Third boss attack cannot teleport or kill a distant player");
            Move(body,new Vector2(178,-3.07f));yield return new WaitForSeconds(.2f);
            hp.Heal(100);
            Move(body,new Vector2(198.4f,-3.07f));
            timeout=Time.time+16f;
            while(!control.IsControlLocked&&Time.time<timeout)yield return null;
            Check(control.IsControlLocked,"Third attack grabs a nearby player");
            var grabArt = boss.GetComponent<AramaBossGrabAnimation>();
            Check(grabArt && grabArt.IsShowing && grabArt.Phase == "Hold" &&
                grabArt.anticipation && grabArt.hold && grabArt.throwing,
                "Boss has connected native anticipation, lift and throw animation clips");
            var colliderBeforeGrab = boss.GetComponent<Collider2D>().bounds.size;
            float grabStartY = body.position.y;
            Check(!player.GetComponent<Collider2D>().Distance(boss.GetComponent<Collider2D>()).isOverlapped,
                "Grab position does not embed player inside boss collider");
            ScreenCapture.CaptureScreenshot(Dir+"boss-grab.png");
            float beforeThrow=hp.CurrentHealth;
            Time.timeScale=0;var held=body.position;yield return new WaitForSecondsRealtime(.2f);
            Check(control.IsControlLocked&&body.position==held&&hp.CurrentHealth==beforeThrow,"Pause freezes boss grab");Time.timeScale=1;
            yield return new WaitForSeconds(.55f);
            Check(control.IsControlLocked && body.position.y > grabStartY + 1f &&
                boss.GetComponent<Collider2D>().bounds.size == colliderBeforeGrab,
                "Animated hand lifts player while boss gameplay collider remains unchanged");
            ScreenCapture.CaptureScreenshot(Dir+"boss-lift.png");
            control.enabled=true;
            while(control.IsControlLocked&&Time.time<timeout)yield return null;
            Check(!hp.IsDead&&hp.CurrentHealth==beforeThrow-boss.throwDamage,"Throw deals two HP rather than lethal 22 HP");
            Check(grabArt.IsShowing && grabArt.Phase == "Throw", "Throw sprite starts on the actual release frame");
            ScreenCapture.CaptureScreenshot(Dir+"boss-throw.png");
            yield return new WaitForSeconds(.1f);
            Check(body.velocity.x < -6f && !control.IsControlLocked,"Throw momentum survives ordinary movement update and releases controls");
            float releaseX=body.position.x;yield return new WaitForSeconds(.4f);
            Check(body.position.x < releaseX-3f,"Grab throw carries the player significantly farther before control resumes");
            control.enabled=false;
            Move(body,new Vector2(178,-3.07f));yield return new WaitForSeconds(.2f);
            Move(body,new Vector2(198.4f,-3.07f));hp.Heal(100);hp.CanTakeDamage=false;yield return new WaitForSeconds(.2f);
            Move(body,new Vector2(198.4f,-3.07f));player.transform.localScale=Vector3.one;yield return new WaitForSeconds(.2f);
            Check(equipment.TryEquip(PlayerEquipment.EquippedItem.Sword),"Sword is explicitly equipped after restoring saved equipment");
            float before=bossHP.CurrentHealth;typeof(PlayerCombat).GetMethod("TryAttack",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(player.GetComponent<PlayerCombat>(),null);yield return new WaitForSeconds(.3f);
            float swordDamage=(float)typeof(PlayerCombat).GetField("damage",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(player.GetComponent<PlayerCombat>());
            Check(bossHP.CurrentHealth==before-swordDamage,"Real sword overlap removes configured damage exactly once ("+swordDamage+"); HP before="+before+", after="+bossHP.CurrentHealth);
            bossHP.TakeDamage(1);yield return null;Check(boss.visual.color.g<.4f,"Boss flashes red only after damage");ScreenCapture.CaptureScreenshot(Dir+"morgrath-hit.png");yield return new WaitForEndOfFrame();yield return new WaitForSeconds(.2f);Check(boss.visual.color==Color.white,"Boss returns to neutral after hit flash");
            GameSettings.PreviewLanguage(GameLanguage.Russian);yield return new WaitForSeconds(.2f);ScreenCapture.CaptureScreenshot(Dir+"boss-hud-ru.png");yield return new WaitForEndOfFrame();
            Move(body,new Vector2(191,-3.07f));
            timeout=Time.time+20f;while(boss.CurrentAttack!="Volley"&&Time.time<timeout)yield return null;
            Check(boss.CurrentAttack=="Volley","Fixed pattern reaches the new thorn volley");
            yield return new WaitForSeconds(boss.CurrentWarningSeconds+.05f);
            var thorns=FindObjectsOfType<AramaBossProjectile>();
            Check(thorns.Length==3&&thorns.All(t=>t.Damage==2f),"First phase casts three actual two-damage projectiles");
            ScreenCapture.CaptureScreenshot(Dir+"boss-volley.png");
            hp.CanTakeDamage=true;float volleyHP=hp.CurrentHealth;yield return new WaitForSeconds(1.35f);
            Check(hp.CurrentHealth<volleyHP&&!hp.IsDead,"Actual swept boss projectile hits player");hp.CanTakeDamage=false;
            timeout=Time.time+8f;while(boss.CurrentAttack!="Rain"&&Time.time<timeout)yield return null;
            Check(boss.CurrentAttack=="Rain","Fixed pattern reaches sky rain");
            yield return new WaitForSeconds(boss.CurrentWarningSeconds+.05f);
            var warnings=FindObjectsOfType<AramaBossTelegraph>();
            Check(warnings.Length>=3,"Sky rain marks lanes before spawning damaging thorns");
            ScreenCapture.CaptureScreenshot(Dir+"boss-rain-warning.png");
            yield return new WaitForEndOfFrame();
            float[] markedLanes=warnings.Select(w=>w.transform.position.x).ToArray();
            Move(body,new Vector2(183,-3.07f));hp.CanTakeDamage=true;float dodgeHP=hp.CurrentHealth;
            yield return new WaitForSeconds(1.15f);
            thorns=FindObjectsOfType<AramaBossProjectile>().Where(t=>Mathf.Abs(t.Velocity.x)<.01f&&t.Velocity.y<0).ToArray();
            Check(thorns.Length>=3&&thorns.All(t=>t.Velocity.y<0&&markedLanes.Any(x=>Mathf.Abs(x-t.transform.position.x)<.05f)),
                "Falling projectiles follow marked lanes instead of chasing a dodge; count="+thorns.Length);
            ScreenCapture.CaptureScreenshot(Dir+"boss-rain.png");
            var frozen=thorns.Select(t=>t.transform.position).ToArray();Time.timeScale=0;
            yield return new WaitForSecondsRealtime(.2f);
            Check(thorns.Select((t,i)=>t&&t.transform.position==frozen[i]).All(v=>v),"Pause freezes every boss projectile");Time.timeScale=1;
            yield return new WaitForSeconds(1f);Check(hp.CurrentHealth==dodgeHP,"Leaving marked lanes avoids sky rain damage");hp.CanTakeDamage=false;
            timeout=Time.time+7f;while(boss.CurrentAttack!="Slam"&&Time.time<timeout)yield return null;
            Check(boss.CurrentAttack=="Slam","Fixed pattern reaches ground slam");
            // The boss now advances between attacks: jump over the marked slam,
            // not into its new torso position at the former fixed world X.
            Move(body,new Vector2(boss.transform.position.x-3.6f,-3.07f));
            yield return new WaitForSeconds(boss.CurrentWarningSeconds-.6f);
            hp.CanTakeDamage=true;float jumpHP=hp.CurrentHealth;body.velocity=Vector2.up*7f;
            yield return new WaitForSeconds(.65f);
            Check(hp.CurrentHealth==jumpHP && body.position.y > boss.floorY+3.4f,
                "A timed real jump clears the ground slam hitbox");
            ScreenCapture.CaptureScreenshot(Dir+"boss-slam-dodge.png");yield return new WaitForEndOfFrame();hp.CanTakeDamage=false;
            float normalTell=boss.CurrentWarningSeconds, normalRecovery=boss.CurrentRecoverySeconds;
            bossHP.TakeDamage(180);
            Check(boss.IsEnraged&&boss.CurrentWarningSeconds<normalTell&&boss.CurrentRecoverySeconds<normalRecovery,
                "Below half HP boss shortens readable tells and recovery");
            Move(body,new Vector2(191,-3.07f));
            timeout=Time.time+6f;while(boss.CurrentAttack!="Rage"&&Time.time<timeout)yield return null;
            Check(boss.CurrentAttack=="Rage"&&grabArt.roar&&grabArt.slam&&grabArt.cast&&grabArt.livingIdle,
                "Rage transition and all four new native animation clips are connected");
            yield return new WaitForSeconds(.7f);ScreenCapture.CaptureScreenshot(Dir+"boss-rage.png");
            bossHP.TakeDamage(70);Check(boss.IsDesperate&&boss.CurrentWarningSeconds>=.7f,"Last quarter HP remains above minimum fair warning time");
            timeout=Time.time+18f;while(boss.CurrentAttack!="Volley"&&Time.time<timeout)yield return null;
            Check(boss.CurrentAttack=="Volley","Desperate phase still follows the fixed pattern");
            yield return new WaitForSeconds(boss.CurrentWarningSeconds+.05f);
            thorns=FindObjectsOfType<AramaBossProjectile>();
            Check(thorns.Length>=5&&thorns.All(t=>t.Damage==3f&&t.Velocity.magnitude>8f),
                "Low HP phase fires a faster five-thorn fan for three damage");
            Move(body,new Vector2(178,-3.07f));yield return new WaitForSeconds(.2f);
            Check(!boss.IsEngaged&&!boss.IsEnraged&&FindObjectsOfType<AramaBossProjectile>().Length==0&&FindObjectsOfType<AramaBossTelegraph>().Length==0,
                "Retreat clears every projectile and warning and resets rage");
            Move(body,new Vector2(191,-3.07f));yield return new WaitForSeconds(.2f);
            bossHP.TakeDamage(1000);yield return new WaitForSecondsRealtime(.2f);
            Check(AramaProgress.BossDefeated&&!AramaProgress.Completed&&!end.IsOpen&&Time.timeScale==1,"Mini-boss defeat opens the route without ending or pausing the level");
            Check(Find<AramaBossGate>().GetComponentsInChildren<Collider2D>().All(c=>!c.enabled),"Boss defeat opens eastern seal");
            yield return new WaitForSeconds(boss.deathSeconds+.1f);
            Check(boss.DeathAnimationFinished && boss.GetComponentsInChildren<SpriteRenderer>(true).All(r=>!r.enabled),
                "Boss death finishes with no visible corpse silhouette in the level");
            GameSettings.PreviewLanguage(GameLanguage.English);yield return new WaitForSecondsRealtime(.2f);
            Move(body,new Vector2(219,-3.07f));yield return new WaitForSeconds(.5f);ScreenCapture.CaptureScreenshot(Dir+"aftermath-fork.png");yield return new WaitForEndOfFrame();
            Move(body,new Vector2(221.5f,-1.57f));body.velocity=new Vector2(5,7);yield return new WaitForSeconds(.8f);
            Check(body.position.x>224&&body.position.y>-1.5f,"Actual jump reaches new upper branch");
            var seal=FindObjectsOfType<AramaPersistentPickup>(true).Single(p=>p.itemId==AramaProgress.Seal);Move(body,seal.GetComponent<Collider2D>().bounds.center);yield return new WaitForSeconds(.2f);
            Check(AramaProgress.Has(AramaProgress.Seal)&&!seal.gameObject.activeSelf,"Upper optional cache saves immediately");
            var character=FindObjectsOfType<Transform>(true).Single(t=>t.name=="TabCanvasPlayer").Find("PlayerPanel").gameObject;
            character.SetActive(true);yield return null;Layout(character);Check(character.GetComponentsInChildren<TMP_Text>().Any(t=>t.text.Contains(AternaLocalization.Get("character.item.seal"))),"Character panel displays collected seal");ScreenCapture.CaptureScreenshot(Dir+"character-seal.png");yield return new WaitForEndOfFrame();
            foreach(var lang in new[]{GameLanguage.Russian,GameLanguage.English})
            {
                GameSettings.PreviewLanguage(lang);Size(1280,960);yield return new WaitForSecondsRealtime(.3f);Layout(character);
            }
            Size(1600,900);yield return new WaitForSecondsRealtime(.3f);character.SetActive(false);
            foreach(var id in new[]{"west","crown","heart"})AramaProgress.CleanseNode(id); Move(body,new Vector2(346,-3.07f));yield return new WaitForSeconds(.2f);Find<AramaFinalBoss>().GetComponent<Health>().TakeDamage(10000);yield return new WaitForSeconds(2.8f);Move(body,new Vector2(386,-3.07f));yield return new WaitForSeconds(.3f);
            Check(Find<AramaExit>().hint.activeSelf,"Exit displays localized E prompt when nearby");
            ScreenCapture.CaptureScreenshot(Dir+"forest-exit-en.png");yield return new WaitForEndOfFrame();Find<AramaExit>().Complete();yield return new WaitForSecondsRealtime(.2f);
            Check(AramaProgress.Completed&&end.IsOpen,"Forest exit records level completion");
            ScreenCapture.CaptureScreenshot(Dir+"level-complete-en.png");yield return new WaitForEndOfFrame();
            end.primaryLabel.GetComponentInParent<Button>().onClick.Invoke();yield return new WaitForSecondsRealtime(.7f);
            var map=Find<AramaMap>();Check(SceneManager.GetActiveScene().name=="Map"&&map.GetComponent<AramaMapStatus>().completedBadge.activeSelf,"World-map button displays persistent completed badge");
            ScreenCapture.CaptureScreenshot(Dir+"map-badge.png");yield return new WaitForEndOfFrame();
            map.GetComponent<Button>().onClick.Invoke();float reentryDeadline=Time.realtimeSinceStartup+8f;while(SceneManager.GetActiveScene().name!="Arama"&&Time.realtimeSinceStartup<reentryDeadline)yield return null;yield return new WaitForSecondsRealtime(.1f);
            Check(SceneManager.GetActiveScene().name=="Arama","Completed Arama remains accessible for exploration");
            Check(Find<AramaBoss>().IsDefeated&&!Find<AramaBoss>().IsEngaged,"Saved defeated boss does not restart after scene reload");
            Check(Find<AramaBoss>().GetComponentsInChildren<SpriteRenderer>(true).All(r=>!r.enabled),"Saved defeated boss has no ghost sprite after scene reload");
            Check(AramaProgress.Has(AramaProgress.Hook)&&AramaProgress.Has(AramaProgress.HunterCache)&&AramaProgress.Has(AramaProgress.Seal)&&AramaProgress.Completed,"Core items and completion survive cache and scene reload alongside optional discoveries");
            player=GameObject.FindGameObjectWithTag("Player");body=player.GetComponent<Rigidbody2D>();player.GetComponent<PlayerController>().enabled=false;player.GetComponent<Health>().CanTakeDamage=false;player.GetComponent<PlayerEquipment>().UnlockGun();shooting=player.GetComponent<PlayerShooting>();body.bodyType=RigidbodyType2D.Kinematic;
            // Exercise the existing legacy wall component with an isolated, temporary fixture.
            var wallObject=new GameObject("QA legacy wall");wallObject.transform.position=new Vector3(304,.15f);wallObject.AddComponent<BoxCollider2D>().size=new Vector2(1,4);var wall=wallObject.AddComponent<DestructibleWall>();
            Move(body,new Vector2(300,0));Check(shooting.TryFire(Vector2.right),"Thornshoot fires at legacy wall fixture");yield return new WaitForSeconds(.4f);Check(!wall,"Thorn seed preserves legacy DestructibleWall behavior");
            SceneManager.LoadScene("Traning");yield return new WaitForSecondsRealtime(.6f);Check(!Find<BriarHUD>(),"Training without a ranged weapon has no orphan charge HUD");
            player=GameObject.FindGameObjectWithTag("Player");body=player.GetComponent<Rigidbody2D>();body.bodyType=RigidbodyType2D.Kinematic;
            Move(body,new Vector2(0,100));player.GetComponent<Health>().TakeDamage(1000);yield return new WaitForSecondsRealtime(3.8f);
            gameOver=FindObjectsOfType<GameOverMenu>(true).Single(g=>g.name=="GameOverPanel");
            Check(gameOver.gameObject.activeSelf&&Time.timeScale==0,"Death without any ground contact still opens restart menu");
            gameOver.RestartGame();yield return new WaitForSecondsRealtime(.6f);
            player=GameObject.FindGameObjectWithTag("Player");player.GetComponent<Health>().CanTakeDamage=false;
            var training=Find<TrainingManager>();var trainees=FindObjectsOfType<EnemyAI>();
            Check(trainees.Length>=training.RequiredKills,"Training contains enough enemies to complete its objective");
            foreach(var trainee in trainees)trainee.GetComponent<Health>().TakeDamage(10000);
            Check(training.CurrentKills==training.RequiredKills,"Actual training deaths register exactly once");
            yield return new WaitForSeconds(3f);Check(SceneManager.GetActiveScene().name=="Traning","Training no longer forces an automatic map transition after combat");
            training.SkipTraining();yield return null;Check(SceneManager.GetActiveScene().name=="Map","Explicit training skip returns to the world map");
        }
        void Restore()
        {
            if(restored)return;restored=true;
            if(existed)PlayerPrefs.SetString(AramaProgress.SaveKey,original);else PlayerPrefs.DeleteKey(AramaProgress.SaveKey);
            PlayerPrefs.Save();AramaProgress.Reload();GameSettings.PreviewLanguage(language);Time.timeScale=1;
        }
        void Finish()
        {
            Restore();File.WriteAllLines(Dir+"results.txt",results);
            int code=results.Any(s=>s.StartsWith("FAIL"))?1:0;
#if UNITY_EDITOR
            if(Application.isBatchMode) UnityEditor.EditorApplication.Exit(code);
            else UnityEditor.EditorApplication.isPlaying=false;
#else
            Application.Quit(code);
#endif
        }
        void OnDestroy() { Restore(); }
        void OnApplicationQuit() { Restore(); }
    }
}
#endif
