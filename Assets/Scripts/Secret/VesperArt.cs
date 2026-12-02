using UnityEngine;
[CreateAssetMenu(menuName="Aterna/Vesper art")]
public sealed class VesperArt:ScriptableObject
{
    public Sprite[] frames;
    public Bounds[] paintBounds;
    public Sprite authoredPortrait;
    Sprite portrait;
    public Sprite Portrait{get{if(authoredPortrait)return authoredPortrait;if(!portrait&&frames!=null&&frames.Length>0){var source=frames[0];var r=source.rect;portrait=Sprite.Create(source.texture,new Rect(r.x+r.width*.22f,r.y+r.height*.4f,r.width*.45f,r.height*.6f),new Vector2(.5f,.5f),100);portrait.name="Vesper portrait";}return portrait;}}
    static VesperArt cached;
    public static VesperArt Current=>cached?cached:cached=Resources.Load<VesperArt>("Vesper/Art");
}
