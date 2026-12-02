using TMPro;
using UnityEngine;
namespace Aterna.Arama
{
 public sealed class RootwaysLabel:MonoBehaviour
 {
  [TextArea] public string russian,english;
  TextMeshPro label;
  void Awake(){label=GetComponent<TextMeshPro>();}
  Transform player;
  void Start(){var p=GameObject.FindGameObjectWithTag("Player");if(p)player=p.transform;}
  void Update(){if(!label)return;label.text=RootwaysText.Pick(russian,english);var color=label.color;color.a=player&&Time.timeScale>0?Mathf.Clamp01((9-Vector2.Distance(player.position,transform.position))/3):0;label.color=color;}
 }
}
