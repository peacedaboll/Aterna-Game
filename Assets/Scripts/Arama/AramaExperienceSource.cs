using UnityEngine;
namespace Aterna.Arama
{
    [RequireComponent(typeof(Health))]
    public sealed class AramaExperienceSource : MonoBehaviour
    {
        public string stableId;
        public int experience=5;
        Health hp;
        void Awake(){hp=GetComponent<Health>();}
        void OnEnable(){hp.Died+=Reward;}
        void OnDisable(){if(hp)hp.Died-=Reward;}
        void Reward(){AramaProgress.AwardExperience(stableId,experience);}
    }
}
