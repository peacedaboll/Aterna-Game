using UnityEngine;
using TMPro;
using Aterna.Arama;
namespace Aterna.Batava
{
 public sealed class BatavaCitizen:MonoBehaviour
 {
    public string russian,english;public TMP_Text prompt;public SpriteRenderer art;public Sprite[] frames;float speakingUntil;
    public void Talk(){FindObjectOfType<PlayerHUD>()?.ShowNotification(BatavaProgress.Text(russian,english));speakingUntil=Time.time+3;}
    void Update(){var p=BatavaWorld.Player;if(!p)return;bool near=!p.GetComponent<Health>().IsDead&&!p.GetComponent<PlayerController>().IsControlLocked&&Vector2.Distance(p.transform.position,transform.position+Vector3.up)<2.8f;if(prompt){prompt.gameObject.SetActive(near&&Time.timeScale>0);prompt.text=BatavaProgress.Text("E · поговорить","E · talk");}if(art)art.flipX=p.transform.position.x>transform.position.x;if(art&&frames.Length>0)art.sprite=frames[Time.time<speakingUntil?(int)(Time.time*4)%frames.Length:0];}
 }
}



