using UnityEngine;
public sealed class FinalWeakPoint:MonoBehaviour
{
    public FinalEncounter owner;
    void Update(){if(!owner||!owner.Engaged||owner.ChangingPhase)Destroy(gameObject);else transform.Rotate(0,0,Time.deltaTime*20);}
}
