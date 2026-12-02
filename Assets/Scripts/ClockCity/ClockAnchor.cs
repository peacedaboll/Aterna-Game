using UnityEngine;
using Aterna.Arama;

public sealed class ClockAnchor:MonoBehaviour
{
    public ClockLift lift;
    public void Activate(){if(lift)lift.FrozenUntil=Time.time+1.6f+(AramaProgress.Has("city.hourglass")?.6f:0);BriarBurst.Spawn(transform.position,Vector2.up,7,VesperPlayer.VoidTint);}
}
