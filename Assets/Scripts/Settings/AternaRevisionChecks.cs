#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Aterna.Arama;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class AternaRevisionChecks : MonoBehaviour
{
    readonly List<string> results=new List<string>();
    readonly string[] keys={"Settings.Resolution","Settings.ResolutionWidth","Settings.ResolutionHeight","Settings.Windowed","Settings.Language","Settings.Volume",AramaProgress.SaveKey};
    bool[] existed; int[] ints; float volume; string progress; bool restored;
    string Dir=>Path.GetFullPath("docs/art/arama-review/"+(Application.isEditor?"editor":"windows")+"/");
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Launch()
    {
        bool run=Environment.GetCommandLineArgs().Contains("-aternaRevisionQA");
#if UNITY_EDITOR
        if(File.Exists("Temp/AramaReview/check.request")){File.Delete("Temp/AramaReview/check.request");run=true;}
#endif
        if(run)new GameObject("Arama revision checks").AddComponent<AternaRevisionChecks>();
    }
    IEnumerator Start()
    {
        DontDestroyOnLoad(gameObject);Application.runInBackground=true;Directory.CreateDirectory(Dir);
#if UNITY_EDITOR
        var view=UnityEditor.EditorWindow.GetWindow(typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView"));view.Show();view.Focus();
#endif
        existed=keys.Select(PlayerPrefs.HasKey).ToArray();ints=keys.Select(k=>PlayerPrefs.GetInt(k)).ToArray();volume=PlayerPrefs.GetFloat(keys[5],1);progress=PlayerPrefs.GetString(AramaProgress.SaveKey);
        var stack=new Stack<IEnumerator>();stack.Push(Run());
        while(stack.Count>0)
        {
            object value;
            try{if(!stack.Peek().MoveNext()){stack.Pop();continue;}value=stack.Peek().Current;}
            catch(Exception e){results.Add("FAIL "+e);break;}
            if(value is IEnumerator nested && !(value is CustomYieldInstruction)){stack.Push(nested);continue;}
            yield return value;
        }
        Restore();File.WriteAllLines(Dir+"results.txt",results);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying=false;
#else
        Application.Quit(results.Any(r=>r.StartsWith("FAIL"))?1:0);
#endif
    }
    void Check(bool ok,string label){if(!ok)throw new Exception(label);results.Add("PASS "+label);}
    static void Move(Rigidbody2D body,Vector2 point){body.velocity=Vector2.zero;body.position=point;body.transform.position=point;Physics2D.SyncTransforms();}
    static T Find<T>() where T:UnityEngine.Object=>FindObjectOfType<T>(true);
    IEnumerator Capture(string name)
    {
        foreach(var graphic in FindObjectsOfType<Graphic>())graphic.SetAllDirty();
        Canvas.ForceUpdateCanvases();
        yield return new WaitForEndOfFrame();
        var image=ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Dir+name+".png",image.EncodeToPNG());Destroy(image);yield return null;
    }
    IEnumerator Buttons(GameObject root)
    {
        yield return new WaitForSecondsRealtime(.15f);
        Canvas.ForceUpdateCanvases();
        foreach(var b in root.GetComponentsInChildren<Button>().Where(b=>b.IsInteractable()))
        {
            var feedback=b.GetComponent<AternaButtonFeedback>();Check(feedback,b.name+" has feedback and hit filter");
            var canvas=b.GetComponentInParent<Canvas>();var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
            var rect=b.transform as RectTransform;Vector2 center=RectTransformUtility.WorldToScreenPoint(camera,rect.TransformPoint(rect.rect.center));
            var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=center},hits);
            Check(hits.Count>0&&hits[0].gameObject.GetComponentInParent<Button>()==b,b.name+" center receives the pointer; first="+(hits.Count>0?hits[0].gameObject.name:"none")+" filter="+feedback.IsRaycastLocationValid(center,camera));
            Vector2 outside=RectTransformUtility.WorldToScreenPoint(camera,rect.TransformPoint(new Vector3(rect.rect.xMax+2,rect.rect.center.y)));
            Check(!feedback.IsRaycastLocationValid(outside,camera),b.name+" rejects pointer outside its own rectangle");
            ExecuteEvents.Execute(b.gameObject,new PointerEventData(EventSystem.current){position=outside},ExecuteEvents.pointerExitHandler);yield return new WaitForSecondsRealtime(.3f);
            var image=b.targetGraphic as Image;var initial=image.color;Vector2 size=rect.rect.size;
            var text=b.GetComponentInChildren<TMP_Text>();float font=text?text.fontSize:0;
            ExecuteEvents.Execute(b.gameObject,new PointerEventData(EventSystem.current){position=center},ExecuteEvents.pointerEnterHandler);yield return new WaitForSecondsRealtime(.2f);
            Check(image.color!=initial,b.name+" visibly changes color on hover");
            if(b.name=="ClearCacheButton")yield return Capture("cache-hover");
            Check(rect.rect.size==size&&(!text||text.fontSize==font),b.name+" hover does not resize text or button");
            if(text){text.ForceMeshUpdate();Check(!text.isTextOverflowing,b.name+" label fits");}
            ExecuteEvents.Execute(b.gameObject,new PointerEventData(EventSystem.current){position=outside},ExecuteEvents.pointerExitHandler);yield return new WaitForSecondsRealtime(.3f);
            Check(Vector4.Distance(image.color,initial)<.01f,b.name+" leaves hover color after pointer exit");
        }
    }
    IEnumerator Run()
    {
        SceneManager.LoadScene("Menu");yield return null;
        Check(AternaLocalization.AllStrings.All(s=>!s.Contains('\u2014')),"UI text contains no em dashes");
        foreach(var key in new[]{"settings.clear","settings.clear_info","settings.cleared"})Check(AternaLocalization.Get(key,GameLanguage.Russian)!=key&&AternaLocalization.Get(key,GameLanguage.English)!=key,"Reset text is translated: "+key);
        var main=GameObject.Find("CanvasMenu").transform.Find("Menu").gameObject;yield return Buttons(main);
        var data=GameSettings.Current;data.language=GameLanguage.English;data.volume=.23f;data.windowed=true;GameSettings.SaveAndApply(data);
        AramaProgress.Collect(AramaProgress.Hook);AramaProgress.Collect(AramaProgress.HunterCache);AramaProgress.Collect(AramaProgress.Seal);AramaProgress.DefeatBoss();AramaProgress.OpenShortcut();AramaProgress.Complete();
        var settings=Find<SettingsMenuController>();settings.OpenSettings();yield return null;yield return Buttons(settings.gameObject);
        foreach(var dropdown in settings.GetComponentsInChildren<TMP_Dropdown>())
        {
            var canvas=dropdown.GetComponentInParent<Canvas>();var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
            var rect=dropdown.transform as RectTransform;var point=RectTransformUtility.WorldToScreenPoint(camera,rect.TransformPoint(rect.rect.center));var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=point},hits);
            Check(hits.Count>0&&hits[0].gameObject.GetComponentInParent<TMP_Dropdown>()==dropdown,dropdown.name+" header accepts pointer");
            ExecuteEvents.Execute(dropdown.gameObject,new PointerEventData(EventSystem.current){position=point,button=PointerEventData.InputButton.Left},ExecuteEvents.pointerClickHandler);yield return null;
            Check(dropdown.IsExpanded,dropdown.name+" opens on click");
            var item=dropdown.GetComponentsInChildren<Toggle>().First();rect=item.transform as RectTransform;point=RectTransformUtility.WorldToScreenPoint(camera,rect.TransformPoint(rect.rect.center));hits.Clear();EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=point},hits);
            Check(hits.Count>0&&hits[0].gameObject.GetComponentInParent<Toggle>()==item,dropdown.name+" expanded item receives pointer");dropdown.Hide();yield return new WaitForSecondsRealtime(.2f);
        }
        yield return Capture("settings-en");
        settings.transform.Find("ClearCacheButton").GetComponent<Button>().onClick.Invoke();yield return new WaitForSecondsRealtime(.4f);
        Check(!AramaProgress.Completed&&!AramaProgress.BossDefeated&&AramaProgress.ItemCount==0&&AramaProgress.Checkpoint==-1&&!AramaProgress.ShortcutOpen,"Clear button removes all Arama progress immediately");
        Check(!PlayerPrefs.HasKey(AramaProgress.SaveKey)&&!PlayerPrefs.HasKey("Settings.Language")&&!PlayerPrefs.HasKey("Settings.Volume"),"Clear removes saved preference keys");
        Check(GameSettings.Current.language==GameLanguage.Russian&&GameSettings.RuntimeLanguage==GameLanguage.Russian&&Mathf.Abs(AudioListener.volume-1)<.001f,"Clear applies default language and volume immediately");
        Check(!FindObjectsOfType<Transform>(true).Single(t=>t.name=="ConfirmationPanel").gameObject.activeSelf,"Clear asks for no confirmation");
        var resolution=GameSettings.GetResolution(GameSettings.Current.resolutionIndex);
        Check(settings.transform.Find("ResolutionDropdown").GetComponent<TMP_Dropdown>().captionText.text==resolution.x+" × "+resolution.y,"Clear refreshes the resolution caption");
        Check(settings.clearStatus.Key=="settings.cleared","Clear shows successful reset status");
        yield return Capture("settings-cleared-ru");
        settings.ExitSettings();yield return null;Check(!settings.gameObject.activeSelf,"Back after clear does not ask to save stale edits");
        settings.OpenSettings();settings.transform.Find("AudioSlider").GetComponent<Slider>().value=.9f;settings.ExitSettings();yield return null;
        var confirmation=FindObjectsOfType<Transform>(true).Single(t=>t.name=="ConfirmationPanel").gameObject;
        yield return Buttons(confirmation);confirmation.transform.Find("NoButton").GetComponent<Button>().onClick.Invoke();yield return null;
        AramaProgress.Collect(AramaProgress.Hook);AramaProgress.Collect(AramaProgress.HunterCache);AramaProgress.SetCheckpoint(5);AramaProgress.DefeatBoss();AramaProgress.Complete();
        SceneManager.LoadScene("Arama");yield return new WaitForSecondsRealtime(.7f);
        var player=GameObject.FindGameObjectWithTag("Player");Check(Mathf.Abs(player.transform.position.x+9)<.1f&&AramaProgress.Checkpoint==-1,"Completed Arama starts at entrance, not at boss checkpoint");
        SceneManager.LoadScene("Menu");yield return null;settings=Find<SettingsMenuController>();settings.OpenSettings();settings.transform.Find("ClearCacheButton").GetComponent<Button>().onClick.Invoke();
        SceneManager.LoadScene("Arama");yield return new WaitForSecondsRealtime(.7f);
        player=GameObject.FindGameObjectWithTag("Player");var body=player.GetComponent<Rigidbody2D>();player.GetComponent<PlayerController>().enabled=false;player.GetComponent<Health>().CanTakeDamage=false;
        Check(!player.GetComponent<PlayerEquipment>().hasGun&&!player.GetComponent<PlayerEquipment>().hasGrappleHook&&!Find<AramaBoss>().IsDefeated,"Arama starts fresh after clear");
        var combat=player.GetComponent<PlayerCombat>();float before=combat.Damage;
        var upgrade=FindObjectsOfType<AramaPersistentPickup>(true).Single(p=>p.itemId==AramaProgress.Seal);
        Check(upgrade.GetComponent<Collider2D>().bounds.center.x<177,"Sword secret is available before the boss");
        Move(body,upgrade.GetComponent<Collider2D>().bounds.center);yield return new WaitForSeconds(.2f);
        Check(combat.Damage==before+10&&!AramaProgress.BossDefeated,"Real pickup upgrades sword damage by 10 before the boss");
        yield return new WaitForSeconds(.8f);
        yield return Capture("sword-secret");
        body.bodyType=RigidbodyType2D.Kinematic;var swordPoint=(Transform)typeof(PlayerCombat).GetField("attackPoint",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(combat);
        var dummy=new GameObject("QA sword target");dummy.transform.position=swordPoint.position;dummy.AddComponent<BoxCollider2D>();var target=dummy.AddComponent<Health>();float targetHP=target.CurrentHealth;Physics2D.SyncTransforms();
        typeof(PlayerCombat).GetMethod("TryAttack",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(combat,null);yield return new WaitForSeconds(.3f);Check(target.CurrentHealth==targetHP-combat.Damage,"Upgraded sword applies the extra damage to an actual target");Destroy(dummy);
        SceneManager.LoadScene("Arama");yield return new WaitForSecondsRealtime(.6f);player=GameObject.FindGameObjectWithTag("Player");body=player.GetComponent<Rigidbody2D>();player.GetComponent<PlayerController>().enabled=false;player.GetComponent<Health>().CanTakeDamage=false;
        Check(player.GetComponent<PlayerCombat>().Damage==before+10&&!FindObjectsOfType<AramaPersistentPickup>(true).Single(p=>p.itemId==AramaProgress.Seal).gameObject.activeSelf,"Sword upgrade survives reload without respawning pickup");
        var exit=Find<AramaExit>();exit.Complete();Check(!AramaProgress.Completed,"Exit cannot be triggered remotely");
        AramaProgress.DefeatBoss();Move(body,new Vector2(249,-3.07f));yield return new WaitForSeconds(.35f);
        Check(exit.hint.activeSelf&&exit.hint.GetComponent<Button>(),"Exit prompt is now a real button");yield return Buttons(exit.hint);
        yield return Capture("exit-button");exit.hint.GetComponent<Button>().onClick.Invoke();yield return new WaitForSecondsRealtime(.2f);
        Check(AramaProgress.Completed&&exit.ui.IsOpen&&!exit.hint.activeSelf,"Clicking exit completes level and hides prompt below victory panel");yield return Buttons(exit.ui.panel);
        yield return Capture("victory");exit.ui.Primary();yield return null;Check(SceneManager.GetActiveScene().name=="Map","Victory primary button opens map");
        var map=Find<AramaMap>();yield return Buttons(map.GetComponentInParent<Canvas>().gameObject);
        foreach(var feedback in FindObjectsOfType<AternaButtonFeedback>().Where(f=>f.additionalGraphic))
        {
            var canvas=feedback.GetComponentInParent<Canvas>();var rect=feedback.additionalGraphic.rectTransform;
            var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
            Vector2 point=RectTransformUtility.WorldToScreenPoint(camera,rect.TransformPoint(rect.rect.center));var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=point},hits);
            Check(hits.Count>0&&hits[0].gameObject.GetComponentInParent<Button>()==feedback.GetComponent<Button>(),feedback.name+" map marker and caption share the same action; first="+(hits.Count>0?hits[0].gameObject.name:"none")+" raycast="+feedback.additionalGraphic.raycastTarget+" filter="+feedback.IsRaycastLocationValid(point,camera));
        }
        map.AramaPress();yield return null;yield return Buttons(map.completedPanel);map.completedPanel.GetComponentInChildren<Button>().onClick.Invoke();
        SceneManager.LoadScene("ChoiseCharacter");yield return null;yield return Buttons(FindObjectsOfType<Button>().First().GetComponentInParent<Canvas>().gameObject);
        foreach(var scene in new[]{"Traning","Arama"})
        {
            SceneManager.LoadScene(scene);yield return null;var pause=Find<PauseMenuController>();pause.PauseGame();
            var panel=FindObjectsOfType<Transform>(true).Single(t=>t.name=="PauseMenuPanel").gameObject;yield return Buttons(panel);
            panel.transform.Find("MainMenuButton").GetComponent<Button>().onClick.Invoke();yield return null;
            var confirm=FindObjectsOfType<Transform>(true).Single(t=>t.name=="ConfirmExitPanel").gameObject;yield return Buttons(confirm);confirm.transform.Find("NoButton").GetComponent<Button>().onClick.Invoke();pause.ResumeGame();
            var gameOver=FindObjectsOfType<GameOverMenu>(true).Single(g=>g.name=="GameOverPanel");gameOver.ShowMenu();yield return Buttons(gameOver.gameObject);
        }
    }
    void Restore()
    {
        if(restored||existed==null)return;restored=true;
        for(int i=0;i<keys.Length;i++){if(!existed[i])PlayerPrefs.DeleteKey(keys[i]);else if(i==5)PlayerPrefs.SetFloat(keys[i],volume);else if(i==6)PlayerPrefs.SetString(keys[i],progress);else PlayerPrefs.SetInt(keys[i],ints[i]);}
        PlayerPrefs.Save();AramaProgress.Reload();GameSettings.ReloadFromPreferences();Time.timeScale=1;
    }
    void OnDestroy(){Restore();}void OnApplicationQuit(){Restore();}
}
#endif
