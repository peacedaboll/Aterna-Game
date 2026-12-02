using UnityEngine;
using TMPro;
namespace Aterna.Batava
{
 [DefaultExecutionOrder(30)]public sealed class BatavaAnnex:MonoBehaviour
 {
    public SluiceWarden warden;public TMP_Text prompt;GameObject player;
    void Start(){player=GameObject.FindGameObjectWithTag("Player");}
    public bool Enter(){if(!BatavaProgress.Current.sluiceSolved||player.GetComponent<Health>().IsDead)return false;Move(new Vector2(104,-12.67f));Camera.main.transform.position=new Vector3(114,-11,Camera.main.transform.position.z);Camera.main.orthographicSize=Mathf.Max(8,28/(2*Camera.main.aspect));return true;}
    public bool Leave(){if(warden.Engaged)return false;Move(new Vector2(108,1.33f));Camera.main.transform.position=new Vector3(108,3,Camera.main.transform.position.z);return true;}
    void Move(Vector2 at){var hook=player.GetComponent<PlayerGrapple>();if(hook&&hook.IsGrappling)hook.StopGrapple();player.GetComponent<Rigidbody2D>().velocity=Vector2.zero;player.GetComponent<Rigidbody2D>().position=at;player.transform.position=at;Physics2D.SyncTransforms();}
    void Update(){if(!player)return;bool down=player.transform.position.y< -8&&player.transform.position.y> -20;bool near=Vector2.Distance(player.transform.position,new Vector2(107,1.3f))<2;bool leave=down&&player.transform.position.x<106;if(prompt){prompt.gameObject.SetActive(near&&Time.timeScale>0);prompt.text=BatavaProgress.Current.sluiceSolved?BatavaProgress.Text("E · нижний шлюз","E · lower sluice"):BatavaProgress.Text("Три манометра · одно давление","Three gauges · equal pressure");}if(down){var follow=Camera.main.GetComponent<CameraFollow2D>();follow.AreaXOverride=114;follow.AreaHeightOverride=-11;Camera.main.orthographicSize=Mathf.Max(8,28/(2*Camera.main.aspect));}}
 }
}



