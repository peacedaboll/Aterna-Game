using System.Linq;
using UnityEngine;
using Aterna.Arama;

public sealed class FinalTrial:MonoBehaviour
{
    public int id,required=3;public float left,right,floor;public GameObject[] waves=new GameObject[0];public ClockLift[] mechanisms=new ClockLift[0];
    public bool Ready{get;private set;}public int Goals{get;private set;}
    readonly System.Collections.Generic.HashSet<int> found=new System.Collections.Generic.HashSet<int>();
    bool started;GameObject player;
    void Start(){player=GameObject.FindGameObjectWithTag("Player");Ready=id<3?ClockProgress.Finale.prepared.Contains(id)||ClockProgress.Finale.trials.Contains(id):ClockProgress.Finale.convergence;foreach(var w in waves)if(w)w.SetActive(false);if(Ready)StopMechanisms();}
    public bool Activate(int goal)
    {
        if(Ready||!found.Add(goal))return false;Goals=found.Count;
        if(Goals>=required&&id!=1){Prepare();}
        return true;
    }
    void Prepare(){Ready=true;StopMechanisms();if(id<3&&!ClockProgress.Finale.prepared.Contains(id)){ClockProgress.Finale.prepared.Add(id);ClockProgress.SaveFinal();}}
    void StopMechanisms(){foreach(var m in mechanisms)if(m)m.FrozenUntil=float.PositiveInfinity;}
    void Update()
    {
        if(!player||player.GetComponent<Health>().IsDead||Time.timeScale<=0)return;
        bool inside=player.transform.position.x>left&&player.transform.position.x<right&&Mathf.Abs(player.transform.position.y-floor)<15;
        if((id==1&&Goals>=required||id==3&&ClockProgress.Finale.trials.Count==3&&inside)&&!started&&!Ready){started=true;foreach(var w in waves)if(w)w.SetActive(true);}
        if(started&&!Ready&&waves.All(w=>!w||w.GetComponent<Health>().IsDead)){Prepare();if(id==3){ClockProgress.Finale.convergence=true;ClockProgress.SaveFinal();AramaProgress.AwardExperience("zero.convergence",35);}}
        if(id<3&&inside&&player.transform.position.y<floor-5&&!player.GetComponent<PlayerController>().IsControlLocked)
        {
            if(DifficultyRules.Combat!=GameDifficulty.Easy){DifficultyRules.Hazard(player.GetComponent<Health>());return;}
            DifficultyRules.Hazard(player.GetComponent<Health>());if(!player.GetComponent<Health>().IsDead)player.GetComponent<AramaTraversal>().ReturnToCheckpoint();
        }
    }
}
