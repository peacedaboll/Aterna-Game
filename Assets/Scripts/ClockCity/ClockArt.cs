using UnityEngine;
[CreateAssetMenu(menuName="Aterna/Clock City art")]
public sealed class ClockArt:ScriptableObject
{
    public Sprite[] specialists;public Bounds[] specialistBounds;
    public Sprite city,finale;public Sprite[] enemies,bosses,kit;public Bounds[] enemyBounds,bossBounds;
    static ClockArt cached;public static ClockArt Current=>cached?cached:cached=Resources.Load<ClockArt>("ClockCity/Art");
}
