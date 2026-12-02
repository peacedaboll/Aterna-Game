using UnityEngine;
using Aterna.Arama;
namespace Aterna.Batava
{
 public sealed class BatavaCrusher:MonoBehaviour
 {
    public SpriteRenderer head;public float offset;Vector3 rest;float lastCycle=-1;
    public bool Striking=>Mathf.Repeat(Time.time+offset,5)>=3.3f&&Mathf.Repeat(Time.time+offset,5)<3.65f;
    void Start(){rest=head.transform.localPosition;}
    void Update(){if(Time.timeScale<=0)return;float t=Mathf.Repeat(Time.time+offset,5);if(t>2.1f&&lastCycle<=2.1f){var go=new GameObject("Press danger zone");go.transform.position=transform.position;go.AddComponent<AramaBossTelegraph>().Setup(2.6f,1.2f,false);}lastCycle=t;float fall=t<3.3f?0:t<3.5f?Mathf.InverseLerp(3.3f,3.5f,t):1-Mathf.InverseLerp(3.65f,4.8f,t);head.transform.localPosition=rest+Vector3.down*3.5f*fall;if(Striking){var p=BatavaWorld.Player;if(p&&!p.GetComponent<PlayerController>().IsControlLocked&&Mathf.Abs(p.transform.position.x-transform.position.x)<1.55f&&Mathf.Abs(p.transform.position.y-transform.position.y)<2.6f)DifficultyRules.Hazard(p.GetComponent<Health>());}}
 }
}
