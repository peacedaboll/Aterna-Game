using UnityEngine;
[CreateAssetMenu(menuName="Aterna/Final encounter art")]
public sealed class FinalArtSet:ScriptableObject
{
    public Sprite dawn;
    public Sprite[] root,copper,dial,hour,memories;public Bounds[] rootBounds,copperBounds,dialBounds,hourBounds;
    static FinalArtSet cached;
    public static FinalArtSet Current=>cached?cached:cached=Resources.Load<FinalArtSet>("ClockCity/FinalArt");
    public void Draw(SpriteRenderer renderer,int kind,int frame,float height)
    {
        var sprites=kind==0?root:kind==1?copper:kind==2?dial:hour;var bounds=kind==0?rootBounds:kind==1?copperBounds:kind==2?dialBounds:hourBounds;
        if(sprites==null||bounds==null||sprites.Length!=16)return;frame=Mathf.Clamp(frame,0,15);float scale=height/bounds[0].size.y;
        renderer.sprite=sprites[frame];renderer.transform.localScale=Vector3.one*scale;renderer.transform.localPosition=new Vector3(-bounds[0].center.x*scale,-bounds[frame].min.y*scale);
    }
}
