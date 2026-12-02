#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Aterna.Arama;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class AternaResponsiveChecks : MonoBehaviour
{
    readonly List<string> results = new List<string>();
    readonly Vector2Int[] sizes = {new Vector2Int(1920,1080),new Vector2Int(1600,900),new Vector2Int(1366,768),new Vector2Int(1280,720),new Vector2Int(1024,768),new Vector2Int(800,600),new Vector2Int(1280,540),new Vector2Int(1280,800)};
    string Dir => Path.GetFullPath("docs/ui-responsive/"+(Application.isEditor?"editor":"windows")+"/");
    SettingsData original; string progress; bool progressExists, restored; Vector2Int viewport;
    readonly string[] prefKeys={"Settings.Resolution","Settings.ResolutionWidth","Settings.ResolutionHeight","Settings.Windowed","Settings.Language","Settings.Volume"};
    bool[] hadPrefs;int[] prefInts;float prefVolume;
    int failures; string state;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Launch()
    {
        bool run=Environment.GetCommandLineArgs().Contains("-aternaResponsiveQA");
#if UNITY_EDITOR
        if(File.Exists("Temp/ResponsiveReview/check.request")){File.Delete("Temp/ResponsiveReview/check.request");run=true;}
#endif
        if(run)new GameObject("Responsive UI checks").AddComponent<AternaResponsiveChecks>();
    }
    IEnumerator Start()
    {
        DontDestroyOnLoad(gameObject); Application.runInBackground=true; Directory.CreateDirectory(Dir);
        original=GameSettings.Current;progressExists=PlayerPrefs.HasKey(AramaProgress.SaveKey);progress=PlayerPrefs.GetString(AramaProgress.SaveKey);
        hadPrefs=prefKeys.Select(PlayerPrefs.HasKey).ToArray();prefInts=prefKeys.Select(k=>PlayerPrefs.GetInt(k)).ToArray();prefVolume=PlayerPrefs.GetFloat("Settings.Volume",1);
        Application.logMessageReceived+=Log;
        SceneManager.sceneLoaded+=PrepareLoading;
#if UNITY_EDITOR
        var view=UnityEditor.EditorWindow.GetWindow(typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView"));view.Show();view.Focus();
#endif
        var stack=new Stack<IEnumerator>();stack.Push(Run());
        while(stack.Count>0)
        {
            object next;
            try {if(!stack.Peek().MoveNext()){stack.Pop();continue;}next=stack.Peek().Current;}
            catch(Exception e){Check(false,"EXCEPTION "+e);break;}
            if(next is IEnumerator nested && !(next is CustomYieldInstruction)){stack.Push(nested);continue;}
            yield return next;
        }
        Restore(); Application.logMessageReceived-=Log;SceneManager.sceneLoaded-=PrepareLoading;
        results.Add("TOTAL FAIL="+failures);File.WriteAllLines(Dir+"results.txt",results);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying=false;
#else
        Application.Quit(failures==0?0:1);
#endif
    }
    void Log(string message,string stack,LogType type){if(type==LogType.Exception||type==LogType.Error)Check(false,"runtime: "+message);}
    void PrepareLoading(Scene scene,LoadSceneMode mode)
    {
        if(scene.name!="Load Scene")return;
        foreach(var timer in FindObjectsOfType<SceneDelayLoader>()) {timer.StopAllCoroutines();timer.enabled=false;}
        foreach(var timer in FindObjectsOfType<TimedSceneChanger>()) {timer.StopAllCoroutines();timer.enabled=false;}
    }
    void Check(bool passed,string message){results.Add((passed?"PASS ":"FAIL ")+state+" | "+message);if(!passed)failures++;}
    static string PathOf(Transform t)=>t.parent?PathOf(t.parent)+"/"+t.name:t.name;
    static GameObject Find(string name)=>FindObjectsOfType<Transform>(true).First(t=>t.name==name).gameObject;
    static Rect Bounds(RectTransform rect,Canvas canvas)
    {
        var corners=new Vector3[4];rect.GetWorldCorners(corners);
        var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
        Vector2 a=RectTransformUtility.WorldToScreenPoint(camera,corners[0]), b=RectTransformUtility.WorldToScreenPoint(camera,corners[2]);
        return Rect.MinMaxRect(a.x,a.y,b.x,b.y);
    }
    bool OnScreen(Rect r)=>r.xMin>=-1&&r.yMin>=-1&&r.xMax<=Screen.width+1&&r.yMax<=Screen.height+1&&r.width>0&&r.height>0;
    IEnumerator Size(Vector2Int size)
    {
        viewport=size;
#if UNITY_EDITOR
        var type=AppDomain.CurrentDomain.GetAssemblies().First(a=>a.GetName().Name=="Assembly-CSharp-Editor").GetType("AternaUIReview");
        type.GetMethod("SetSize",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{size.x,size.y});
#else
        Screen.SetResolution(size.x,size.y,FullScreenMode.Windowed);
#endif
        yield return new WaitForSecondsRealtime(.14f);yield return null;
        Check(Screen.width==size.x&&Screen.height==size.y,"actual viewport "+Screen.width+"x"+Screen.height+" requested "+size);
    }
    IEnumerator Frame(string label,bool screenshot=false)
    {
        state=SceneManager.GetActiveScene().name+" "+viewport.x+"x"+viewport.y+" "+GameSettings.RuntimeLanguage+" "+label;
#if UNITY_STANDALONE && !UNITY_EDITOR
        if(Screen.fullScreenMode==FullScreenMode.Windowed)
        {
            float timeout=Time.realtimeSinceStartup+1.5f;
            var area=Screen.mainWindowDisplayInfo.workArea;
            while((Screen.mainWindowPosition.x<area.xMin || Screen.mainWindowPosition.y<area.yMin)&&Time.realtimeSinceStartup<timeout)yield return null;
            var origin=Screen.mainWindowPosition;
            Check(origin.x>=area.xMin&&origin.y>=area.yMin&&origin.x<area.xMax&&origin.y<area.yMax,"native window origin visible "+origin+" work area "+area);
        }
#endif
        foreach(var graphic in FindObjectsOfType<Graphic>())graphic.SetAllDirty();Canvas.ForceUpdateCanvases();
        yield return null;yield return new WaitForEndOfFrame();
        foreach(var canvas in FindObjectsOfType<Canvas>())
        {
            if(canvas.renderMode==RenderMode.WorldSpace)continue;
            Check(canvas.GetComponentInParent<CanvasScaler>()!=null,"Canvas checked: "+PathOf(canvas.transform));
        }
        foreach(var text in FindObjectsOfType<TMP_Text>())
        {
            var canvas=text.GetComponentInParent<Canvas>();
            if(!canvas || canvas.renderMode==RenderMode.WorldSpace || string.IsNullOrWhiteSpace(text.text)||text.color.a<.01f)continue;
            // Dropdown rows outside their scroll viewport are intentionally clipped.
            if(text.GetComponentInParent<ScrollRect>())continue;
            text.ForceMeshUpdate();
            Check(OnScreen(Bounds(text.rectTransform,canvas)),"text bounds "+PathOf(text.transform)+" "+Bounds(text.rectTransform,canvas));
            Check(!text.isTextOverflowing,"text fits "+PathOf(text.transform));
        }
        foreach(var text in FindObjectsOfType<Text>())
        {
            var canvas=text.GetComponentInParent<Canvas>();
            if(canvas&&canvas.renderMode!=RenderMode.WorldSpace&&!string.IsNullOrWhiteSpace(text.text)&&text.color.a>.01f&&!text.GetComponentInParent<ScrollRect>())
                Check(OnScreen(Bounds(text.rectTransform,canvas)),"legacy text bounds "+PathOf(text.transform));
        }
        foreach(var control in FindObjectsOfType<Selectable>())
        {
            if(!control.IsInteractable()||control.GetComponentInParent<ScrollRect>())continue;
            var canvas=control.GetComponentInParent<Canvas>();if(!canvas||canvas.renderMode==RenderMode.WorldSpace)continue;
            Check(OnScreen(Bounds(control.transform as RectTransform,canvas)),"control bounds "+PathOf(control.transform));
            if(control is Button button)
            {
                if(button.name=="Blocker")continue;
                if(FindObjectsOfType<TMP_Dropdown>().Any(d=>d.IsExpanded)&&!button.GetComponentInParent<ScrollRect>())continue;
                var map=FindObjectOfType<AramaMap>();
                if(map&&map.completedPanel.activeInHierarchy&&!button.transform.IsChildOf(map.completedPanel.transform))continue;
                var point=Bounds(button.transform as RectTransform,canvas).center;
                var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=point},hits);
                Check(hits.Count>0&&hits[0].gameObject.GetComponentInParent<Button>()==button,"button reachable "+PathOf(button.transform)+" top="+(hits.Count>0?PathOf(hits[0].gameObject.transform):"none"));
            }
        }
        var healthCanvas=FindObjectsOfType<Canvas>().FirstOrDefault(c=>c.name=="HealthCanvas");
        if(healthCanvas)
        {
            var portrait=healthCanvas.GetComponentsInChildren<Image>().Single(i=>i.name=="Image");
            var bar=healthCanvas.GetComponentsInChildren<Slider>().Single();var text=healthCanvas.GetComponentsInChildren<TMP_Text>().Single(t=>t.name=="HealthText");
            var rect=Bounds(portrait.rectTransform,healthCanvas);
            Check(portrait.sprite&&portrait.color.a>.9f&&OnScreen(rect)&&rect.width>=70&&rect.height>=70,"portrait remains visible with usable size "+rect);
            Check(OnScreen(Bounds(bar.transform as RectTransform,healthCanvas))&&bar.fillRect.gameObject.activeInHierarchy,"HP bar visible");
            Check(OnScreen(Bounds(text.rectTransform,healthCanvas))&&!text.isTextOverflowing,"HP number visible");
            var actor=GameObject.FindGameObjectWithTag("Player");var hp=actor?actor.GetComponent<Health>():null;
            if(hp)
            {
                Check(Mathf.Abs(bar.value-hp.CurrentHealth)<.001f&&Mathf.Abs(bar.maxValue-hp.MaxHealth)<.001f,"HP bar retains its player binding");
                Check(text.text==Mathf.CeilToInt(hp.CurrentHealth)+" / "+Mathf.CeilToInt(hp.MaxHealth),"HP number retains its player binding");
            }
        }
        if(screenshot)
        {
            var image=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Dir+state.Replace(' ','_')+".png",image.EncodeToPNG());Destroy(image);
        }
        File.WriteAllText(Dir+"progress.txt",state+" failures="+failures);
    }
    IEnumerator Run()
    {
        foreach(string scene in new[]{"Menu","Traning","Arama","ChoiseCharacter","Map","Load Scene","Batava","CTown"})
        {
            Time.timeScale=1;yield return SceneManager.LoadSceneAsync(scene);yield return null;
            // Audit loading UI without allowing its timer to switch to gameplay mid-check.
            foreach(var timer in FindObjectsOfType<SceneDelayLoader>())timer.enabled=false;
            foreach(var timer in FindObjectsOfType<TimedSceneChanger>())timer.enabled=false;
            var actor=GameObject.FindGameObjectWithTag("Player");
            if(actor)
            {
                var hp=actor.GetComponent<Health>();if(hp)hp.CanTakeDamage=false;
                var controller=actor.GetComponent<PlayerController>();if(controller)controller.enabled=false;
                var body=actor.GetComponent<Rigidbody2D>();if(body){body.bodyType=RigidbodyType2D.Kinematic;body.velocity=Vector2.zero;}
            }
            foreach(var enemy in FindObjectsOfType<AramaEnemy>())enemy.enabled=false;
            foreach(var enemy in FindObjectsOfType<EnemyAI>())enemy.enabled=false;
            var boss=FindObjectOfType<AramaBoss>();if(boss)boss.enabled=false;
            var pause=FindObjectOfType<PauseMenuController>(true);var settings=FindObjectOfType<SettingsMenuController>(true);
            var ending=FindObjectOfType<AramaEndUI>(true);
            foreach(var size in sizes)
            {
                yield return Size(size);
                foreach(var language in new[]{GameLanguage.Russian,GameLanguage.English})
                {
                    GameSettings.PreviewLanguage(language);Time.timeScale=0;
                    bool shot=size==new Vector2Int(1024,768)&&language==GameLanguage.Russian || size==new Vector2Int(1280,540)&&language==GameLanguage.English;
                    yield return Frame("HUD",shot);
                    var hud=FindObjectOfType<PlayerHUD>();
                    if(hud)
                    {
                        hud.ShowLocalizedNotification("notification.gun");yield return Frame("Notification");
                        ((GameObject)typeof(PlayerHUD).GetField("notificationPanel",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(hud)).SetActive(false);
                    }
                    if(settings)
                    {
                        if(pause)pause.OpenSettings();else settings.OpenSettings();
                        GameSettings.PreviewLanguage(language);yield return Frame("Settings",shot);
                        var resolution=settings.GetComponentsInChildren<TMP_Dropdown>().First(d=>d.name=="ResolutionDropdown");
                        resolution.Show();yield return Frame("ResolutionList");resolution.Hide();yield return new WaitForSecondsRealtime(.2f);
                        var languages=settings.GetComponentsInChildren<TMP_Dropdown>().First(d=>d.name=="LaguageDropdown");
                        languages.Show();yield return Frame("LanguageList");languages.Hide();yield return new WaitForSecondsRealtime(.2f);
                        var volume=settings.GetComponentsInChildren<Slider>().Single();volume.value=volume.value>.5f?volume.value-.001f:volume.value+.001f;
                        settings.ExitSettings();GameSettings.PreviewLanguage(language);yield return Frame("ConfirmSettings");settings.DiscardAndExit();
                        if(pause)pause.ResumeGame();Time.timeScale=0;GameSettings.PreviewLanguage(language);
                    }
                    if(pause)
                    {
                        pause.PauseGame();yield return Frame("Pause",shot);
                        pause.OpenExitConfirmation();yield return Frame("ConfirmExit");pause.CancelExitConfirmation();pause.ResumeGame();Time.timeScale=0;
                        var panel=Find("PlayerPanel");panel.SetActive(true);yield return Frame("Character",shot);panel.SetActive(false);
                        var gameOver=FindObjectsOfType<GameOverMenu>(true).Single(g=>g.name=="GameOverPanel");gameOver.ShowMenu();yield return Frame("GameOver",shot);gameOver.gameObject.SetActive(false);
                        if(ending)
                        {
                            ending.enabled=false;ending.bossBar.SetActive(true);yield return Frame("BossBar",shot);ending.bossBar.SetActive(false);ending.enabled=true;
                            var exit=FindObjectOfType<AramaExit>();exit.enabled=false;exit.hint.SetActive(true);yield return Frame("ExitHint");exit.hint.SetActive(false);exit.enabled=true;
                            var route=Find("RouteHint");route.SetActive(true);yield return Frame("RouteHint");route.SetActive(false);
                            var equipment=actor.GetComponent<PlayerEquipment>();equipment.hasGun=true;equipment.currentItem=PlayerEquipment.EquippedItem.Gun;
                            Time.timeScale=1;yield return Frame("ThornshootHUD",shot);equipment.currentItem=PlayerEquipment.EquippedItem.Sword;Time.timeScale=0;
                            ending.ShowCompletion();yield return Frame("LevelVictory",shot);ending.panel.SetActive(false);
                        }
                    }
                    var map=FindObjectOfType<AramaMap>();
                    if(map)
                    {
                        AramaProgress.DefeatBoss();AramaProgress.Complete();map.AramaPress();yield return Frame("CompletedLevel",shot);map.completedPanel.SetActive(false);
                    }
                }
            }
            if(actor&&actor.GetComponent<PlayerHUD>())results.Add("INFO actor HUD component on Player");
        }
        // Reproduce a native window left outside the monitor, then change its size.
#if UNITY_STANDALONE && !UNITY_EDITOR
        var display=Screen.mainWindowDisplayInfo;
        yield return Screen.MoveMainWindowTo(display,new Vector2Int(-250,-100));
        yield return Size(new Vector2Int(1024,768));yield return Frame("RecoveredWindow");
#endif
        // Apply every resolution offered by the real settings dropdown, while HUDs exist.
        foreach(string scene in new[]{"Menu","Traning","Arama"})
        {
            Time.timeScale=1;yield return SceneManager.LoadSceneAsync(scene);yield return null;
            var actor=GameObject.FindGameObjectWithTag("Player");
            if(actor)
            {
                actor.GetComponent<Health>().CanTakeDamage=false;actor.GetComponent<PlayerController>().enabled=false;
                var body=actor.GetComponent<Rigidbody2D>();body.bodyType=RigidbodyType2D.Kinematic;body.velocity=Vector2.zero;
            }
            var pause=FindObjectOfType<PauseMenuController>(true);var menu=FindObjectOfType<SettingsMenuController>(true);
            for(int i=0;i<GameSettings.ResolutionCount;i++)
            {
                viewport=GameSettings.GetResolution(i);
                if(pause)pause.OpenSettings();else menu.OpenSettings();
                var dropdown=menu.GetComponentsInChildren<TMP_Dropdown>().Single(d=>d.name=="ResolutionDropdown");
                var window=menu.GetComponentsInChildren<Toggle>().First(t=>t.name=="WindowToggle");
                window.isOn=true;dropdown.value=i;yield return new WaitForSecondsRealtime(.18f);
                Check(Screen.width==viewport.x&&Screen.height==viewport.y,"dropdown applies actual resolution "+viewport);
                menu.ExitSettings();yield return Frame("ApplyConfirmation");menu.ConfirmApplyAndExit();if(pause)pause.ResumeGame();
                yield return Frame("AppliedHUD");
            }
            if(pause)pause.OpenSettings();else menu.OpenSettings();
            var fullscreen=menu.GetComponentsInChildren<Toggle>().First(t=>t.name=="WindowToggle");fullscreen.isOn=false;
            yield return new WaitForSecondsRealtime(.3f);viewport=new Vector2Int(Screen.width,Screen.height);
            Check(Application.isEditor || Screen.fullScreen,Application.isEditor?"fullscreen preview in Game View":"fullscreen enabled");yield return Frame("FullscreenSettings");
            menu.ExitSettings();menu.DiscardAndExit();if(pause)pause.ResumeGame();yield return new WaitForSecondsRealtime(.3f);
            viewport=new Vector2Int(Screen.width,Screen.height);Check(!Screen.fullScreen,"discard restores windowed mode");yield return Frame("RestoredHUD");
        }
        yield return SceneManager.LoadSceneAsync("Menu");yield return null;
    }
    void Restore()
    {
        if(restored||original==null)return;restored=true;
        if(progressExists)PlayerPrefs.SetString(AramaProgress.SaveKey,progress);else PlayerPrefs.DeleteKey(AramaProgress.SaveKey);
        for(int i=0;i<prefKeys.Length;i++){if(!hadPrefs[i])PlayerPrefs.DeleteKey(prefKeys[i]);else if(i==5)PlayerPrefs.SetFloat(prefKeys[i],prefVolume);else PlayerPrefs.SetInt(prefKeys[i],prefInts[i]);}
        PlayerPrefs.Save();AramaProgress.Reload();GameSettings.ReloadFromPreferences();Time.timeScale=1;
    }
    void OnDestroy(){Restore();}void OnApplicationQuit(){Restore();}
}
#endif
