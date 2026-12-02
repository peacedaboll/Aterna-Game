using UnityEngine;
[CreateAssetMenu(menuName="Aterna/Release presentation")]
public sealed class ReleasePresentation:ScriptableObject
{
    public bool extendedEnding;
    public static bool? VerificationOverride;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]static void Reset(){VerificationOverride=null;}
    public static bool Extended=>VerificationOverride??(Resources.Load<ReleasePresentation>("ReleasePresentation")?.extendedEnding??false);
}
