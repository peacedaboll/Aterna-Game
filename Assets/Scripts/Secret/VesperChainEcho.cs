using UnityEngine;
public sealed class VesperChainEcho:MonoBehaviour
{
    LineRenderer line;Material ink;float age;
    public static void Spawn(Vector2 from,Vector2 to)
    {
        var go=new GameObject("Abyss chain echo");var echo=go.AddComponent<VesperChainEcho>();echo.line=go.AddComponent<LineRenderer>();echo.ink=new Material(Shader.Find("Sprites/Default"));echo.line.sharedMaterial=echo.ink;echo.line.positionCount=15;echo.line.startWidth=.09f;echo.line.endWidth=.025f;echo.line.sortingOrder=12;
        for(int i=0;i<15;i++)echo.line.SetPosition(i,Vector2.Lerp(from,to,i/14f)+Vector2.up*Mathf.Sin(i*Mathf.PI*.5f)*.12f);
    }
    void Update(){age+=Time.deltaTime;line.startColor=new Color(.65f,.55f,1,1-age/.45f);line.endColor=line.startColor;if(age>.45f)Destroy(gameObject);}
    void OnDestroy(){if(ink)Destroy(ink);}
}
