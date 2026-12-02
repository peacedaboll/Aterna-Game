using System.Collections;
using UnityEngine;
public sealed class BossWallReprisal:MonoBehaviour
{
    BossArenaSeal arena;PlayerController player;Health owner;float next;bool busy;
    void Start(){arena=GetComponent<BossArenaSeal>();player=FindObjectOfType<PlayerController>();owner=GetComponent<Health>();}
    void Update(){if(busy||!arena||!arena.Locked||!player||player.IsControlLocked||GetComponent<FinalEncounter>()&&GetComponent<FinalEncounter>().ChangingPhase||DifficultyRules.Combat==GameDifficulty.Easy||Time.time<next)return;var defence=player.GetComponent<PlayerDefence>();if(player.transform.position.y>arena.floor+3.8f&&(defence.WallSide!=0||Time.time-defence.LastWallJump<1))StartCoroutine(Answer());}
    IEnumerator Answer(){busy=true;next=Time.time+6;float x=Mathf.Clamp(player.transform.position.x,arena.left+1,arena.right-1),y=player.transform.position.y;var go=new GameObject("Committed wall counter warning");go.transform.position=new Vector3(x,y-1.3f);go.AddComponent<Aterna.Arama.AramaBossTelegraph>().Setup(2.3f,1,true);yield return new WaitForSeconds(1);if(arena&&arena.Locked&&owner&&!owner.IsDead&&(!owner.GetComponent<FinalEncounter>()||!owner.GetComponent<FinalEncounter>().ChangingPhase))ClockShot.Spawn(new Vector2(x,Mathf.Min(arena.floor+13.4f,y+4)),Vector2.down*8,owner,2);busy=false;}
}
