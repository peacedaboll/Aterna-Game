using UnityEngine;
namespace Aterna.Batava
{
    public sealed class BatavaReveal:MonoBehaviour
    {
        public BatavaGate.Rule rule;
        void Update(){bool open=rule==BatavaGate.Rule.FirstBell?BatavaProgress.Bell(0):BatavaProgress.Current.valve;GetComponent<Collider2D>().enabled=open;foreach(var art in GetComponentsInChildren<SpriteRenderer>())art.enabled=open;}
    }
}
