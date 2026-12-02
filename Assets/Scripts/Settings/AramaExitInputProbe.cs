#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using System.Linq;
using Aterna.Arama;
using UnityEngine;
using UnityEngine.SceneManagement;

// Explicit test setup: position the real player near the real exit, then wait for native E input.
public sealed class AramaExitInputProbe : MonoBehaviour
{
    bool had,restored,ready,first;string raw;int presses;
    string PathName=>Path.GetFullPath("docs/art/arama-review/native-"+(Application.isEditor?"editor":"windows")+".txt");
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Launch()
    {
        bool run=Environment.GetCommandLineArgs().Contains("-aternaExitInput");
#if UNITY_EDITOR
        if(File.Exists("Temp/AramaReview/input.request")){File.Delete("Temp/AramaReview/input.request");run=true;}
#endif
        if(run)new GameObject("Native exit input check").AddComponent<AramaExitInputProbe>();
    }
    IEnumerator Start()
    {
        DontDestroyOnLoad(gameObject);Application.runInBackground=true;
        had=PlayerPrefs.HasKey(AramaProgress.SaveKey);raw=PlayerPrefs.GetString(AramaProgress.SaveKey);PlayerPrefs.DeleteKey(AramaProgress.SaveKey);AramaProgress.Reload();
        SceneManager.LoadScene("Arama");yield return new WaitForSecondsRealtime(.7f);
        var player=GameObject.FindGameObjectWithTag("Player");player.GetComponent<PlayerController>().enabled=false;player.GetComponent<Health>().CanTakeDamage=false;
        AramaProgress.DefeatBoss();var body=player.GetComponent<Rigidbody2D>();body.velocity=Vector2.zero;body.position=new Vector2(249,-3.07f);player.transform.position=body.position;Physics2D.SyncTransforms();
        yield return new WaitForSecondsRealtime(.5f);ready=true;Directory.CreateDirectory(Path.GetDirectoryName(PathName));File.WriteAllText(PathName,"READY: waiting for real E key");
    }
    void LateUpdate()
    {
        if(!ready)return;if(Input.GetKeyDown(KeyCode.E))presses++;
        if(!first&&presses>=1&&SceneManager.GetActiveScene().name=="Arama"&&AramaProgress.Completed&&FindObjectOfType<AramaEndUI>().IsOpen)
        {first=true;File.WriteAllText(PathName,"PASS first real E opens completion panel");ScreenCapture.CaptureScreenshot(System.IO.Path.ChangeExtension(PathName,".png"));}
        if(first&&presses>=2&&SceneManager.GetActiveScene().name=="Map")
        {ready=false;File.AppendAllText(PathName,"\nPASS second real E returns to Map\n");Restore();}
    }
    void Restore(){if(restored)return;restored=true;if(had)PlayerPrefs.SetString(AramaProgress.SaveKey,raw);else PlayerPrefs.DeleteKey(AramaProgress.SaveKey);PlayerPrefs.Save();AramaProgress.Reload();}
    void OnDestroy(){Restore();}void OnApplicationQuit(){Restore();}
}
#endif
