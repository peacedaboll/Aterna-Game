using UnityEngine;
public sealed class TrainingOptionalTrial:MonoBehaviour
{
    Health health;
    void Awake(){health=GetComponent<Health>();health.Died+=Complete;}
    void Complete(){var manager=FindObjectOfType<TrainingManager>();if(manager)manager.CompleteOptionalFoe();}
    void OnDestroy(){if(health)health.Died-=Complete;}
}
