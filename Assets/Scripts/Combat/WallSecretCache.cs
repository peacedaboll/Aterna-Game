using UnityEngine;
using Aterna.Arama;
public sealed class WallSecretCache:MonoBehaviour
{
    public string itemId;public string russian,english;
    void Start(){if(AramaProgress.Has(itemId))gameObject.SetActive(false);}
    void OnTriggerEnter2D(Collider2D c)
    {
        var p=c.GetComponentInParent<PlayerController>();if(!p||p.IsControlLocked||AramaProgress.Has(itemId))return;
        AramaProgress.Collect(itemId);AramaProgress.DiscoverSecret(itemId);AramaProgress.AwardExperience(itemId,15);FindObjectOfType<PlayerHUD>()?.ShowNotification(RootwaysText.Pick(russian,english));gameObject.SetActive(false);
    }
}
