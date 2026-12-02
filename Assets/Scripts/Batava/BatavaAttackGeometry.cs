using UnityEngine;
namespace Aterna.Batava
{
    public static class BatavaAttackGeometry
    {
        public const float CloseReach=2.8f, WaveStart=1.2f, WaveEnd=5.5f, WaveRadius=.9f;
        public const float FarReach=WaveEnd+WaveRadius;
        public static Vector2 WarnedInterval(float origin,float side,float travel){float a=origin-side*.3f,b=origin+side*(FarReach+travel);return new Vector2(Mathf.Min(a,b),Mathf.Max(a,b));}
    }
}
