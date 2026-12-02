using UnityEngine;
namespace Aterna.Batava
{
    // Annex walls/background must not peek out beneath the outdoor platforms.
    public sealed class BatavaRoomVisibility:MonoBehaviour
    {
        Renderer[] drawings;int[] regions;int previous=-1;
        void Start(){drawings=GetComponentsInChildren<Renderer>(true);regions=new int[drawings.Length];for(int i=0;i<drawings.Length;i++)regions[i]=drawings[i].bounds.min.y< -7?(drawings[i].bounds.center.x<80?2:1):0;Refresh();}
        void LateUpdate(){Refresh();}
        void Refresh(){if(drawings==null)return;var player=BatavaWorld.Player;int region=player?(player.transform.position.y< -20?2:player.transform.position.y< -8?1:0):0;if(region==previous)return;previous=region;for(int i=0;i<drawings.Length;i++)if(drawings[i])drawings[i].forceRenderingOff=regions[i]!=region;}
        void OnDisable(){if(drawings!=null)foreach(var drawing in drawings)if(drawing)drawing.forceRenderingOff=false;}
    }
}
