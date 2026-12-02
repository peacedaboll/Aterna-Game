using UnityEngine;
namespace Aterna.Arama
{
    public sealed class BriarVisual:MonoBehaviour
    {
        Material material;
        void Awake()
        {
            material=new Material(Shader.Find("Sprites/Default"));
            if(name=="Thorn seed") {Stroke("Seed",new Color(.3f,.16f,.12f),.12f,new Vector2(-.3f,0),new Vector2(.28f,0));Stroke("Tip",new Color(.4f,1,.8f),.04f,new Vector2(-.12f,.03f),new Vector2(.4f,0));var trail=gameObject.AddComponent<TrailRenderer>();trail.sharedMaterial=material;trail.time=.09f;trail.startWidth=.05f;trail.endWidth=0;trail.startColor=new Color(.2f,1,.8f,.6f);trail.endColor=new Color(.2f,1,.8f,0);trail.sortingOrder=11;return;}
            var wood=new Color(.26f,.12f,.15f);var bark=new Color(.57f,.39f,.3f);var glow=new Color(.25f,1,.8f);
            Stroke("Bark",wood,.16f,new Vector2(-.38f,-.09f),new Vector2(-.12f,.03f),new Vector2(.16f,0),new Vector2(.43f,.1f),new Vector2(.63f,.04f));
            Stroke("Ridge",bark,.045f,new Vector2(-.35f,-.03f),new Vector2(-.1f,.09f),new Vector2(.18f,.06f),new Vector2(.43f,.14f),new Vector2(.63f,.04f));
            Stroke("Upper thorn",wood,.075f,new Vector2(.12f,0),new Vector2(.24f,.27f),new Vector2(.47f,.34f));
            Stroke("Lower thorn",wood,.075f,new Vector2(.13f,-.02f),new Vector2(.28f,-.22f),new Vector2(.52f,-.19f));
            Stroke("Vein",glow,.035f,new Vector2(-.22f,.02f),new Vector2(.03f,.02f),new Vector2(.21f,.12f));
            Stroke("Heart",glow,.14f,new Vector2(.05f,.02f),new Vector2(.15f,.02f));Stroke("Bud",glow,.06f,new Vector2(.45f,.32f),new Vector2(.5f,.34f));
        }
        void Stroke(string name,Color color,float width,params Vector2[] points)
        {
            var go=new GameObject(name);go.transform.SetParent(transform,false);var line=go.AddComponent<LineRenderer>();line.sharedMaterial=material;line.useWorldSpace=false;line.positionCount=points.Length;line.startWidth=width;line.endWidth=width*.3f;line.numCapVertices=3;line.numCornerVertices=3;line.startColor=line.endColor=color;line.sortingOrder=12;for(int i=0;i<points.Length;i++)line.SetPosition(i,points[i]);
        }
        void OnDestroy(){if(material)Destroy(material);}
    }
}
