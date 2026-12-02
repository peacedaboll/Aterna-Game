using System.Collections.Generic;
using UnityEngine;
namespace Aterna.Arama
{
    public sealed class AramaSanctuaryZone : MonoBehaviour
    {
        public Vector2 offset=new Vector2(0,1.5f);
        public Vector2 size=new Vector2(8,4);
        static readonly List<AramaSanctuaryZone> zones=new List<AramaSanctuaryZone>();
        void OnEnable(){zones.Add(this);}
        void OnDisable(){zones.Remove(this);}
        public static bool Contains(Vector2 point,float padding=0)
        {
            foreach(var zone in zones){if(!zone)continue;Vector2 d=point-((Vector2)zone.transform.position+zone.offset);if(Mathf.Abs(d.x)<zone.size.x*.5f+padding&&Mathf.Abs(d.y)<zone.size.y*.5f)return true;}return false;
        }
        public static bool BlockAttack(GameObject actor,bool explain=false)
        {
            if(!actor||!Contains(actor.transform.position))return false;
            if(explain){var hud=Object.FindObjectOfType<PlayerHUD>();if(hud)hud.ShowNotification(RootwaysText.Pick("Убежище · здесь можно поговорить и отдохнуть. Для боя выйди из убежища.","Sanctuary · talk and rest here. Leave the refuge to fight."));}return true;
        }
        void OnDrawGizmosSelected(){Gizmos.color=new Color(.4f,1,.7f,.3f);Gizmos.DrawWireCube(transform.position+(Vector3)offset,size);}
    }
}
