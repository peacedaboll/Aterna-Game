using UnityEngine;
using Aterna.Arama;

public sealed class FinalTrialGoal:MonoBehaviour
{
    public FinalTrial trial;public int id;public bool strike;public SpriteRenderer art;bool activated;public bool Activated=>activated;
    void Start(){if(strike)GetComponent<Health>().Died+=Broken;if(trial&&(ClockProgress.Finale.prepared.Contains(trial.id)||ClockProgress.Finale.trials.Contains(trial.id))){activated=true;if(strike){GetComponent<Collider2D>().enabled=false;GetComponent<Health>().CanTakeDamage=false;}Paint();}}
    void Broken(){Activate();}
    public bool Activate(){if(activated||!trial||!trial.Activate(id))return false;activated=true;if(strike)GetComponent<Collider2D>().enabled=false;Paint();BriarBurst.Spawn(transform.position+Vector3.up,Vector2.up,10,new Color(.55f,.85f,.65f));return true;}
    void Paint(){if(art)art.color=activated?new Color(.5f,.8f,.7f,.35f):Color.white;}
    void OnDestroy(){if(strike&&GetComponent<Health>())GetComponent<Health>().Died-=Broken;}
}
