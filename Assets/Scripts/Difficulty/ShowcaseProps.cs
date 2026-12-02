using UnityEngine;
public sealed class ShowcaseProps:ScriptableObject
{
    public Sprite[] sprites;public Bounds[] bounds;
    public static ShowcaseProps Current=>Resources.Load<ShowcaseProps>("Showcase/Props");
}
