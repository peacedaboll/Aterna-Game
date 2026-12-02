#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Aterna.Arama;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
public sealed class AternaNavigationChecks:MonoBehaviour
{
    List<string> results=new List<string>();bool existed,restored;string original;string dir;GameLanguage language;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Launch()
    {
        bool requested=Environment.GetCommandLineArgs().Contains("-aternaNavigationQA");
#if UNITY_EDITOR
        if(File.Exists("Temp/Briar/navigation.request")){File.Delete("Temp/Briar/navigation.request");requested=true;}
#endif
        if(requested)new GameObject("Navigation checks").AddComponent<AternaNavigationChecks>();
    }
    IEnumerator Start()
    {
        DontDestroyOnLoad(gameObject);Application.runInBackground=true;dir=Path.GetFullPath("docs/art/full-review/"+(Application.isEditor?"editor-navigation":"windows-navigation"));Directory.CreateDirectory(dir);
        existed=PlayerPrefs.HasKey(AramaProgress.SaveKey);original=PlayerPrefs.GetString(AramaProgress.SaveKey);language=GameSettings.RuntimeLanguage;PlayerPrefs.DeleteKey(AramaProgress.SaveKey);AramaProgress.Reload();
        var routine=Run();while(true){object value;try{if(!routine.MoveNext())break;value=routine.Current;}catch(Exception e){results.Add("FAIL "+e);break;}yield return value;}
        Restore();File.WriteAllLines(Path.Combine(dir,"results.txt"),results);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying=false;
#else
        Application.Quit(results.Any(r=>r.StartsWith("FAIL"))?1:0);
#endif
    }
    void Check(bool value,string text){results.Add((value?"PASS ":"FAIL ")+text);}
    static Button Button(string name)=>FindObjectsOfType<Button>(true).Single(b=>b.name==name&&b.gameObject.activeInHierarchy);
    static void Click(Button b){b.onClick.Invoke();}
    IEnumerator Run()
    {
        SceneManager.LoadScene("Menu");yield return null;Click(Button("StartButton"));yield return null;Check(SceneManager.GetActiveScene().name=="ChoiseCharacter","Menu Start opens character selection");
        foreach(var button in FindObjectsOfType<Button>().Where(b=>b.onClick.GetPersistentEventCount()==0))
        {Click(button);yield return null;results.Add((button.interactable?"INCOMPLETE ":"INFO ")+"Character selection / "+button.name+": no assigned action; scene remains "+SceneManager.GetActiveScene().name);}
        ScreenCapture.CaptureScreenshot(Path.Combine(dir,"character-selection.png"));yield return new WaitForEndOfFrame();
        Click(FindObjectsOfType<Button>().Single(b=>b.onClick.GetPersistentEventCount()>0&&b.onClick.GetPersistentMethodName(0)=="PressMainPlayer"));yield return null;Check(SceneManager.GetActiveScene().name=="Traning","Main character button opens Traning");
        foreach(var scene in new[]{"Traning","Arama"})
        {
            SceneManager.LoadScene(scene);yield return null;var pause=FindObjectOfType<PauseMenuController>();pause.PauseGame();Click(Button("ResumeButton"));Check(Time.timeScale==1&&!pause.IsPaused,scene+" Resume button resumes gameplay");
            pause.PauseGame();Click(Button("MainMenuButton"));yield return null;var confirm=FindObjectsOfType<Transform>(true).Single(t=>t.name=="ConfirmExitPanel");Check(confirm.gameObject.activeInHierarchy,scene+" Main Menu opens confirmation");
            Click(confirm.Find("NoButton").GetComponent<Button>());Check(!confirm.gameObject.activeSelf&&Time.timeScale==0,scene+" No returns to pause");
            Click(Button("MainMenuButton"));ScreenCapture.CaptureScreenshot(Path.Combine(dir,scene+"-exit-confirm.png"));yield return new WaitForEndOfFrame();Click(confirm.Find("YesButton").GetComponent<Button>());yield return null;Check(SceneManager.GetActiveScene().name=="Menu"&&Time.timeScale==1,scene+" Yes returns to Menu");
        }
        SceneManager.LoadScene("Map");yield return null;
        foreach(var button in FindObjectsOfType<Button>().Where(b=>b.onClick.GetPersistentEventCount()==0))
        {Click(button);yield return null;results.Add((button.interactable?"INCOMPLETE ":"INFO ")+"Map / "+button.name+": no assigned action; scene remains "+SceneManager.GetActiveScene().name);}
        FindObjectOfType<AramaMap>().GetComponent<Button>().onClick.Invoke();yield return null;Check(SceneManager.GetActiveScene().name=="Load Scene","Arama map button opens loading scene");yield return new WaitForSecondsRealtime(11);
        Check(SceneManager.GetActiveScene().name=="Arama","Loading countdown enters actual Arama");
        var end=FindObjectOfType<AramaEndUI>();end.ShowCompletion();end.secondaryLabel.GetComponentInParent<Button>().onClick.Invoke();yield return null;Check(SceneManager.GetActiveScene().name=="Menu"&&Time.timeScale==1,"Level completion Main Menu button routes correctly");
    }
    void Restore(){if(restored)return;restored=true;if(existed)PlayerPrefs.SetString(AramaProgress.SaveKey,original);else PlayerPrefs.DeleteKey(AramaProgress.SaveKey);PlayerPrefs.Save();AramaProgress.Reload();GameSettings.PreviewLanguage(language);Time.timeScale=1;}
    void OnDestroy(){Restore();}void OnApplicationQuit(){Restore();}
}
#endif
