using UnityEngine;
using UnityEngine.SceneManagement;

namespace Aterna.Batava
{
    // Shared reward presentation, available when returning to an earlier campaign chapter.
    public sealed class CampaignRewardAssets:ScriptableObject
    {
        public PlayerAnimationSet animations;
        public InventoryCatalog inventory;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init(){SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded;}
        static void Loaded(Scene scene,LoadSceneMode mode)
        {
            if(scene.name=="Arama"||scene.name=="Batava"||scene.name=="Traning")ReconcileRewards();
            if((scene.name!="Arama"&&scene.name!="Traning"))return;
            var resources=Resources.Load<CampaignRewardAssets>("Campaign/BatavaRewards");if(!resources)return;
            foreach(var player in Object.FindObjectsOfType<PlayerController>()){
                if(!CampaignPlayer.HasProgress(player.gameObject))continue;
                if(!player.GetComponent<BatavaArms>())player.gameObject.AddComponent<BatavaArms>();
                player.GetComponent<PlayerTechniqueVisual>().ApplyAnimationSet(resources.animations);
                player.GetComponent<InventoryUI>().catalog=resources.inventory;
            }
        }
        public static void ReconcileRewards(){if(BatavaProgress.Current.ferryman&&!Aterna.Arama.AramaProgress.Has(Aterna.Arama.AramaProgress.CleaveRune))Aterna.Arama.AramaProgress.Collect(Aterna.Arama.AramaProgress.CleaveRune);if(BatavaProgress.Current.wardenDefeated){Aterna.Arama.AramaProgress.Collect("batava.pressure-heart");Aterna.Arama.AramaProgress.AwardExperience("batava.warden",40);}}
    }
}

