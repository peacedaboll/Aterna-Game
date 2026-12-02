using UnityEngine;
namespace Aterna.Batava
{
    public sealed class BatavaAnchor:MonoBehaviour
    {
        public void Activate(){if(BatavaProgress.Current.ferryman)FindObjectOfType<BatavaWorld>().OpenValve();}
        void Update(){bool open=BatavaProgress.Current.ferryman;GetComponent<Collider2D>().enabled=open;GetComponent<SpriteRenderer>().color=open?new Color(.55f,1,.8f):new Color(.45f,.4f,.3f);}
    }
}
