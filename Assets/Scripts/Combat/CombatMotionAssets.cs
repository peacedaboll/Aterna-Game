using UnityEngine;
[CreateAssetMenu(menuName="Aterna/Combat motion assets")]
public sealed class CombatMotionAssets:ScriptableObject
{
    public Sprite arenaColumn;public Sprite[] frames;public Bounds[] bounds;
    static CombatMotionAssets cached;
    public static CombatMotionAssets Current=>cached?cached:cached=Resources.Load<CombatMotionAssets>("CombatRevision/Motion");
}
