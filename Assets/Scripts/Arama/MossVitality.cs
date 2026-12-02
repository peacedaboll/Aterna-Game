using UnityEngine;
namespace Aterna.Arama
{
    public sealed class MossVitality : MonoBehaviour
    {
        Health health;
        void Start(){health=GetComponent<Health>();AramaProgress.Changed+=Apply;Apply();}
        void Apply(){if(!health||VesperPlayer.Selected)return;var training=GetComponent<TrainingStudent>()?FindObjectOfType<TrainingManager>():null;health.SetBonusHealth((AramaProgress.Has(RootReward.MossHeart)||training&&training.OptionalKills>=2?2:0)+(AramaProgress.Has("batava.pressure-heart")?2:0));}
        void OnDestroy(){AramaProgress.Changed-=Apply;}
    }
}
