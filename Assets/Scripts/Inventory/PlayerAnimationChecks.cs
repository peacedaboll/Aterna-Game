#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using Aterna.Arama;
#if UNITY_EDITOR
using UnityEditor;
#endif

public sealed class PlayerAnimationChecks:MonoBehaviour
{
    readonly List<string> results=new List<string>();
    string Dir=>Path.GetFullPath("docs/player-animation-2026-11-24/"+(Application.isEditor?"editor":"windows"))+Path.DirectorySeparatorChar;
    bool existed,restored;string original;GameLanguage language;
    GameObject player;PlayerController control;PlayerTechniqueVisual view;PlayerAnimationSet library;PlayerEquipment equipment;PlayerCombat combat;PlayerAbilities abilities;PlayerGrapple grapple;PlayerShooting shooting;Health hp;Rigidbody2D body;Animator animator;Collider2D shape;Vector2 originalSize;Vector3 originalScale;Material galleryMaterial;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Bootstrap(){if(Environment.GetCommandLineArgs().Contains("-playerAnimationQA"))new GameObject("Player animation verification").AddComponent<PlayerAnimationChecks>();}
    void Check(bool ok,string label){results.Add((ok?"PASS ":"FAIL ")+label);File.WriteAllLines(Dir+"progress.txt",results);if(!ok)throw new Exception(label+"; state="+(view?view.CurrentState:"none")+"; grounded="+(control&&control.IsGrounded)+"; velocity="+(body?body.velocity.ToString():"none")+"; position="+(body?body.position.ToString():"none")+"; dt="+Time.deltaTime);}
    void State(string name,string description){Check(view.CurrentState==name,description);Check(animator.GetCurrentAnimatorStateInfo(0).shortNameHash==Animator.StringToHash(name),"Native Animator agrees with "+name);}
    void Move(float x=-100,float y=20.295f){if(grapple&&grapple.IsGrappling)grapple.StopGrapple();body.velocity=Vector2.zero;body.position=new Vector2(x,y);player.transform.position=body.position;Physics2D.SyncTransforms();}
    IEnumerator Shot(string name){ScreenCapture.CaptureScreenshot(Dir+name+".png");yield return new WaitForEndOfFrame();}
    void Attack(){combat.RequestAttack();}
    void Restore(){if(restored)return;restored=true;if(existed)PlayerPrefs.SetString(AramaProgress.SaveKey,original);else PlayerPrefs.DeleteKey(AramaProgress.SaveKey);PlayerPrefs.Save();AramaProgress.Reload();GameSettings.PreviewLanguage(language);Time.timeScale=1;Time.captureDeltaTime=0;}
    void OnDestroy(){Restore();if(galleryMaterial)Destroy(galleryMaterial);}
    IEnumerator Start(){DontDestroyOnLoad(gameObject);Application.runInBackground=true;Time.captureDeltaTime=1f/60f;Directory.CreateDirectory(Dir);existed=PlayerPrefs.HasKey(AramaProgress.SaveKey);original=PlayerPrefs.GetString(AramaProgress.SaveKey);language=GameSettings.RuntimeLanguage;PlayerPrefs.DeleteKey(AramaProgress.SaveKey);AramaProgress.Reload();var run=Run();while(true){object value;try{if(!run.MoveNext())break;value=run.Current;}catch(Exception e){results.Add("FAIL "+e);break;}yield return value;}Restore();File.WriteAllLines(Dir+"results.txt",results);
#if UNITY_EDITOR
        EditorApplication.isPlaying=false;
#else
        Application.Quit(results.Any(r=>r.StartsWith("FAIL"))?1:0);
#endif
    }
    IEnumerator Run()
    {
        SceneManager.LoadScene("Arama");yield return new WaitForSeconds(.7f);player=GameObject.FindGameObjectWithTag("Player");control=player.GetComponent<PlayerController>();control.enabled=false;view=player.GetComponent<PlayerTechniqueVisual>();library=view.animationSet;equipment=player.GetComponent<PlayerEquipment>();combat=player.GetComponent<PlayerCombat>();abilities=player.GetComponent<PlayerAbilities>();grapple=player.GetComponent<PlayerGrapple>();shooting=player.GetComponent<PlayerShooting>();hp=player.GetComponent<Health>();hp.CanTakeDamage=false;body=player.GetComponent<Rigidbody2D>();animator=player.GetComponent<Animator>();shape=player.GetComponent<Collider2D>();originalSize=shape.bounds.size;originalScale=player.transform.localScale;
        Check(library.actions.Length==34&&library.actions.SelectMany(a=>a.sprites).Distinct().Count()==64,"Unified set covers 34 native actions and all 64 active sprite frames");
        Check(library.actions.All(a=>a.clip&&a.sprites.Length>0&&a.sprites.All(s=>s)),"Every action has valid clips and sprite references");
        Check(player.GetComponent<SpriteRenderer>().sharedMaterial.shader.name=="Aterna/Player Sprite","Player uses the alpha-cleanup material");
#if UNITY_EDITOR
        Check(library.actions.All(a=>AnimationUtility.GetCurveBindings(a.clip).Length==0&&AnimationUtility.GetObjectReferenceCurveBindings(a.clip).All(b=>b.type==typeof(SpriteRenderer)&&b.propertyName=="m_Sprite")),"Animation clips contain no collider, scale, transform or root-motion curves");
#endif
        float savedGravity=body.gravityScale;var floor=new GameObject("Animation QA floor");floor.layer=3;floor.tag="Ground";floor.transform.position=new Vector3(-100,18.75f);floor.AddComponent<BoxCollider2D>().size=new Vector2(40,.5f);
        Camera.main.GetComponent<CameraFollow2D>().enabled=false;Camera.main.transform.position=new Vector3(-100,22.5f,-10);Camera.main.orthographicSize=5.5f;
        Move();yield return new WaitForSeconds(.4f);yield return new WaitForEndOfFrame();State("SwordIdle","Grounded sword idle is stable");yield return Shot("01-sword-idle");var spriteBefore=player.GetComponent<SpriteRenderer>().sprite;yield return new WaitForSeconds(.4f);Check(spriteBefore!=player.GetComponent<SpriteRenderer>().sprite,"Idle advances breathing frames");
        body.velocity=new Vector2(5,0);yield return new WaitForSeconds(.15f);yield return new WaitForEndOfFrame();State("SwordRun","Movement starts a real sword run cycle");yield return Shot("02-sword-run");body.velocity=Vector2.zero;
        Check(control.TryJump(),"Actual controller jump starts");yield return new WaitForSeconds(.1f);yield return new WaitForEndOfFrame();State("SwordRise","Rising sprite follows positive vertical velocity");yield return Shot("03-sword-rise");body.velocity=Vector2.zero;savedGravity=body.gravityScale;body.gravityScale=0;yield return new WaitForEndOfFrame();yield return new WaitForEndOfFrame();State("SwordApex","Apex selects a distinct held air pose");body.gravityScale=savedGravity;yield return new WaitForSeconds(.16f);yield return new WaitForEndOfFrame();State("SwordFall","Falling sprite follows negative vertical velocity rather than replaying a jump arc");yield return Shot("04-sword-fall");
        float deadline=Time.time+3;while(!control.IsGrounded&&Time.time<deadline)yield return new WaitForFixedUpdate();yield return new WaitForEndOfFrame();yield return new WaitForEndOfFrame();State("SwordLand","Landing is a brief dedicated recovery pose");yield return new WaitForSeconds(.15f);yield return new WaitForEndOfFrame();State("SwordIdle","Landing returns to idle without getting stuck in Jump");
        var point=(Transform)typeof(PlayerCombat).GetField("attackPoint",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(combat);var target=new GameObject("Animation QA damage target");target.transform.position=point.position;var targetCollider=target.AddComponent<CircleCollider2D>();targetCollider.radius=.45f;targetCollider.isTrigger=true;var targetHP=target.AddComponent<Health>();float before=targetHP.CurrentHealth;Physics2D.SyncTransforms();
        Attack();yield return new WaitForEndOfFrame();yield return new WaitForEndOfFrame();State("SwordAttack","A normal attack starts its own full animation");yield return new WaitForSeconds(.1f);Check(targetHP.CurrentHealth==before,"Sword anticipation does not hit early");yield return new WaitForSeconds(.08f);Check(targetHP.CurrentHealth==before-combat.Damage,"Sword contact matches its authored 0.15-second hit frame");Check(!combat.IsAttacking&&view.CurrentState=="SwordAttack","Follow-through remains visible after damage has been applied");yield return Shot("05-sword-follow-through");yield return new WaitForSeconds(.5f);
        before=targetHP.CurrentHealth;Attack();yield return new WaitForSeconds(.05f);hp.CanTakeDamage=true;hp.TakeDamage(1);yield return new WaitForSeconds(.07f);yield return new WaitForEndOfFrame();State("Hurt","Incoming damage has priority over sword follow-through");yield return Shot("06-hurt");yield return new WaitForSeconds(.15f);Check(targetHP.CurrentHealth==before&&!combat.IsAttacking,"Interrupted anticipation cannot deliver an invisible delayed sword hit");hp.CanTakeDamage=false;yield return new WaitForSeconds(.3f);
        AramaProgress.Collect(AramaProgress.Hook);AramaProgress.Collect(AramaProgress.CleaveRune);AramaProgress.Collect(LanternKeeper.Helped);equipment.UnlockGrappleHook();equipment.TryEquip(PlayerEquipment.EquippedItem.Sword);
        Check(abilities.TryHeavy(),"Learned heavy strike starts");yield return new WaitForSeconds(.12f);yield return new WaitForEndOfFrame();State("Heavy","Heavy stroke uses the dedicated clip");yield return Shot("07-heavy");yield return new WaitForSeconds(.4f);
        hp.ResetToFull();hp.CanTakeDamage=true;hp.TakeDamage(3);Check(abilities.TryHeal(),"Healing cast starts with enough focus");yield return new WaitForSeconds(.15f);yield return new WaitForEndOfFrame();State("Heal","Healing overrides locomotion with a kneeling body pose");yield return Shot("08-heal");yield return new WaitForSeconds(.8f);Check(hp.CurrentHealth==hp.MaxHealth-1,"Healing animation retains real two-health healing");hp.CanTakeDamage=false;
        equipment.TryEquip(PlayerEquipment.EquippedItem.GrappleHook);yield return new WaitForEndOfFrame();yield return new WaitForEndOfFrame();State("HookIdle","Equipped hook has no sword idle pose");body.velocity=new Vector2(5,0);yield return new WaitForSeconds(.15f);yield return new WaitForEndOfFrame();State("HookRun","Hook running advances dedicated leg frames");Check(view.IsUsingArmedRun,"Armed-run state is reported to existing gameplay tools");body.velocity=Vector2.zero;
        Check(control.TryJump(),"Hook-equipped jump uses the existing controller");yield return new WaitForSeconds(.1f);yield return new WaitForEndOfFrame();State("HookRise","Hook stays in hand while rising");float pausedTime=animator.GetCurrentAnimatorStateInfo(0).normalizedTime;Time.timeScale=0;yield return new WaitForSecondsRealtime(.25f);Check(Mathf.Abs(animator.GetCurrentAnimatorStateInfo(0).normalizedTime-pausedTime)<.02f,"Pausing freezes native sprite animation");Time.timeScale=1;body.velocity=Vector2.zero;savedGravity=body.gravityScale;body.gravityScale=0;yield return new WaitForEndOfFrame();yield return new WaitForEndOfFrame();State("HookApex","Hook apex does not flash a sword or grounded stance");body.gravityScale=savedGravity;yield return new WaitForSeconds(.16f);yield return new WaitForEndOfFrame();State("HookFall","Hook falling uses its own frame");yield return Shot("09-hook-air");
        var anchor=new GameObject("Animation QA grapple ring");anchor.layer=7;anchor.transform.position=body.position+new Vector2(9,3);anchor.AddComponent<CircleCollider2D>().isTrigger=true;Physics2D.SyncTransforms();Check(grapple.TryStartGrapple(anchor.transform.position),"Actual grapple starts during the airborne animation");yield return new WaitForSeconds(.05f);yield return new WaitForEndOfFrame();State("HookCast","Grapple throw plays its first anticipation frames");yield return new WaitForSeconds(.24f);yield return new WaitForEndOfFrame();State("HookPull","Grapple transitions to a held pulling pose");yield return Shot("10-grapple-pull");grapple.StopGrapple();Destroy(anchor);Move();yield return new WaitForSeconds(.35f);
        equipment.UnlockGun();shooting.enabled=false;yield return new WaitForEndOfFrame();yield return new WaitForEndOfFrame();State("GunIdle","Launcher replaces the held sword");Check(shooting.TryFire(Vector2.right),"Actual projectile fires with the new pose system");yield return new WaitForEndOfFrame();yield return new WaitForEndOfFrame();State("GunFire","Shot displays recoil immediately");yield return Shot("11-gun-fire");yield return new WaitForSeconds(.25f);body.velocity=new Vector2(5,0);yield return new WaitForSeconds(.12f);yield return new WaitForEndOfFrame();State("GunRun","Launcher running uses its own cycle");body.velocity=Vector2.zero;
        Check(control.TryJump(),"Launcher-equipped jump starts");yield return new WaitForSeconds(.1f);yield return new WaitForEndOfFrame();State("GunRise","Launcher has a dedicated rising pose");body.velocity=Vector2.zero;savedGravity=body.gravityScale;body.gravityScale=0;yield return new WaitForEndOfFrame();yield return new WaitForEndOfFrame();State("GunApex","Launcher has a dedicated apex pose");body.gravityScale=savedGravity;yield return new WaitForSeconds(.16f);yield return new WaitForEndOfFrame();State("GunFall","Launcher falling does not return to idle in the air");yield return Shot("12-gun-air");Move();yield return new WaitForSeconds(.35f);
        player.transform.localScale=new Vector3(-1,1,1);yield return new WaitForEndOfFrame();Check(((player.transform.localScale.x<0)^player.GetComponent<SpriteRenderer>().flipX)==(shooting.AimDirection.x<0),"Aiming and movement facing remain independent");player.transform.localScale=Vector3.one;
        Check(control.BeginBossGrab(new Vector2(-100,22)),"Actual boss-grab ownership starts");yield return new WaitForSeconds(.1f);yield return new WaitForEndOfFrame();State("Captured","Boss capture has priority over gun and air poses");yield return Shot("13-captured");hp.CanTakeDamage=true;control.ReleaseFromBoss(new Vector2(6,4),1,.3f);yield return new WaitForSeconds(.1f);yield return new WaitForEndOfFrame();State("Hurt","Boss release transitions through damage reaction");yield return new WaitForSeconds(.25f);Check(view.CurrentState!="Captured","Released player never remains stuck in a held animation");
        Move();yield return new WaitForSeconds(.4f);Check(Vector2.Distance(shape.bounds.size,originalSize)<.001f&&player.transform.localScale==originalScale,"All attacks, air states, casts and grab poses preserve collider size and root scale");
        control.enabled=true;hp.ResetToFull();hp.TakeDamage(1000);yield return new WaitForSeconds(.2f);yield return new WaitForEndOfFrame();State("Death","Death takes priority over every equipped weapon");yield return new WaitForSeconds(.24f);Check(player.GetComponent<SpriteRenderer>().sprite==library.Get("Death").sprites.Last(),"Death reaches and holds its final collapsed frame");yield return Shot("14-death-final");yield return new WaitForSecondsRealtime(.6f);Check(Time.timeScale==0&&FindObjectOfType<GameOverMenu>(),"Finished death still opens the real game-over screen");
        Time.timeScale=1;yield return Gallery();
    }
    IEnumerator Gallery()
    {
        foreach(var canvas in FindObjectsOfType<Canvas>())canvas.gameObject.SetActive(false);player.GetComponent<SpriteRenderer>().forceRenderingOff=true;
        Camera.main.transform.position=new Vector3(-202.5f,42.5f,-10);Camera.main.orthographicSize=17.5f;galleryMaterial=new Material(Shader.Find("Sprites/Default"));var font=player.GetComponent<InventoryUI>().font;
        for(int i=0;i<library.actions.Length;i++){
            var action=library.actions[i];float x=-220+(i%6)*7,y=55-(i/6)*5;var go=new GameObject("Pose gallery "+action.name);go.transform.position=new Vector3(x,y+1.295f);var sr=go.AddComponent<SpriteRenderer>();sr.sharedMaterial=library.material;sr.sortingOrder=5;var a=go.AddComponent<Animator>();a.runtimeAnimatorController=library.controller;a.SetInteger("VisualState",i);a.Play(action.name,0,action.name=="Death"?1:.55f);a.Update(0);a.speed=0;
            var floor=new GameObject("Foot baseline");floor.transform.position=new Vector3(x,y);var line=floor.AddComponent<LineRenderer>();line.sharedMaterial=galleryMaterial;line.startWidth=line.endWidth=.025f;line.startColor=line.endColor=new Color(.3f,.8f,.7f,.6f);line.positionCount=2;line.SetPosition(0,new Vector3(x-2.7f,y));line.SetPosition(1,new Vector3(x+2.7f,y));
            var title=new GameObject("State label");title.transform.position=new Vector3(x,y-.7f);var text=title.AddComponent<TextMeshPro>();text.font=font;text.text=action.name;text.fontSize=2.6f;text.alignment=TextAlignmentOptions.Center;text.rectTransform.sizeDelta=new Vector2(6,1);text.color=new Color(.95f,.9f,.7f);
        }
        yield return null;yield return new WaitForEndOfFrame();yield return Shot("all-native-states");Check(true,"All 34 native states rendered in a common-baseline review gallery");
    }
}
#endif





