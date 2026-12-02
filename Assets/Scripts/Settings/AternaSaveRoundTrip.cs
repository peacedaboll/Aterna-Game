#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Aterna.Arama;
using UnityEngine;
using UnityEngine.SceneManagement;
public sealed class AternaSaveRoundTrip:MonoBehaviour
{
    [Serializable]public class Backup{public bool has;public string raw;}
    Backup backup;bool read,restored;readonly List<string> lines=new List<string>();
    string Dir=>Path.GetFullPath("docs/art/full-review/");
    string BackupPath=>Path.Combine(Dir,"progress-backup.json");
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Launch(){var args=Environment.GetCommandLineArgs();if(args.Contains("-aternaSaveSeed")||args.Contains("-aternaSaveRead"))new GameObject("Persistent save round-trip").AddComponent<AternaSaveRoundTrip>().read=args.Contains("-aternaSaveRead");}
    IEnumerator Start()
    {
        DontDestroyOnLoad(gameObject);Application.runInBackground=true;Directory.CreateDirectory(Dir);
        if(!read)
        {
            if(File.Exists(BackupPath)){File.WriteAllText(Path.Combine(Dir,"save-seed.txt"),"FAIL unresolved previous backup; refusing to overwrite");Application.Quit(1);yield break;}
            backup=new Backup{has=PlayerPrefs.HasKey(AramaProgress.SaveKey),raw=PlayerPrefs.GetString(AramaProgress.SaveKey)};File.WriteAllText(BackupPath,JsonUtility.ToJson(backup));
            PlayerPrefs.DeleteKey(AramaProgress.SaveKey);AramaProgress.Reload();AramaProgress.Collect(AramaProgress.Hook);AramaProgress.Collect(AramaProgress.HunterCache);AramaProgress.Collect(AramaProgress.Seal);AramaProgress.SetCheckpoint(5);AramaProgress.OpenShortcut();AramaProgress.DefeatBoss();AramaProgress.Complete();
            File.WriteAllText(Path.Combine(Dir,"save-seed.txt"),"PASS saved test progress to disk; next process must read and restore original backup");Application.Quit(0);yield break;
        }
        var routine=Read();while(true){object value;try{if(!routine.MoveNext())break;value=routine.Current;}catch(Exception e){lines.Add("FAIL "+e);break;}yield return value;}
        Restore();File.WriteAllLines(Path.Combine(Dir,"save-read.txt"),lines);Application.Quit(lines.Any(s=>s.StartsWith("FAIL"))?1:0);
    }
    void Check(bool value,string label){lines.Add((value?"PASS ":"FAIL ")+label);}
    IEnumerator Read()
    {
        backup=JsonUtility.FromJson<Backup>(File.ReadAllText(BackupPath));AramaProgress.Reload();
        Check(AramaProgress.ItemCount==3&&AramaProgress.Has(AramaProgress.Hook)&&AramaProgress.Has(AramaProgress.HunterCache)&&AramaProgress.Has(AramaProgress.Seal),"New process reads all collected items");
        Check(AramaProgress.Completed&&AramaProgress.BossDefeated&&AramaProgress.ShortcutOpen&&AramaProgress.Checkpoint==-1,"New process reads completed state without a stale checkpoint");
        SceneManager.LoadScene("Arama");yield return new WaitForSecondsRealtime(.7f);
        var player=GameObject.FindGameObjectWithTag("Player");var eq=player.GetComponent<PlayerEquipment>();
        Check(eq.hasGun&&eq.hasGrappleHook&&Mathf.Abs(player.transform.position.x+9)<.1f,"Completed level restores inventory and starts at entrance");
        Check(player.GetComponent<PlayerCombat>().Damage==40,"New process restores the permanent sword upgrade");
        Check(FindObjectOfType<AramaBoss>().IsDefeated&&!FindObjectOfType<AramaBoss>().IsEngaged,"New process keeps boss defeated");
        Check(FindObjectsOfType<AramaPersistentPickup>(true).All(p=>!p.gameObject.activeSelf),"New process hides previously collected items");
        SceneManager.LoadScene("Map");yield return null;var map=FindObjectOfType<AramaMap>();Check(map.GetComponent<AramaMapStatus>().completedBadge.activeSelf,"New process displays completion on map");map.AramaPress();yield return null;Check(map.completedPanel.activeSelf&&SceneManager.GetActiveScene().name=="Map","New process blocks completed-level re-entry");
    }
    void Restore(){if(!read||restored||backup==null)return;restored=true;if(backup.has)PlayerPrefs.SetString(AramaProgress.SaveKey,backup.raw);else PlayerPrefs.DeleteKey(AramaProgress.SaveKey);PlayerPrefs.Save();AramaProgress.Reload();File.Delete(BackupPath);lines.Add("PASS original user progress restored");}
    void OnDestroy(){Restore();}void OnApplicationQuit(){Restore();}
}
#endif
