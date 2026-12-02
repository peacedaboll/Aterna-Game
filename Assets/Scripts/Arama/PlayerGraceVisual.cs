using UnityEngine;
namespace Aterna.Arama
{
 public sealed class PlayerGraceVisual:MonoBehaviour
 {
  Health health;SpriteRenderer visual;
  void Awake(){health=GetComponent<Health>();visual=GetComponentInChildren<SpriteRenderer>();}
  void LateUpdate(){if(!visual||!health)return;var color=visual.color;color.a=health.IsInvulnerable&&Mathf.Sin(Time.time*45)>0?.4f:1;visual.color=color;}
  void OnDisable(){if(visual){var color=visual.color;color.a=1;visual.color=color;}}
 }
}
