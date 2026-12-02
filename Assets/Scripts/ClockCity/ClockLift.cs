using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public sealed class ClockLift:MonoBehaviour
{
    public float minY,maxY,period=4,FrozenUntil;
    Rigidbody2D body;float clock,x;
    void Awake(){body=GetComponent<Rigidbody2D>();body.bodyType=RigidbodyType2D.Kinematic;body.gravityScale=0;body.interpolation=RigidbodyInterpolation2D.Interpolate;x=transform.position.x;}
    void FixedUpdate(){if(Time.time<FrozenUntil){body.velocity=Vector2.zero;return;}clock+=Time.fixedDeltaTime;body.MovePosition(new Vector2(x,Mathf.Lerp(minY,maxY,.5f+.5f*Mathf.Sin(clock*Mathf.PI*2/Mathf.Max(1,period)))));}
}
