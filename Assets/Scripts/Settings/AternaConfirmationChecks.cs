#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class AternaConfirmationChecks : MonoBehaviour
{
    private string output;
    private readonly List<string> results=new List<string>();
    private readonly string[] prefKeys={"Settings.Resolution","Settings.ResolutionWidth","Settings.ResolutionHeight","Settings.Windowed","Settings.Language","Settings.Volume"};
    private bool[] existed;private int[] ints;private float volume;
    private bool progressExisted;private string progressRaw;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Launch()
    {
        string path=null;var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-aterna-confirmation-checks");if(index>=0&&index+1<args.Length)path=args[index+1];
#if UNITY_EDITOR
        const string request="Temp/UIIntegration/confirmation-checks.request";if(File.Exists(request)){path=File.ReadAllText(request).Trim();File.Delete(request);}
#endif
        if(string.IsNullOrEmpty(path))return;var go=new GameObject("Confirmation and localization checks");DontDestroyOnLoad(go);go.AddComponent<AternaConfirmationChecks>().output=path;
    }
    IEnumerator Start()
    {
        Application.runInBackground=true;
#if UNITY_EDITOR
        var gameView=UnityEditor.EditorWindow.GetWindow(typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView"));gameView.Show();gameView.Focus();
#endif
        Directory.CreateDirectory(output);existed=prefKeys.Select(PlayerPrefs.HasKey).ToArray();ints=prefKeys.Select(k=>PlayerPrefs.GetInt(k)).ToArray();volume=PlayerPrefs.GetFloat("Settings.Volume",1);
        progressExisted=PlayerPrefs.HasKey(Aterna.Arama.AramaProgress.SaveKey);progressRaw=PlayerPrefs.GetString(Aterna.Arama.AramaProgress.SaveKey);
        Application.logMessageReceived+=Log;
        foreach(var scene in new[]{"Menu","Traning","Arama"})
        {
            yield return SceneManager.LoadSceneAsync(scene);yield return null;
            if(scene!="Menu")FindObjectOfType<PauseMenuController>().PauseGame();
            Open();var baseline=GameSettings.Current;var audio=Find("AudioSlider").GetComponent<Slider>();audio.value=baseline.volume>.5f?baseline.volume-.00001f:baseline.volume+.00001f;
            Check(Mathf.Abs(GameSettings.Current.volume-baseline.volume)<.000001f,scene+" tiny volume is a preview, not saved");
            Check(Mathf.Abs(PlayerPrefs.GetFloat("Settings.Volume",baseline.volume)-baseline.volume)<.000001f,scene+" preview does not overwrite saved preferences");
            Click(Find("ExitSettings"));Check(Find("ConfirmationPanel").activeInHierarchy,scene+" even tiny volume requests confirmation");
            yield return Capture(scene+"-Tiny-Confirm");Click(Find("ConfirmationPanel").transform.Find("NoButton").gameObject);yield return null;
            Check(Mathf.Abs(AudioListener.volume-baseline.volume)<.000001f,scene+" No restores volume");
            foreach(var language in new[]{GameLanguage.Russian,GameLanguage.English})
            {
                Open();var ld=Find("LaguageDropdown").GetComponent<TMP_Dropdown>();ld.value=language==baseline.language?1-(int)language:(int)language;
                Click(Find("ExitSettings"));Click(Find("ConfirmationPanel").transform.Find("CancelButton").gameObject);
                Check(Find("SettingsMenu").activeInHierarchy&&!Find("ConfirmationPanel").activeSelf,scene+" Cancel returns to editing");
                ld.value=(int)language;audio=Find("AudioSlider").GetComponent<Slider>();audio.value=language==GameLanguage.Russian?.34f:.67f;
                var toggle=Find("WindowToggle").GetComponent<Toggle>();toggle.isOn=true;
                var rd=Find("ResolutionDropdown").GetComponent<TMP_Dropdown>();int width=language==GameLanguage.Russian?1024:1920;int height=language==GameLanguage.Russian?768:1080;
                rd.value=Enumerable.Range(0,GameSettings.ResolutionCount).First(i=>GameSettings.GetResolution(i)==new Vector2Int(width,height));
                yield return new WaitForSecondsRealtime(.6f);
                Click(Find("ExitSettings"));Check(Find("ConfirmationPanel").activeInHierarchy,scene+" all changed controls request confirmation");
                yield return Capture(scene+"-"+language+"-Confirm");Click(Find("ConfirmationPanel").transform.Find("YesButton").gameObject);yield return null;
                Check(GameSettings.Current.language==language&&Mathf.Abs(GameSettings.Current.volume-audio.value)<.001f,scene+" Yes saves selected values");
                Check(PlayerPrefs.GetInt("Settings.Language")== (int)language && Mathf.Abs(PlayerPrefs.GetFloat("Settings.Volume")-audio.value)<.001f,scene+" Yes writes persistent preferences");
                Check(scene=="Menu" || Time.timeScale==0,scene+" settings close leaves pause intact");
                baseline=GameSettings.Current;Open();Check(Find("LaguageDropdown").GetComponent<TMP_Dropdown>().value==(int)language,scene+" reopening uses saved language");Click(Find("ExitSettings"));Check(!Find("ConfirmationPanel").activeSelf,scene+" unchanged controls close without confirmation");
            }
            Open();var saved=GameSettings.Current;var resolutions=Find("ResolutionDropdown").GetComponent<TMP_Dropdown>();
            resolutions.value=Enumerable.Range(0,GameSettings.ResolutionCount).First(i=>GameSettings.GetResolution(i).x==(GameSettings.GetResolution(saved.resolutionIndex).x==1024?1920:1024));
            Find("AudioSlider").GetComponent<Slider>().value=.123f;
            Find("LaguageDropdown").GetComponent<TMP_Dropdown>().value=1-(int)saved.language;
            Click(Find("ExitSettings"));Click(Find("ConfirmationPanel").transform.Find("NoButton").gameObject);yield return new WaitForSecondsRealtime(.5f);
            Check(GameSettings.Current.language==saved.language&&GameSettings.RuntimeLanguage==saved.language&&Mathf.Abs(AudioListener.volume-saved.volume)<.001f,scene+" No rolls back all previews");
            var savedSize=GameSettings.GetResolution(saved.resolutionIndex);Check(Screen.width==savedSize.x&&Screen.height==savedSize.y,scene+" No restores actual resolution");
            if(scene!="Menu")
            {
                FindObjectOfType<PauseMenuController>().ResumeGame();
                var hud=FindObjectOfType<PlayerHUD>();hud.ShowLocalizedNotification("notification.hook");
                foreach(var language in new[]{GameLanguage.Russian,GameLanguage.English})
                {
                    var data=GameSettings.Current;data.language=language;GameSettings.SaveAndApply(data);yield return null;
                    var notice=Find("Notification Message").GetComponent<TMP_Text>();Check(notice.text==AternaLocalization.Get("notification.hook"),scene+" live notification translation "+language);
                    if(scene=="Traning") { var tutorial=Find("TutorialText").GetComponent<TMP_Text>();Check(tutorial.text==AternaLocalization.Get("training.intro")||tutorial.text==AternaLocalization.Get("training.practice"),"tutorial translation "+language); }
                    yield return Capture(scene+"-"+language+"-HUD");
                }
                var health=GameObject.FindGameObjectWithTag("Player").GetComponent<Health>();health.TakeDamage(health.MaxHealth);
                float deathDelay=(float)typeof(PlayerController).GetField("deathAnimationDuration",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(health.GetComponent<PlayerController>());
                yield return new WaitForSecondsRealtime(deathDelay+.2f);
                Check(Find("GameOverPanel").activeInHierarchy,scene+" player death opens actual Game Over");
                foreach(var language in new[]{GameLanguage.Russian,GameLanguage.English})
                {
                    var data=GameSettings.Current;data.language=language;GameSettings.SaveAndApply(data);yield return null;
                    Check(Find("GameOverTitle").GetComponent<TMP_Text>().text==AternaLocalization.Get("gameover.title"),scene+" Game Over title "+language);
                    Check(Time.timeScale==0,scene+" defeat pauses gameplay");yield return Capture(scene+"-"+language+"-GameOver");
                }
                Click(Find("ContinueButton"));yield return null;Check(SceneManager.GetActiveScene().name==scene&&Time.timeScale==1,scene+" retry restarts and unpauses");
                Find("GameOverPanel").GetComponent<GameOverMenu>().ShowMenu();Click(Find("SurrenderButton"));yield return null;Check(SceneManager.GetActiveScene().name=="Menu"&&Time.timeScale==1,scene+" Game Over menu button");
            }
        }
        foreach(var scene in new[]{"ChoiseCharacter","Map"})
        {
            yield return SceneManager.LoadSceneAsync(scene);yield return null;
            foreach(var language in new[]{GameLanguage.Russian,GameLanguage.English}){var d=GameSettings.Current;d.language=language;GameSettings.SaveAndApply(d);yield return Capture(scene+"-"+language);}
        }
        SceneDelayLoader.LoadSelectedScene("Arama");yield return null;
        foreach(var language in new[]{GameLanguage.Russian,GameLanguage.English}){var d=GameSettings.Current;d.language=language;GameSettings.SaveAndApply(d);yield return Capture("Loading-"+language);}
        Restore();File.WriteAllLines(Path.Combine(output,"results.txt"),results);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying=false;
#else
        Application.Quit(results.Any(r=>r.StartsWith("FAIL"))?1:0);
#endif
    }
    void Open(){if(SceneManager.GetActiveScene().name=="Menu")Click(Find("SettingsButton"));else{FindObjectOfType<PauseMenuController>().PauseGame();Click(Find("SettingsButton"));}}
    static GameObject Find(string name)=>FindObjectsOfType<Transform>(true).First(t=>t.name==name).gameObject;
    void Click(GameObject go){var b=go.GetComponent<Button>();Check(go.activeInHierarchy&&b.interactable,go.name+" usable");Check(b.onClick.GetPersistentEventCount()>0&&b.onClick.GetPersistentTarget(0),go.name+" callback");b.onClick.Invoke();}
    IEnumerator Capture(string name)
    {
        yield return new WaitForSecondsRealtime(.15f);yield return new WaitForEndOfFrame();Canvas.ForceUpdateCanvases();
        foreach(var localized in FindObjectsOfType<LocalizedText>(true))
        {
            Check(AternaLocalization.Get(localized.Key)!=localized.Key,name+" known key "+localized.Key);
            if(!localized.gameObject.activeInHierarchy)continue;var t=localized.GetComponent<TMP_Text>();if(t)Check(t.text==AternaLocalization.Get(localized.Key),name+" translation "+localized.Key);
        }
        foreach(var t in FindObjectsOfType<TMP_Text>())
        {
            if(!t.GetComponentInParent<Canvas>())continue;t.ForceMeshUpdate();
            Check(t.fontSize>0,name+" visible font size "+t.name);
            Check(!t.isTextOverflowing,name+" text fits "+t.name);
            Check(t.font.HasCharacters(t.text??"",out uint[] missing,true),name+" glyphs "+t.name);
        }
        foreach(var b in FindObjectsOfType<Button>())
        {
            if(!b.IsInteractable())continue;var c=b.GetComponentInParent<Canvas>();if(!c)continue;var r=b.transform as RectTransform;
            var hits=new List<RaycastResult>();var point=RectTransformUtility.WorldToScreenPoint(c.renderMode==RenderMode.ScreenSpaceOverlay?null:c.worldCamera,r.TransformPoint(r.rect.center));
            if(EventSystem.current)EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=point},hits);
            Check(hits.Count>0&&hits[0].gameObject.GetComponentInParent<Button>()==b,name+" pointer "+b.name);
        }
        ScreenCapture.CaptureScreenshot(Path.Combine(output,name+".png"));yield return null;
    }
    void Check(bool ok,string message){results.Add((ok?"PASS ":"FAIL ")+message);}
    void Log(string message,string stack,LogType type){if(type==LogType.Exception||type==LogType.Error){results.Add("FAIL runtime "+message);File.WriteAllLines(Path.Combine(output,"errors.txt"),results.Where(r=>r.StartsWith("FAIL")));}}
    void Restore(){if(existed==null)return;for(int i=0;i<prefKeys.Length;i++){if(!existed[i])PlayerPrefs.DeleteKey(prefKeys[i]);else if(i==5)PlayerPrefs.SetFloat(prefKeys[i],volume);else PlayerPrefs.SetInt(prefKeys[i],ints[i]);}if(progressExisted)PlayerPrefs.SetString(Aterna.Arama.AramaProgress.SaveKey,progressRaw);else PlayerPrefs.DeleteKey(Aterna.Arama.AramaProgress.SaveKey);PlayerPrefs.Save();Aterna.Arama.AramaProgress.Reload();existed=null;}
    void OnDestroy(){Restore();Application.logMessageReceived-=Log;}
    void OnApplicationQuit(){Restore();}
}
#endif
