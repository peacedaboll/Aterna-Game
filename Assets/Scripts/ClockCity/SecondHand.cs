using UnityEngine;
using UnityEngine.SceneManagement;
using Aterna.Arama;
public sealed class SecondHand:MonoBehaviour
{
    public float Remaining=>Mathf.Max(0,next-Time.time);float next;int parries;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void Boot(){SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded;}
    static void Loaded(Scene s,LoadSceneMode m){var p=GameObject.FindGameObjectWithTag("Player");if(p&&!p.GetComponent<SecondHand>())p.AddComponent<SecondHand>();}
    void Update(){var guard=GetComponent<PlayerDefence>();if(guard&&guard.Parries>parries){if(!VesperPlayer.Selected&&AramaProgress.Has("city.retrograde"))next=0;parries=guard.Parries;}if(Input.GetKeyDown(KeyCode.G))TryUse();}
    public bool TryUse()
    {
        var hp=GetComponent<Health>();var control=GetComponent<PlayerController>();var abilities=GetComponent<PlayerAbilities>();
        if(VesperPlayer.Selected||!AramaProgress.Has("city.dial-pulse")||Time.timeScale<=0||!hp||hp.IsDead||control.IsControlLocked||control.HasForcedMotion||abilities.IsBusy||GetComponent<PlayerCombat>().HasAttackPose||Remaining>0||AramaSanctuaryZone.Contains(transform.position)||!abilities.TrySpendFocus(1))return false;
        Aterna.Audio.AternaAudio.Play(Aterna.Audio.SoundCue.Upgrade);next=Time.time+(AramaProgress.Has("city.counterweight-cache")?7:8);float duration=1.6f+(AramaProgress.Has("city.hourglass")?.6f:0);
        foreach(var lift in FindObjectsOfType<ClockLift>())if(Vector2.Distance(lift.transform.position,transform.position)<8)lift.FrozenUntil=Time.time+duration;
        foreach(var h in FindObjectsOfType<ClockHazard>())if(Vector2.Distance(h.transform.position,transform.position)<8)h.FrozenUntil=Time.time+duration;
        foreach(var shot in FindObjectsOfType<ClockShot>())if(Vector2.Distance(shot.transform.position,transform.position)<8)shot.FrozenUntil=Time.time+duration;
        foreach(var e in FindObjectsOfType<ClockEnemy>())if(Vector2.Distance(e.transform.position,transform.position)<6)e.FrozenUntil=Time.time+duration;
        foreach(var finalBoss in FindObjectsOfType<FinalEncounter>())if(Vector2.Distance(finalBoss.transform.position,transform.position)<6)finalBoss.Interrupt();
        foreach(var b in FindObjectsOfType<ClockBoss>())if(Vector2.Distance(b.transform.position,transform.position)<6)b.Interrupt();
        BriarBurst.Spawn(transform.position,Vector2.up,14,new Color(1,.8f,.35f));return true;
    }
}
