using UnityEngine;
[CreateAssetMenu(menuName="Aterna/Vesper motion set")]
public sealed class VesperMotionSet:ScriptableObject
{
    public Sprite[] locomotion,combat,story,skills,icons;
    public Bounds[] locomotionBounds,combatBounds,storyBounds,skillsBounds;
    static VesperMotionSet cached;
    public static VesperMotionSet Current=>cached?cached:cached=Resources.Load<VesperMotionSet>("Vesper/MotionSet");
    public bool Draw(SpriteRenderer art,int sheet,int frame,float height,float foot)
    {
        var sprites=sheet==0?locomotion:sheet==1?combat:sheet==2?story:skills;
        var bounds=sheet==0?locomotionBounds:sheet==1?combatBounds:sheet==2?storyBounds:skillsBounds;
        if(sprites==null||bounds==null||sprites.Length<16||bounds.Length!=sprites.Length)return false;
        frame=Mathf.Clamp(frame,0,sprites.Length-1);float scale=height/Mathf.Max(.1f,bounds[0].size.y);
        art.sprite=sprites[frame];art.transform.localScale=Vector3.one*scale;
        art.transform.localPosition=new Vector3(-bounds[0].center.x*scale,foot-bounds[frame].min.y*scale,0);return true;
    }
}
