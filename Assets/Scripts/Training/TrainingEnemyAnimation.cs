using UnityEngine;

// Animation only moves the artwork; gameplay collider remains stable.
public sealed class TrainingEnemyAnimation : MonoBehaviour
{
    public SpriteRenderer visual;
    public Sprite[] frames;
    public string State { get; private set; } = "Walk";
    Health health; Rigidbody2D body; float stateAt, hurtUntil;
    void Awake() { health=GetComponent<Health>();body=GetComponent<Rigidbody2D>();health.Died+=Die;health.Damaged+=Hurt; }
    public void Pose(string state) { if(State=="Death"||State==state)return;State=state;stateAt=Time.time; }
    void Hurt(float value) { hurtUntil=Time.time+.22f;Pose("Hurt"); }
    void Die()
    {
        State="Death";stateAt=Time.time;
        foreach(var collider in GetComponents<Collider2D>())collider.enabled=false;
        body.velocity=Vector2.zero;body.bodyType=RigidbodyType2D.Kinematic;
    }
    void LateUpdate()
    {
        if(!visual||frames==null||frames.Length<12)return;
        float age=Time.time-stateAt;int index;
        if(State=="Death") { index=8+Mathf.Min(3,(int)(age/.18f));visual.color=new Color(1,1,1,Mathf.Clamp01((1.5f-age)/.5f));if(age>=1.5f){Destroy(gameObject);return;} }
        else if(State=="Windup")index=4+Mathf.Min(1,(int)(age/.3f));
        else if(State=="Strike")index=6;
        else if(State=="Recovery")index=7;
        else if(Time.time<hurtUntil)index=8;
        else {index=Mathf.Abs(body.velocity.x)>.1f?(int)(Time.time*7)%4:1;if(State=="Hurt")State="Walk";}
        visual.sprite=frames[index];
        if(State!="Death")visual.color=Time.time<hurtUntil?new Color(1,.55f,.5f):State=="Windup"?new Color(1,.8f,.45f):Color.white;
    }
    void OnDestroy(){if(health){health.Died-=Die;health.Damaged-=Hurt;}}
}
