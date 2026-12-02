#if UNITY_STANDALONE_WIN && DEVELOPMENT_BUILD && !UNITY_EDITOR
using System;
using System.IO;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using Aterna.Arama;
using Aterna.Batava;

// Enabled only by an explicit argument in a development player with a separate product identity.
public sealed class EndingStandaloneSmoke1202:MonoBehaviour
{
    string folder;FinalEnding ending;bool subscribed,sawCredits,sawTitle,sawThreat;float creditsAt;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Boot(){if(Environment.GetCommandLineArgs().Contains("-aterna-ending-smoke"))new GameObject("Ending standalone smoke").AddComponent<EndingStandaloneSmoke1202>();}
    IEnumerator Start()
    {
        if(Application.companyName!="AternaQA"||Application.productName!="EndingSmoke20261202"){Application.Quit(2);yield break;}
        DontDestroyOnLoad(gameObject);Application.runInBackground=true;Application.targetFrameRate=60;folder=Path.GetFullPath(Path.Combine(Application.dataPath,"..","smoke"));Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder,"started.txt"),Application.companyName+" / "+Application.productName);Application.quitting+=Quitting;
        yield return null;CampaignSaveJournal.OverridePath=Path.Combine(folder,"recovery.json");CampaignReset.ClearProgress();CharacterSelection.SelectWanderer();GameSettings.PreviewLanguage(GameLanguage.Russian);
        PlayerPrefs.SetString(AramaProgress.SaveKey,JsonUtility.ToJson(new AramaProgress.Data{completed=true,finalBossDefeated=true}));AramaProgress.Reload();BatavaProgress.Current.completed=true;BatavaProgress.Current.vesperDefeated=true;BatavaProgress.Current.vesperKilled=true;BatavaProgress.Save();ClockProgress.City.completed=true;ClockProgress.Save();ClockProgress.Finale.bossDefeated=true;ClockProgress.SaveFinal();yield return SceneManager.LoadSceneAsync("ZeroHour");
    }
    void Update()
    {
        if(folder==null)return;if(!ending)ending=FindObjectOfType<FinalEnding>();if(!ending)return;
        if(!subscribed){subscribed=true;ending.DialogueShown+=(speaker,line)=>{if(ending.PostCredits){File.AppendAllText(Path.Combine(folder,"dialogue.txt"),speaker+": "+line+"\n");if(line.Contains("Ты за это заплатишь"))sawThreat=true;}};}
        if(!ending.Credits)ending.Advance();
        if(ending.Credits&&!sawCredits){sawCredits=true;creditsAt=Time.realtimeSinceStartup;}
        if(ending.Credits&&!ending.CreditsFinished)ending.Advance();
        if(ending.TitleVisible&&!sawTitle){sawTitle=true;var card=GameObject.Find("Aterna continuation title");File.WriteAllText(Path.Combine(folder,"title.txt"),card.GetComponentInChildren<TMPro.TMP_Text>().text+"\ncreditsSeconds="+(Time.realtimeSinceStartup-creditsAt));}
    }
    void Quitting(){File.WriteAllText(Path.Combine(folder,"quit.txt"),"QUIT EVENT\nroute="+(ending?ending.Route.ToString():"destroyed")+"\ncredits="+sawCredits+"\ntitle="+sawTitle+"\nthreat="+sawThreat+"\nelapsedAfterCreditsStart="+(Time.realtimeSinceStartup-creditsAt));}
}
#endif
