#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using Aterna.Arama;
#if UNITY_EDITOR
using UnityEditor;
#endif
public sealed class InventoryAbilityChecks : MonoBehaviour
{
    public bool Manual;
    string batavaOriginal;bool hadBatava;
    readonly List<string> results=new List<string>();
    string original;bool existed,restored;GameLanguage language;
    GameObject player;Health hp;Rigidbody2D body;PlayerController controller;PlayerEquipment equipment;PlayerAbilities abilities;InventoryUI inventory;
    string Dir=>Path.GetFullPath("docs/inventory-abilities-2026-11-23/"+(Application.isEditor?"editor":"windows"))+Path.DirectorySeparatorChar;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap(){if(Environment.GetCommandLineArgs().Contains("-inventoryQA"))new GameObject("Inventory and abilities verification").AddComponent<InventoryAbilityChecks>();}
    void Check(bool ok,string text){results.Add((ok?"PASS ":"FAIL ")+text);File.WriteAllLines(Dir+"progress.txt",results);if(!ok)throw new Exception(text);}
    void Bind(){player=GameObject.FindGameObjectWithTag("Player");hp=player.GetComponent<Health>();body=player.GetComponent<Rigidbody2D>();controller=player.GetComponent<PlayerController>();equipment=player.GetComponent<PlayerEquipment>();abilities=player.GetComponent<PlayerAbilities>();inventory=player.GetComponent<InventoryUI>();controller.enabled=false;}
    void Move(Vector2 point){body.velocity=Vector2.zero;body.position=point;player.transform.position=point;Physics2D.SyncTransforms();}
    void FlatFloor(){var floor=new GameObject("QA ability floor");floor.layer=3;floor.tag="Ground";floor.transform.position=new Vector3(-100,19);floor.AddComponent<BoxCollider2D>().size=new Vector2(30,1);Move(new Vector2(-100,20.83f));}
    void Restore(){if(restored)return;restored=true;if(hadBatava)PlayerPrefs.SetString(Aterna.Batava.BatavaProgress.Key,batavaOriginal);else PlayerPrefs.DeleteKey(Aterna.Batava.BatavaProgress.Key);Aterna.Batava.BatavaProgress.Reload();if(inventory)inventory.Close();if(existed)PlayerPrefs.SetString(AramaProgress.SaveKey,original);else PlayerPrefs.DeleteKey(AramaProgress.SaveKey);PlayerPrefs.Save();AramaProgress.Reload();GameSettings.PreviewLanguage(language);Time.timeScale=1;}
    void OnDestroy(){Restore();}
    IEnumerator Start(){DontDestroyOnLoad(gameObject);hadBatava=PlayerPrefs.HasKey(Aterna.Batava.BatavaProgress.Key);batavaOriginal=PlayerPrefs.GetString(Aterna.Batava.BatavaProgress.Key);PlayerPrefs.DeleteKey(Aterna.Batava.BatavaProgress.Key);Aterna.Batava.BatavaProgress.Reload();Application.runInBackground=true;Directory.CreateDirectory(Dir);existed=PlayerPrefs.HasKey(AramaProgress.SaveKey);original=PlayerPrefs.GetString(AramaProgress.SaveKey);language=GameSettings.RuntimeLanguage;PlayerPrefs.DeleteKey(AramaProgress.SaveKey);AramaProgress.Reload();var run=Checks();while(true){object value;try{if(!run.MoveNext())break;value=run.Current;}catch(Exception e){results.Add("FAIL "+e);break;}yield return value;}Restore();File.WriteAllLines(Dir+"results.txt",results);
#if UNITY_EDITOR
        EditorApplication.isPlaying=false;
#else
        Application.Quit(results.Any(r=>r.StartsWith("FAIL"))?1:0);
#endif
    }
    void Size(int w,int h){
#if UNITY_EDITOR
        var type=Type.GetType("AternaUIReview, Assembly-CSharp-Editor");type.GetMethod("SetSize",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{w,h});
#else
        Screen.SetResolution(w,h,false);
#endif
    }
    IEnumerator Checks(){
        SceneManager.LoadScene("Arama");yield return new WaitForSeconds(.6f);Bind();
        Check(inventory&&abilities&&new[]{"sword","hook","thornshoot","cleave","restore","rootstep"}.All(id=>inventory.catalog.entries.Any(e=>e.id==id))&&inventory.catalog.entries.Select(e=>e.id).Distinct().Count()==inventory.catalog.entries.Length,"Arama has a complete shared inventory without duplicate identities");
        Check(inventory.Open()&&Time.timeScale==0,"Opening inventory pauses the world");
        Check(inventory.Open()&&Time.timeScale==0,"Repeated open requests preserve inventory pause ownership");
        inventory.SelectEntry("hook");Check(!inventory.EquipSelected()&&!equipment.hasGrappleHook,"Locked hook cannot be equipped from its card");
        Check(!abilities.TryHeavy()&&!abilities.TryHeal(),"Locked abilities cannot activate through the menu");
        Check(!player.GetComponent<RootwaysMap>().Open(),"Area map cannot open on top of inventory");
        foreach(var lang in new[]{GameLanguage.Russian,GameLanguage.English}){
            GameSettings.PreviewLanguage(lang);
            foreach(var size in new[]{new Vector2Int(1920,1080),new Vector2Int(1280,960)}){
                Size(size.x,size.y);yield return new WaitForSecondsRealtime(.25f);
                foreach(var entry in inventory.catalog.entries){inventory.SelectEntry(entry.id);yield return null;Canvas.ForceUpdateCanvases();var text=inventory.Panel.GetComponentsInChildren<TMP_Text>();foreach(var t in text)t.ForceMeshUpdate();Check(text.All(t=>!t.isTextOverflowing),"Inventory text fits "+entry.id+" / "+lang+" / "+size+" "+string.Join("; ",text.Where(t=>t.isTextOverflowing).Select(t=>t.transform.parent.name+":"+t.text)));}
                ScreenCapture.CaptureScreenshot(Dir+"inventory-locked-"+lang+"-"+size.x+".png");yield return new WaitForEndOfFrame();
            }
        }
        Size(1600,900);GameSettings.PreviewLanguage(GameLanguage.Russian);inventory.Close();
        Check(Time.timeScale==1&&!InventoryUI.IsOpen,"Closing inventory restores gameplay time");
        equipment.UnlockGrappleHook();Check(!abilities.HeavyUnlocked,"A fresh hook no longer grants a technique without exploration");AramaProgress.Collect(AramaProgress.CleaveRune);Check(abilities.HeavyUnlocked,"Finding the cleave rune permanently unlocks its technique");
        inventory.Open();inventory.SelectEntry("hook");Check(inventory.EquipSelected()&&equipment.currentItem==PlayerEquipment.EquippedItem.GrappleHook,"Owned equipment can be selected while the inventory itself is paused");
        Check(!equipment.TryEquip(PlayerEquipment.EquippedItem.Sword),"Ordinary gameplay hotkeys cannot bypass pause");inventory.Close();
        SceneManager.LoadScene("Arama");yield return new WaitForSeconds(.6f);Bind();
        // UnlockGrappleHook alone is a runtime pickup helper; persistent pickup also records the item ID.
        AramaProgress.Collect(AramaProgress.Hook);equipment.UnlockGrappleHook();inventory.Open();inventory.SelectEntry("hook");inventory.EquipSelected();inventory.Close();
        SceneManager.LoadScene("Arama");yield return new WaitForSeconds(.6f);Bind();Check(equipment.hasGrappleHook&&equipment.currentItem==PlayerEquipment.EquippedItem.GrappleHook,"Saved equipment selection and ownership survive scene reload");
        FlatFloor();yield return new WaitForSeconds(.4f);
        var anchor=new GameObject("QA inventory anchor");anchor.layer=7;anchor.transform.position=new Vector3(-95,24);anchor.AddComponent<CircleCollider2D>().isTrigger=true;Physics2D.SyncTransforms();
        Check(player.GetComponent<PlayerGrapple>().TryStartGrapple(anchor.transform.position),"Grapple starts before inventory equipment test");inventory.Open();inventory.SelectEntry("sword");Check(inventory.EquipSelected()&&!player.GetComponent<PlayerGrapple>().IsGrappling,"Equipping sword from paused inventory immediately releases the hook");inventory.Close();Destroy(anchor);Move(new Vector2(-100,20.83f));yield return new WaitForSeconds(.4f);
        var template=FindObjectsOfType<AramaEnemy>().First(e=>e.kind==AramaEnemy.Kind.ThornCrawler);var enemy=Instantiate(template.gameObject,new Vector3(-97.8f,19.5f),Quaternion.identity);enemy.GetComponent<AramaEnemy>().enabled=false;enemy.GetComponent<Rigidbody2D>().bodyType=RigidbodyType2D.Kinematic;var enemyHP=enemy.GetComponent<Health>();float enemyBefore=enemyHP.CurrentHealth;
        Check(controller.IsGrounded&&abilities.TryHeavy()&&abilities.Focus==2&&abilities.IsBusy,"Grounded cleave spends one focus and starts a committed windup");
        Check(!inventory.Open()&&!equipment.TryEquip(PlayerEquipment.EquippedItem.GrappleHook),"Inventory and equipment changes cannot interrupt a committed ability");
        yield return new WaitForSeconds(.55f);Check(enemyHP.CurrentHealth==enemyBefore-player.GetComponent<PlayerCombat>().Damage*1.5f,"Cleave damages a real crawler once for 150 percent sword damage");
        Check(!abilities.TryHeavy()&&abilities.Focus==2,"Cleave cooldown rejects repeat use without spending focus");
        var combat=player.GetComponent<PlayerCombat>();var point=(Transform)typeof(PlayerCombat).GetField("attackPoint",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(combat);enemy.GetComponent<Rigidbody2D>().position=(Vector2)point.position-Vector2.up*.4f;Physics2D.SyncTransforms();typeof(PlayerCombat).GetMethod("TryAttack",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(combat,null);yield return new WaitForSeconds(.25f);
        Check(abilities.Focus==3,"A real basic sword hit restores one focus, including a lethal hit");
        Check(!abilities.TryHeal(),"Healing remains locked before the Keeper meeting");AramaProgress.Collect(LanternKeeper.Helped);hp.ResetToFull();hp.TakeDamage(4);
        Check(abilities.TryHeal()&&abilities.Focus==1,"Keeper unlocks healing that spends two focus");yield return new WaitForSeconds(.2f);
        var pause=FindObjectOfType<PauseMenuController>();pause.PauseGame();yield return new WaitForSecondsRealtime(.2f);Check(hp.CurrentHealth==6&&abilities.IsBusy,"Pause freezes healing before its completion");pause.ResumeGame();yield return new WaitForSeconds(.65f);Check(hp.CurrentHealth==8&&!abilities.IsBusy,"Resumed healing restores exactly two health");
        Check(!abilities.TryHeal()&&abilities.Focus==1,"Healing cannot bypass its cooldown or focus cost");
        SceneManager.LoadScene("Arama");yield return new WaitForSeconds(.6f);Bind();FlatFloor();yield return new WaitForSeconds(.4f);hp.TakeDamage(2);yield return new WaitForSeconds(.7f);Check(abilities.TryHeal(),"Learned healing remains available after reload");yield return new WaitForSeconds(.2f);hp.TakeDamage(1);yield return new WaitForSeconds(.65f);Check(hp.CurrentHealth==7&&!abilities.IsBusy&&abilities.Focus==1,"Incoming damage interrupts healing without refund or delayed healing");
        Move(new Vector2(185,-3.07f));yield return new WaitForSeconds(.4f);Check(abilities.TryHeavy(),"Cleave can start inside the actual boss arena");var boss=FindObjectOfType<AramaBoss>();Check(boss.TryDamagePlayer(1,Vector2.zero)&&!abilities.IsBusy,"Ability windup does not grant invulnerability to boss damage");
        yield return new WaitForSeconds(.7f);hp.ResetToFull();Check(inventory.Open(),"Inventory can reopen after interruption");pause.PauseGame();Check(!InventoryUI.IsOpen&&pause.IsPaused&&Time.timeScale==0,"Opening pause menu closes inventory without accidentally resuming the world");pause.ResumeGame();
        inventory.Open();hp.ResetToFull();hp.TakeDamage(1000);yield return new WaitForSecondsRealtime(1f);Check(!InventoryUI.IsOpen&&!inventory.Open()&&hp.IsDead,"Death closes inventory and prevents reopening it");Check(!abilities.TryHeavy()&&!abilities.TryHeal(),"Dead players cannot use active abilities");
        Time.timeScale=1;PlayerPrefs.SetString(AramaProgress.SaveKey,"{\"version\":1,\"bossDefeated\":true,\"checkpoint\":1,\"items\":[\"arama.grapple\",\"arama.hunter-cache\",\"arama.keeper-helped\",\"arama.moss-heart\",\"arama.seed-core\",\"arama.regent-seal\"]}");AramaProgress.Reload();SceneManager.LoadScene("Arama");yield return new WaitForSeconds(.6f);Bind();
        var legacyIds=new[]{"sword","hook","thornshoot","cleave","restore","rootstep","rootdash",RootReward.MossHeart,RootReward.SeedCore,AramaProgress.Seal};
        Check(abilities.HeavyUnlocked&&abilities.HealUnlocked&&legacyIds.All(id=>inventory.catalog.entries.Any(e=>e.id==id&&InventoryCatalog.Unlocked(e,player))),"Old saves derive all owned equipment, abilities and relics without deleting progress");
        Check(inventory.catalog.entries.Where(e=>new[]{"vesper.execution-relic","batava.wall-cache","arama.wall-cache"}.Contains(e.id)).All(e=>!InventoryCatalog.Unlocked(e,player)),"Legacy saves do not receive undiscovered new secret relics");
        if(Manual){Move(new Vector2(50,-3.07f));controller.enabled=true;hp.TakeDamage(4);inventory.Open();inventory.SelectCategory(InventoryCatalog.Category.Abilities);File.WriteAllText("Temp/inventory-manual.ready","Use TAB, R, Q, arrows and Enter in Game View");float until=Time.realtimeSinceStartup+300;int previousFocus=abilities.Focus;float previousHealth=hp.CurrentHealth;while(File.Exists("Temp/inventory-manual.ready")&&Time.realtimeSinceStartup<until){if(previousFocus!=abilities.Focus||previousHealth!=hp.CurrentHealth){File.AppendAllText(Dir+"manual-input.txt","Focus="+abilities.Focus+" HP="+hp.CurrentHealth+" Busy="+abilities.IsBusy+"\n");previousFocus=abilities.Focus;previousHealth=hp.CurrentHealth;ScreenCapture.CaptureScreenshot(Dir+"manual-focus-"+abilities.Focus+"-hp-"+hp.CurrentHealth+".png");}yield return null;}inventory.Close();controller.enabled=false;hp.ResetToFull();}
        inventory.Open();foreach(var lang in new[]{GameLanguage.Russian,GameLanguage.English}){GameSettings.PreviewLanguage(lang);foreach(var entry in inventory.catalog.entries){inventory.SelectEntry(entry.id);yield return null;Canvas.ForceUpdateCanvases();var texts=inventory.Panel.GetComponentsInChildren<TMP_Text>();foreach(var t in texts)t.ForceMeshUpdate();Check(texts.All(t=>!t.isTextOverflowing),"Unlocked descriptions fit "+entry.id+" / "+lang);}}
        inventory.SelectEntry("restore");yield return null;ScreenCapture.CaptureScreenshot(Dir+"abilities-unlocked.png");yield return new WaitForEndOfFrame();inventory.SelectCategory(InventoryCatalog.Category.Relics);yield return null;ScreenCapture.CaptureScreenshot(Dir+"relics-unlocked.png");yield return new WaitForEndOfFrame();inventory.Close();
        SceneManager.LoadScene("Traning");yield return new WaitForSeconds(.6f);Bind();float baseDamage=(float)typeof(PlayerCombat).GetField("damage",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(player.GetComponent<PlayerCombat>());Check(abilities.HealUnlocked&&InventoryCatalog.Unlocked(inventory.catalog.entries.Single(e=>e.id=="rootstep"),player)&&player.GetComponent<PlayerCombat>().Damage==baseDamage+10,"Training revisits retain earned relics and learned powers");Check(inventory.Open(),"The unified inventory also opens in Training");yield return null;ScreenCapture.CaptureScreenshot(Dir+"training-inventory.png");yield return new WaitForEndOfFrame();inventory.Close();
    }
}
#endif



