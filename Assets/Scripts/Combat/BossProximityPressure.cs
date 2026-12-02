using System.Collections;
using UnityEngine;
// Staying inside a boss for an entire turn is dangerous; entering melee briefly is safe.
public sealed class BossProximityPressure:MonoBehaviour
{
    public float closeDistance=1.5f,repeatHealthFraction;
    PlayerController player;Health hp;BossArenaSeal arena;float linger,next;int offences;bool busy;GameObject pendingWarning;
    void CancelPending(bool refund){if(busy&&refund)offences=Mathf.Max(0,offences-1);StopAllCoroutines();busy=false;if(pendingWarning)Destroy(pendingWarning);pendingWarning=null;}
    void Start(){player=FindObjectOfType<PlayerController>();hp=GetComponent<Health>();arena=GetComponent<BossArenaSeal>();}
    void Update()
    {
        if(Time.timeScale<=0)return;
        if(!player||!hp||hp.IsDead||!arena||!arena.Locked){linger=0;offences=0;next=0;if(busy)CancelPending(false);return;}
        var finale=GetComponent<FinalEncounter>();var clock=GetComponent<ClockBoss>();
        if(finale&&(finale.RequiresSafeLane||finale.ChangingPhase)||clock&&(clock.State=="Windup"||clock.State=="Strike")&&clock.CurrentMove==3){linger=0;if(busy)CancelPending(true);return;}
        bool close=Mathf.Abs(player.transform.position.x-transform.position.x)<closeDistance&&player.transform.position.y>arena.floor&&player.transform.position.y<arena.floor+6;
        linger=close?linger+Time.deltaTime:0;
        if(linger>1.1f&&!busy&&Time.time>=next)StartCoroutine(Repel());
    }
    IEnumerator Repel()
    {
        busy=true;linger=0;next=Time.time+3;offences++;
        var warning=new GameObject("Close-range reprisal warning");pendingWarning=warning;warning.transform.position=new Vector3(transform.position.x,arena.floor);warning.AddComponent<Aterna.Arama.AramaBossTelegraph>().Setup(5.5f,.7f,false);
        yield return new WaitForSeconds(.7f);
        if(hp&&!hp.IsDead&&arena&&arena.Locked&&player&&!player.IsControlLocked&&Mathf.Abs(player.transform.position.x-transform.position.x)<3&&player.transform.position.y<arena.floor+3)
        {
            float side=Mathf.Sign(player.transform.position.x-transform.position.x);if(side==0)side=1;
            if(player.GetComponent<Health>().TryTakeDamageFrom(offences==1?1:Mathf.Max(2,player.GetComponent<Health>().MaxHealth*repeatHealthFraction),transform.position))player.ApplyBossKnockback(new Vector2(side*11,7),.3f);
        }
        busy=false;
    }
    void OnDisable(){CancelPending(false);}
}
