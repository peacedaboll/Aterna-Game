#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
public sealed class AternaQuitChecks:MonoBehaviour
{
    public string sceneName="Arama";
    string path;
    bool progressHas,snapshot,restored;string progressRaw;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Launch()
    {
        var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-aternaQuitQA");
        if(index>=0&&index+1<args.Length)new GameObject("Quit button check").AddComponent<AternaQuitChecks>().sceneName=args[index+1];
    }
    IEnumerator Start()
    {
        DontDestroyOnLoad(gameObject);Application.runInBackground=true;
        progressHas=PlayerPrefs.HasKey(Aterna.Arama.AramaProgress.SaveKey);progressRaw=PlayerPrefs.GetString(Aterna.Arama.AramaProgress.SaveKey);snapshot=true;
        path=Path.GetFullPath("docs/art/full-review/quit-"+(Application.isEditor?"editor-":"windows-")+sceneName+".txt");Directory.CreateDirectory(Path.GetDirectoryName(path));
        yield return SceneManager.LoadSceneAsync(sceneName);yield return null;
        if(sceneName!="Menu")FindObjectOfType<PauseMenuController>().PauseGame();
        var name=sceneName=="Menu"?"ExitButton":"QuitButton";var button=FindObjectsOfType<Button>(true).Single(b=>b.name==name);
        if(!button.gameObject.activeInHierarchy||!button.interactable||button.onClick.GetPersistentEventCount()==0){File.WriteAllText(path,"FAIL quit button unavailable");yield break;}
        File.WriteAllText(path,"CALLING actual "+sceneName+"/"+name);
        Application.quitting+=OnQuit;
        button.onClick.Invoke();
        yield return new WaitForSecondsRealtime(3);
        File.WriteAllText(path,"FAIL button did not close player");Application.quitting-=OnQuit;
#if !UNITY_EDITOR
        Application.Quit(1);
#endif
    }
    void Restore(){if(!snapshot||restored)return;restored=true;if(progressHas)PlayerPrefs.SetString(Aterna.Arama.AramaProgress.SaveKey,progressRaw);else PlayerPrefs.DeleteKey(Aterna.Arama.AramaProgress.SaveKey);PlayerPrefs.Save();Aterna.Arama.AramaProgress.Reload();}
    void OnQuit(){Restore();File.WriteAllText(path,"PASS actual "+sceneName+" quit button "+(Application.isEditor?"stops Play Mode":"closes player"));}
    void OnDestroy(){Restore();Application.quitting-=OnQuit;}
}
#endif
