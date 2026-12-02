#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;

// Explicitly armed QA runner; no normal-game execution, absent from release builds.
public sealed class AternaSharedSettingsChecks : MonoBehaviour
{
    private string output, quitScene, persistenceMode;
    private readonly List<string> results = new List<string>();
    private readonly string[] keys = {"Settings.Resolution","Settings.ResolutionWidth","Settings.ResolutionHeight","Settings.Windowed","Settings.Language","Settings.Volume"};
    [Serializable] private class Prefs { public bool[] has; public int[] ints; public float volume; }
    private Prefs prefs;
    private bool expectingQuit;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Launch()
    {
        string path = null, scene = null, persistence = null;
        var args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, "-aterna-shared-checks");
        if (index >= 0 && index + 1 < args.Length) path = args[index + 1];
        index = Array.IndexOf(args, "-aterna-shared-quit");
        if(index >= 0 && index + 2 < args.Length) { path=args[index+1];scene=args[index+2]; }
        index=Array.IndexOf(args,"-aterna-shared-persist");
        if(index>=0 && index+2<args.Length){path=args[index+1];persistence=args[index+2];}
#if UNITY_EDITOR
        const string request="Temp/UIIntegration/shared-checks.request";
        if(File.Exists(request))
        {
            var command=File.ReadAllText(request).Trim().Split('|');path=command[0];
            if(command.Length>1)scene=command[1];
            File.Delete(request);
        }
#endif
        if(string.IsNullOrEmpty(path)) return;
        var go=new GameObject("Shared settings checks");DontDestroyOnLoad(go);
        var runner=go.AddComponent<AternaSharedSettingsChecks>();runner.output=path;runner.quitScene=scene;runner.persistenceMode=persistence;
    }
    private IEnumerator Start()
    {
        Directory.CreateDirectory(output);
        if(persistenceMode!=null)
        {
            string backup=Path.Combine(output,"persist-original.json");
            yield return SceneManager.LoadSceneAsync("Menu");yield return null;
            Click("SettingsButton");
            if(persistenceMode=="write")
            {
                prefs=new Prefs {has=keys.Select(PlayerPrefs.HasKey).ToArray(),ints=keys.Select(k=>PlayerPrefs.GetInt(k)).ToArray(),volume=PlayerPrefs.GetFloat("Settings.Volume",1)};
                File.WriteAllText(backup,JsonUtility.ToJson(prefs));
                yield return SetControls(GameLanguage.English,.53f,new Vector2Int(1280,720));
                Click("ExitSettings");prefs=null;
            }
            else
            {
                prefs=JsonUtility.FromJson<Prefs>(File.ReadAllText(backup));
                CheckControls("fresh process restores settings",GameLanguage.English,.53f,new Vector2Int(1280,720));
                Restore();
            }
            File.WriteAllLines(Path.Combine(output,"persist-"+persistenceMode+".txt"),results);
            Application.Quit(results.Any(r=>r.StartsWith("FAIL"))?1:0);yield break;
        }
        if(quitScene!=null)
        {
            yield return SceneManager.LoadSceneAsync(quitScene);yield return null;
            if(quitScene!="Menu") { FindObjectOfType<PauseMenuController>().PauseGame();yield return null; }
            File.WriteAllText(Path.Combine(output,"quit-"+quitScene+".txt"),"ARMED");
            expectingQuit=true;Click(quitScene=="Menu"?"ExitButton":"QuitButton");
            yield return new WaitForSecondsRealtime(2);
            expectingQuit=false;File.WriteAllText(Path.Combine(output,"quit-"+quitScene+".txt"),"FAIL: button did not close player");Application.Quit(1);yield break;
        }
        prefs=new Prefs {has=keys.Select(PlayerPrefs.HasKey).ToArray(),ints=keys.Select(k=>PlayerPrefs.GetInt(k)).ToArray(),volume=PlayerPrefs.GetFloat("Settings.Volume",1)};
        File.WriteAllText(Path.Combine(output,"original-prefs.json"),JsonUtility.ToJson(prefs));
        Application.logMessageReceived+=Log;
        yield return SceneManager.LoadSceneAsync("Menu");yield return null;
        Click("SettingsButton");
        yield return SetControls(GameLanguage.English,.31f,new Vector2Int(1280,720));
        CheckControls("Menu immediate",GameLanguage.English,.31f,new Vector2Int(1280,720));
        Click("ExitSettings");Check(!Find("SettingsMenu").activeSelf,"Menu Back closes immediately without confirmation");
        foreach(var language in new[]{GameLanguage.Russian,GameLanguage.English})
        foreach(var resolution in new[]{new Vector2Int(1024,768),new Vector2Int(1920,1080)})
        foreach(var scene in new[]{"Traning","Arama"})
        {
            var expected=GameSettings.Current;
            yield return SceneManager.LoadSceneAsync(scene);yield return null;
            var pause=FindObjectOfType<PauseMenuController>();pause.PauseGame();yield return null;
            Click("SettingsButton");Check(Find("SettingsMenu").activeInHierarchy,scene+" Settings button opens panel");
            CheckControls(scene+" inherits previous scene",expected.language,expected.volume,GameSettings.GetResolution(expected.resolutionIndex));
            yield return SetControls(language,language==GameLanguage.Russian?.42f:.68f,resolution);
            CheckControls(scene+" immediate",language,language==GameLanguage.Russian?.42f:.68f,resolution);
            string label=scene+"-"+language+"-"+resolution.x+"x"+resolution.y;
            yield return Capture(label+"-Settings");
            var dropdown=Find("ResolutionDropdown").GetComponent<TMP_Dropdown>();dropdown.Show();yield return new WaitForSecondsRealtime(.2f);
            Check(Find("SettingsMenu").activeInHierarchy,label+" dropdown retains settings");dropdown.Hide();yield return new WaitForSecondsRealtime(.2f);
            Click("ExitSettings");Check(Time.timeScale==0 && pause.IsPaused && Find("PauseMenuPanel").activeInHierarchy,label+" Back returns to paused game");
            yield return Capture(label+"-Pause");Click("ResumeButton");Check(!pause.IsPaused && Time.timeScale==1,label+" Resume");
            pause.PauseGame();Click("SettingsButton");CheckControls(label+" reopening",language,language==GameLanguage.Russian?.42f:.68f,resolution);Click("ExitSettings");
            Click("MainMenuButton");Check(Find("ConfirmExitPanel").activeSelf,label+" exit confirmation");
            yield return Capture(label+"-Exit");Click("NoButton");Check(Find("PauseMenuPanel").activeSelf && pause.IsPaused,label+" cancel exit");
            Click("MainMenuButton");Click("YesButton");yield return null;
            Check(SceneManager.GetActiveScene().name=="Menu" && Time.timeScale==1,label+" Yes returns to Menu");
            Click("SettingsButton");CheckControls(label+" persists to Menu",language,language==GameLanguage.Russian?.42f:.68f,resolution);Click("ExitSettings");
        }
        Click("SettingsButton");var toggle=Find("WindowToggle").GetComponent<Toggle>();toggle.isOn=false;yield return new WaitForSecondsRealtime(.7f);
        Check(Application.isEditor ? !GameSettings.Current.windowed : Screen.fullScreenMode==FullScreenMode.FullScreenWindow,"fullscreen toggle applies immediately");toggle.isOn=true;yield return new WaitForSecondsRealtime(.6f);Check(Application.isEditor ? GameSettings.Current.windowed : !Screen.fullScreen,"windowed toggle applies immediately");Click("ExitSettings");
        Click("StartButton");yield return null;Check(SceneManager.GetActiveScene().name=="ChoiseCharacter","Menu New Game button");
        Restore();File.WriteAllLines(Path.Combine(output,"results.txt"),results);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying=false;
#else
        Application.Quit(results.Any(r=>r.StartsWith("FAIL"))?1:0);
#endif
    }
    private IEnumerator SetControls(GameLanguage language,float volume,Vector2Int resolution)
    {
        Find("WindowToggle").GetComponent<Toggle>().isOn=true;
        int index=Enumerable.Range(0,GameSettings.ResolutionCount).First(i=>GameSettings.GetResolution(i)==resolution);
        Find("ResolutionDropdown").GetComponent<TMP_Dropdown>().value=index;
        Find("AudioSlider").GetComponent<Slider>().value=volume;
        Find("LaguageDropdown").GetComponent<TMP_Dropdown>().value=(int)language;
        yield return new WaitForSecondsRealtime(.65f);
    }
    private void CheckControls(string context,GameLanguage language,float volume,Vector2Int resolution)
    {
        var settings=GameSettings.Current;
        var toggle=Find("WindowToggle").GetComponent<Toggle>();
        Check(toggle.isOn==settings.windowed,context+" window toggle matches saved mode");
        Check(!toggle.isOn || toggle.graphic.canvasRenderer.GetAlpha()>.9f,context+" window checkmark visible");
        Check(settings.language==language && Find("LaguageDropdown").GetComponent<TMP_Dropdown>().value==(int)language,context+" language");
        Check(Mathf.Abs(settings.volume-volume)<.001f && Mathf.Abs(AudioListener.volume-volume)<.001f && Mathf.Abs(Find("AudioSlider").GetComponent<Slider>().value-volume)<.001f,context+" volume");
        Check(GameSettings.GetResolution(Find("ResolutionDropdown").GetComponent<TMP_Dropdown>().value)==resolution,context+" dropdown resolution");
        Check(Screen.width==resolution.x && Screen.height==resolution.y,context+" actual resolution "+Screen.width+"x"+Screen.height);
    }
    private static GameObject Find(string name)=>FindObjectsOfType<Transform>(true).First(t=>t.name==name).gameObject;
    private void Click(string name)
    {
        var button=Find(name).GetComponent<Button>();
        Check(button.gameObject.activeInHierarchy && button.interactable,name+" usable");
        Check(button.onClick.GetPersistentEventCount()>0 && button.onClick.GetPersistentTarget(0)!=null,name+" callback assigned");
        button.onClick.Invoke();
    }
    private IEnumerator Capture(string name)
    {
        yield return new WaitForSecondsRealtime(.1f);yield return new WaitForEndOfFrame();Canvas.ForceUpdateCanvases();
        foreach(var text in FindObjectsOfType<TMP_Text>())
        {
            var canvas=text.GetComponentInParent<Canvas>();if(!canvas || !(canvas.name=="PauseCanvas"||canvas.name=="CanvasMenu"))continue;
            text.ForceMeshUpdate();Check(!text.isTextOverflowing,name+" fits "+text.name);
            var corners=new Vector3[4];text.rectTransform.GetWorldCorners(corners);Check(corners.All(c=>c.x>=-1&&c.y>=-1&&c.x<=Screen.width+1&&c.y<=Screen.height+1),name+" bounds "+text.name);
        }
        foreach(var control in FindObjectsOfType<Selectable>())
        {
            var canvas=control.GetComponentInParent<Canvas>();
            if(!canvas || !(canvas.name=="PauseCanvas"||canvas.name=="CanvasMenu") || !control.IsInteractable())continue;
            var rect=control.transform as RectTransform;
            var point=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));
            var hits=new List<RaycastResult>();
            if(EventSystem.current)EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=point},hits);
            Check(hits.Count>0 && hits[0].gameObject.GetComponentInParent<Selectable>()==control,name+" pointer reaches "+control.name);
        }
        ScreenCapture.CaptureScreenshot(Path.Combine(output,name+".png"));yield return null;
    }
    private void Check(bool ok,string message){results.Add((ok?"PASS ":"FAIL ")+message);}
    private void Log(string message,string stack,LogType type){if(type==LogType.Exception||type==LogType.Error){results.Add("FAIL runtime "+message);File.WriteAllLines(Path.Combine(output,"errors.txt"),results.Where(r=>r.StartsWith("FAIL")));}}
    private void Restore()
    {
        if(prefs==null)return;
        for(int i=0;i<keys.Length;i++){if(!prefs.has[i])PlayerPrefs.DeleteKey(keys[i]);else if(i==5)PlayerPrefs.SetFloat(keys[i],prefs.volume);else PlayerPrefs.SetInt(keys[i],prefs.ints[i]);}
        PlayerPrefs.Save();prefs=null;
    }
    private void OnApplicationQuit()
    {
        Restore();
        if(expectingQuit)File.WriteAllText(Path.Combine(output,"quit-"+quitScene+".txt"),"PASS: quit button closed application in "+quitScene);
    }
    private void OnDestroy(){Restore();Application.logMessageReceived-=Log;}
}
#endif
