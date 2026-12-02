using UnityEngine;
public sealed class ClockHazard:MonoBehaviour
{
    public SpriteRenderer art;public float offset;public float FrozenUntil;public bool Active{get;private set;}
    float clock;LineRenderer sweep;Material material;
    void Start(){sweep=gameObject.AddComponent<LineRenderer>();material=new Material(Shader.Find("Sprites/Default"));sweep.sharedMaterial=material;sweep.useWorldSpace=false;sweep.positionCount=2;sweep.startWidth=.12f;sweep.endWidth=.025f;sweep.sortingOrder=8;}
    void Update(){if(Time.timeScale<=0)return;if(Time.time>=FrozenUntil)clock+=Time.deltaTime;float phase=Mathf.Repeat(clock+offset,4.8f);Active=Time.time>=FrozenUntil&&phase>2.1f&&phase<3.1f;if(art){art.color=Time.time<FrozenUntil?new Color(.5f,.65f,1):phase>1.4f&&phase<2.1f?new Color(1,.65f,.35f):Active?new Color(1,.4f,.3f):new Color(.65f,.7f,.8f);}
        if(sweep){sweep.startColor=sweep.endColor=Active?new Color(1,.3f,.2f):phase>1.4f?new Color(1,.8f,.3f):new Color(.5f,.7f,1,.5f);Vector3 ray=Quaternion.Euler(0,0,clock*90)*Vector3.right;sweep.SetPosition(0,-ray*.9f);sweep.SetPosition(1,ray*.9f);}
        if(!Active)return;foreach(var c in Physics2D.OverlapCircleAll(transform.position,1.05f)){var hp=c.GetComponentInParent<Health>();if(hp&&hp.CompareTag("Player")&&!hp.GetComponent<PlayerController>().IsControlLocked)DifficultyRules.Hazard(hp);}}
    void OnDestroy(){if(material)Destroy(material);}
}
