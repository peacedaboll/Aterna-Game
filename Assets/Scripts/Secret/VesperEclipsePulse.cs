using UnityEngine;
// Vesper's wind-up and shock ring never depend on the heroine's ability component.
public sealed class VesperEclipsePulse:MonoBehaviour
{
    VesperPlayer owner;LineRenderer ring;Material ink;float age,started;int revision;bool placed;Vector2 centre;float targetRadius=6;
    public static void Spawn(VesperPlayer caster,int cast)
    {
        var go=new GameObject("Eclipse charge and shock ring");var pulse=go.AddComponent<VesperEclipsePulse>();pulse.owner=caster;pulse.revision=cast;pulse.started=Time.time;pulse.ring=go.AddComponent<LineRenderer>();pulse.ink=new Material(Shader.Find("Sprites/Default"));pulse.ring.sharedMaterial=pulse.ink;pulse.ring.loop=true;pulse.ring.positionCount=64;pulse.ring.sortingOrder=13;
    }
    public static void SpawnAt(Vector2 point,float radius)
    {
        var go=new GameObject("Void impact ring");var pulse=go.AddComponent<VesperEclipsePulse>();pulse.placed=true;pulse.centre=point;pulse.targetRadius=radius;pulse.started=Time.time-.55f;pulse.ring=go.AddComponent<LineRenderer>();pulse.ink=new Material(Shader.Find("Sprites/Default"));pulse.ring.sharedMaterial=pulse.ink;pulse.ring.loop=true;pulse.ring.positionCount=64;pulse.ring.sortingOrder=13;
    }
    void Update()
    {
        age=Time.time-started;
        if(!placed&&(!owner||age<.55f&&(!owner.IsEclipsing||owner.CastVersion!=revision))){Destroy(gameObject);return;}
        bool released=age>=.55f;float radius=released?Mathf.Lerp(.6f,targetRadius,Mathf.Clamp01((age-.55f)/.18f)):.6f+age;
        ring.startWidth=released?.13f:.055f;ring.endWidth=ring.startWidth;
        for(int i=0;i<64;i++){float angle=i*Mathf.PI*2/64+age*2;float ripple=1+.035f*Mathf.Sin(angle*8-age*16);ring.SetPosition(i,(placed?(Vector3)centre:owner.transform.position)+new Vector3(Mathf.Cos(angle),Mathf.Sin(angle))*(radius*ripple));}
        float alpha=released?Mathf.Clamp01(1-(age-.55f)/.38f):.55f+age*.6f;ring.startColor=ring.endColor=new Color(.65f,.5f,1,alpha);if(age>.95f)Destroy(gameObject);
    }
    void OnDestroy(){if(ink)Destroy(ink);}
}
