#if DEVELOPMENT_BUILD && !UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Opt-in development-player smoke check. Never runs in normal gameplay or release builds.
public sealed class AternaUIBuildReview : MonoBehaviour
{
    private string output;
    private readonly List<string> results=new List<string>();
    private readonly string[] keys={"Settings.Resolution","Settings.ResolutionWidth","Settings.ResolutionHeight","Settings.Windowed","Settings.Language","Settings.Volume"};
    private bool[] existed;private int[] integers;private float volume;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Launch()
    {
        var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-aterna-ui-review");
        if(index<0 || index+1>=args.Length)return;
        var go=new GameObject("UI development review");DontDestroyOnLoad(go);go.AddComponent<AternaUIBuildReview>().output=args[index+1];
    }
    private IEnumerator Start()
    {
        Directory.CreateDirectory(output);existed=keys.Select(PlayerPrefs.HasKey).ToArray();integers=keys.Select(k=>PlayerPrefs.GetInt(k)).ToArray();volume=PlayerPrefs.GetFloat("Settings.Volume",1);
        Application.logMessageReceived+=Log;
        yield return null;
        foreach(var language in new[]{GameLanguage.Russian,GameLanguage.English})
        {
            foreach(var resolution in new[]{new Vector2Int(1280,720),new Vector2Int(1024,768),new Vector2Int(1920,1080)})
            {
                yield return SceneManager.LoadSceneAsync("Menu");
                var data=GameSettings.Current;
                for(int i=0;i<GameSettings.ResolutionCount;i++)if(GameSettings.GetResolution(i)==resolution)data.resolutionIndex=i;
                data.windowed=true;data.language=language;data.volume=.37f;GameSettings.SaveAndApply(data);
                yield return new WaitForSecondsRealtime(.7f);
                Check(Screen.width==resolution.x && Screen.height==resolution.y,"actual resolution "+resolution+" got "+Screen.width+"x"+Screen.height);
                var controller=FindObjectOfType<SettingsMenuController>(true);controller.OpenSettings();
                yield return Capture("Settings-"+language+"-"+resolution.x+"x"+resolution.y);
                Find("LaguageDropdown").GetComponent<TMP_Dropdown>().value=language==GameLanguage.Russian?1:0;
                controller.ExitSettings();yield return Capture("Confirm-"+language+"-"+resolution.x+"x"+resolution.y);
                controller.DiscardAndExit();Check(GameSettings.RuntimeLanguage==language,"discard language rollback");
            }
            foreach(string scene in new[]{"Traning","Arama"})
            {
              foreach(var viewport in new[]{new Vector2Int(1024,768),new Vector2Int(1920,1080)})
              {
                yield return SceneManager.LoadSceneAsync(scene);yield return null;
                Screen.SetResolution(viewport.x,viewport.y,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.5f);
                string label=scene+"-"+viewport.x+"x"+viewport.y;
                var pause=FindObjectOfType<PauseMenuController>();Check(pause!=null,scene+" controller");
                pause.PauseGame();yield return Capture(label+"-Pause-"+language);
                pause.OpenExitConfirmation();yield return Capture(label+"-Exit-"+language);
                pause.CancelExitConfirmation();pause.ResumeGame();
                Find("PlayerPanel").SetActive(true);Time.timeScale=0;yield return Capture(label+"-Tab-"+language);
                Check(Find("PlayerPanel").activeInHierarchy,scene+" tab active");
                pause.PauseGame();pause.OpenExitConfirmation();pause.ConfirmExitToMainMenu();yield return null;
                Check(SceneManager.GetActiveScene().name=="Menu",scene+" return to Menu");
              }
            }
        }
        yield return SceneManager.LoadSceneAsync("Menu");
        var full=GameSettings.Current;full.windowed=false;GameSettings.SaveAndApply(full);
        yield return new WaitForSecondsRealtime(.7f);
        Check(Screen.fullScreen && Screen.fullScreenMode==FullScreenMode.FullScreenWindow,"borderless fullscreen applied");
        FindObjectOfType<SettingsMenuController>(true).OpenSettings();yield return Capture("Settings-Fullscreen-English");
        full.windowed=true;GameSettings.SaveAndApply(full);yield return new WaitForSecondsRealtime(.4f);
        Check(!Screen.fullScreen,"returned to windowed mode");
        Restore();File.WriteAllLines(Path.Combine(output,"results.txt"),results);Application.Quit(results.Any(r=>r.StartsWith("FAIL"))?1:0);
    }
    private GameObject Find(string name)=>FindObjectsOfType<Transform>(true).First(t=>t.name==name).gameObject;
    private IEnumerator Capture(string name)
    {
        yield return new WaitForSecondsRealtime(.15f);yield return new WaitForEndOfFrame();
        Canvas.ForceUpdateCanvases();
        foreach(var t in FindObjectsOfType<TMP_Text>())
        {
            var c=t.GetComponentInParent<Canvas>();if(!c || !(c.name=="CanvasMenu"||c.name=="PauseCanvas"||c.name=="TabCanvasPlayer"))continue;
            t.ForceMeshUpdate();Check(!t.isTextOverflowing,name+" text fits "+t.name);
            var corners=new Vector3[4];t.rectTransform.GetWorldCorners(corners);Check(corners.All(p=>p.x>=-1&&p.y>=-1&&p.x<=Screen.width+1&&p.y<=Screen.height+1),name+" bounds "+t.name);
            Check(t.font.HasCharacters(t.text,out uint[] missing,true),name+" glyphs "+t.name);
        }
        ScreenCapture.CaptureScreenshot(Path.Combine(output,name+".png"));yield return null;
    }
    private void Check(bool passed,string message){results.Add((passed?"PASS ":"FAIL ")+message);}
    private void Log(string condition,string stack,LogType type){if(type==LogType.Exception||type==LogType.Error)results.Add("FAIL runtime "+condition);}
    private void Restore(){if(existed==null)return;for(int i=0;i<keys.Length;i++){if(!existed[i])PlayerPrefs.DeleteKey(keys[i]);else if(i==5)PlayerPrefs.SetFloat(keys[i],volume);else PlayerPrefs.SetInt(keys[i],integers[i]);}PlayerPrefs.Save();existed=null;}
    private void OnApplicationQuit(){Restore();}
}
#endif
