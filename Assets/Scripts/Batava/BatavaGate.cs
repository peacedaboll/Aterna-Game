using UnityEngine;
namespace Aterna.Batava
{
    public sealed class BatavaGate:MonoBehaviour
    {
        public enum Rule{FirstBell,Anchor,AllBells,Abbot,Valve}
        public Rule rule;
        public bool IsOpen=>rule==Rule.FirstBell?BatavaProgress.Bell(0):rule==Rule.Anchor?BatavaProgress.Current.ferryman:rule==Rule.AllBells?BatavaProgress.CanFightAbbot:rule==Rule.Abbot?BatavaProgress.Current.abbot:BatavaProgress.Current.valve;
        void Update(){foreach(var r in GetComponentsInChildren<Renderer>())r.enabled=!IsOpen;foreach(var c in GetComponents<Collider2D>())c.enabled=!IsOpen;}
    }
}
