using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Editor-only reproducible UI checks. Commands are local files, never included in a player.
[InitializeOnLoad]
public static class AternaUIReview
{
    const string Dir="Temp/UIIntegration/";
    static double captureAt;
    static string captureName;
    static AternaUIReview() { EditorApplication.update+=Tick; GameSettings.DisplayApplied+=ApplySize; EditorApplication.playModeStateChanged+=State; }
    static void State(PlayModeStateChange state)
    {
        Directory.CreateDirectory(Dir);File.WriteAllText(Dir+"play-state.txt",state.ToString());
        if(state==PlayModeStateChange.ExitingPlayMode && SessionState.GetBool("Aterna.UI.QA.Prefs",false)) { RestorePrefs();SessionState.SetBool("Aterna.UI.QA.Prefs",false); }
    }
    static void ApplySize(Vector2Int size,bool windowed)
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) SetSize(size.x,size.y);
    }
    static void SetSize(int width,int height)
    {
        var asm=typeof(Editor).Assembly; var sizesType=asm.GetType("UnityEditor.GameViewSizes");
        var singleton=typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
        var sizes=singleton.GetProperty("instance",BindingFlags.Public|BindingFlags.Static|BindingFlags.FlattenHierarchy).GetValue(null);
        var group=sizesType.GetMethod("GetGroup").Invoke(sizes,new object[]{GameViewSizeGroupType.Standalone});
        var gt=group.GetType();int count=(int)gt.GetMethod("GetBuiltinCount").Invoke(group,null)+(int)gt.GetMethod("GetCustomCount").Invoke(group,null);int index=-1;
        for(int i=0;i<count;i++) {var value=gt.GetMethod("GetGameViewSize").Invoke(group,new object[]{i});if((int)value.GetType().GetProperty("width").GetValue(value)==width && (int)value.GetType().GetProperty("height").GetValue(value)==height){index=i;break;}}
        if(index<0)
        {
            var type=asm.GetType("UnityEditor.GameViewSize");var kind=asm.GetType("UnityEditor.GameViewSizeType");
            var value=Activator.CreateInstance(type,new object[]{Enum.Parse(kind,"FixedResolution"),width,height,"Aterna "+width+"x"+height});gt.GetMethod("AddCustomSize").Invoke(group,new[]{value});index=count;
        }
        var window=EditorWindow.GetWindow(asm.GetType("UnityEditor.GameView"));var prop=window.GetType().GetProperty("selectedSizeIndex",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);prop.SetValue(window,index);window.Repaint();
    }
    static void Tick()
    {
        if(EditorApplication.isCompiling || EditorApplication.isUpdating)return;
        if(EditorApplication.isPlaying && UnityEngine.Object.FindObjectOfType<AternaResponsiveChecks>())EditorApplication.QueuePlayerLoopUpdate();
        if(EditorApplication.isPlaying && (UnityEngine.Object.FindObjectOfType<Aterna.Audio.AternaAudioChecks>() || UnityEngine.Object.FindObjectOfType<AternaConfirmationChecks>() || UnityEngine.Object.FindObjectOfType<AternaNavigationChecks>() || UnityEngine.Object.FindObjectOfType<AternaRevisionChecks>() || UnityEngine.Object.FindObjectOfType<AramaExitInputProbe>())) EditorApplication.QueuePlayerLoopUpdate();
        if(captureName!=null && EditorApplication.timeSinceStartup>captureAt)
        {
            string name=captureName;captureName=null;
            ScreenCapture.CaptureScreenshot(Dir+name+".png");Report(name);File.WriteAllText(Dir+"review.result","PASS "+name);
        }
        if(!File.Exists(Dir+"review.request"))return;
        string cmd=File.ReadAllText(Dir+"review.request").Trim();File.Delete(Dir+"review.request");
        try
        {
            var args=cmd.Split(' ');
            switch(args[0])
            {
                case "play": EditorApplication.isPlaying=true;break;
                case "refresh": AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);break;
                case "stop": EditorApplication.isPlaying=false;break;
                case "button": Find(args[1]).GetComponent<Button>().onClick.Invoke();break;
                case "pause-settings": UnityEngine.Object.FindObjectOfType<PauseMenuController>(true).OpenSettings();break;
                case "prefs": SnapshotPrefs();break;
                case "settings": UnityEngine.Object.FindObjectOfType<SettingsMenuController>(true).OpenSettings();break;
                case "language": GameSettings.PreviewLanguage((GameLanguage)int.Parse(args[1])); var ld=UnityEngine.Object.FindObjectsOfType<TMP_Dropdown>(true).FirstOrDefault(d=>d.name=="LaguageDropdown");if(ld)ld.value=int.Parse(args[1]);break;
                case "size": SetSize(int.Parse(args[1]),int.Parse(args[2]));break;
                case "capture": captureName=args[1];captureAt=EditorApplication.timeSinceStartup+1;return;
                case "scene": SceneManager.LoadScene(args[1]);break;
                case "pause": UnityEngine.Object.FindObjectOfType<PauseMenuController>(true).PauseGame();break;
                case "gameover": Find("GameOverPanel").GetComponent<GameOverMenu>().ShowMenu();break;
                case "exit": UnityEngine.Object.FindObjectOfType<PauseMenuController>(true).OpenExitConfirmation();break;
                case "tab": UnityEngine.Object.FindObjectOfType<PauseMenuController>(true).ResumeGame();Find("PlayerPanel").SetActive(true);Time.timeScale=0;break;
                case "back": UnityEngine.Object.FindObjectOfType<SettingsMenuController>(true).ExitSettings();break;
                case "save": UnityEngine.Object.FindObjectOfType<SettingsMenuController>(true).ConfirmApplyAndExit();break;
                case "discard": UnityEngine.Object.FindObjectOfType<SettingsMenuController>(true).DiscardAndExit();break;
                case "volume": Find("AudioSlider").GetComponent<Slider>().value=float.Parse(args[1],System.Globalization.CultureInfo.InvariantCulture);break;
                case "resolution": Find("ResolutionDropdown").GetComponent<TMP_Dropdown>().value=int.Parse(args[1]);Find("WindowToggle").GetComponent<Toggle>().isOn=true;break;
                case "dropdown": Find(args[1]).GetComponent<TMP_Dropdown>().Show();break;
                case "hide-dropdown": foreach(var d in UnityEngine.Object.FindObjectsOfType<TMP_Dropdown>())d.Hide();break;
                case "build": Build();break;
            }
            File.WriteAllText(Dir+"review.result","PASS "+cmd);
        }
        catch(Exception e){File.WriteAllText(Dir+"review.result",e.ToString());Debug.LogException(e);}
    }
    static GameObject Find(string name)=>UnityEngine.Object.FindObjectsOfType<Transform>(true).First(t=>t.name==name).gameObject;
    static void Report(string name)
    {
        Canvas.ForceUpdateCanvases();var lines=new List<string>{"Scene="+SceneManager.GetActiveScene().name,"Screen="+Screen.width+"x"+Screen.height,"Language="+GameSettings.RuntimeLanguage,"Volume="+AudioListener.volume,"SavedLanguage="+GameSettings.Current.language};
        foreach(var text in UnityEngine.Object.FindObjectsOfType<TMP_Text>())
        {
            if(!text.gameObject.activeInHierarchy || !text.GetComponentInParent<Canvas>())continue;
            text.ForceMeshUpdate();lines.Add(text.name+" | overflow="+text.isTextOverflowing+" | "+text.text.Replace('\n','/'));
            var corners=new Vector3[4];text.rectTransform.GetWorldCorners(corners);if(corners.Any(c=>c.x<-.5f||c.y<-.5f||c.x>Screen.width+.5f||c.y>Screen.height+.5f))lines.Add("OUTSIDE "+text.name);
        }
        File.WriteAllLines(Dir+name+".txt",lines);
    }
    static readonly string[] Keys={"Settings.Resolution","Settings.ResolutionWidth","Settings.ResolutionHeight","Settings.Windowed","Settings.Language","Settings.Volume"};
    [Serializable] class Prefs { public bool[] has; public int[] ints;public float volume; }
    static void SnapshotPrefs() { SessionState.SetBool("Aterna.UI.QA.Prefs",true);var p=new Prefs{has=Keys.Select(PlayerPrefs.HasKey).ToArray(),ints=Keys.Select(k=>PlayerPrefs.GetInt(k)).ToArray(),volume=PlayerPrefs.GetFloat("Settings.Volume",1)};File.WriteAllText(Dir+"prefs.json",JsonUtility.ToJson(p)); }
    static void RestorePrefs() { if(!File.Exists(Dir+"prefs.json"))return;var p=JsonUtility.FromJson<Prefs>(File.ReadAllText(Dir+"prefs.json"));for(int i=0;i<Keys.Length;i++) {if(!p.has[i])PlayerPrefs.DeleteKey(Keys[i]);else if(i==5)PlayerPrefs.SetFloat(Keys[i],p.volume);else PlayerPrefs.SetInt(Keys[i],p.ints[i]);}PlayerPrefs.Save(); }
    static void Build()
    {
        if(EditorApplication.isPlaying)throw new Exception("Stop Play Mode before building.");
        Directory.CreateDirectory(Dir+"Build");var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray(),locationPathName=Dir+"Build/AternaUI.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development});
        File.WriteAllText(Dir+"build.result",result.summary.result+" errors="+result.summary.totalErrors);
    }
}
