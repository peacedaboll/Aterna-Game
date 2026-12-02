using UnityEngine;
using TMPro;

public sealed class AternaUISkin:ScriptableObject
{
    public Sprite panel,button;
    public TMP_FontAsset font;
    static AternaUISkin cached;
    public static AternaUISkin Current=>cached?cached:cached=Resources.Load<AternaUISkin>("Campaign/UISkin");
}
