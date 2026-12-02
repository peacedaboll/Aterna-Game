using UnityEngine;
using TMPro;
public sealed class NearbyWorldHint:MonoBehaviour
{
    Transform player;TextMeshPro label;
    void Start(){var p=GameObject.FindGameObjectWithTag("Player");if(p)player=p.transform;label=GetComponent<TextMeshPro>();}
    void LateUpdate(){if(!label||!player)return;var color=label.color;float distance=Vector2.Distance(player.position,transform.position);color.a=Time.timeScale>0?Mathf.Clamp01((7-distance)/2):0;label.color=color;}
}
