using UnityEngine;
public sealed class VesperResonator:MonoBehaviour
{
    public int id;public VesperSanctum sanctum;Health hp;SpriteRenderer art;
    void Start(){hp=GetComponent<Health>();art=GetComponent<SpriteRenderer>();hp.SetBaseHealth(1);hp.Died+=Struck;}
    void Struck(){sanctum.Resonate(id);hp.ResetToFull();}
    void Update(){if(art)art.color=sanctum.SequenceStep>0?new Color(.35f,.9f,.85f):new Color(.45f,.5f,.52f);}
    void OnDestroy(){if(hp)hp.Died-=Struck;}
}
