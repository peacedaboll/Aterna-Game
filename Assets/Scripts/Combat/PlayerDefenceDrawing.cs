using UnityEngine;
[DefaultExecutionOrder(700)]
public sealed class PlayerDefenceDrawing:MonoBehaviour
{
    SpriteRenderer original,art;PlayerDefence defence;PlayerController control;Health hp;bool hidden;
    void Start(){original=GetComponent<SpriteRenderer>();defence=GetComponent<PlayerDefence>();control=GetComponent<PlayerController>();hp=GetComponent<Health>();var go=new GameObject("Defence and wall rebound drawing");go.transform.SetParent(transform,false);art=go.AddComponent<SpriteRenderer>();art.sortingOrder=original.sortingOrder;}
    void LateUpdate()
    {
        var unified=GetComponent<PlayerTechniqueVisual>();if(!GetComponent<VesperPlayer>()&&unified&&unified.animationSet&&unified.animationSet.Get("Guard")!=null){if(hidden&&original)original.enabled=true;if(art)art.enabled=false;hidden=false;return;}
        if(GetComponent<VesperPlayer>()&&VesperMotionSet.Current){if(art)art.enabled=false;hidden=false;return;}
        var set=CombatMotionAssets.Current;if(!art||!defence||!set||set.frames.Length<8)return;
        int frame=-1;
        if(!hp.IsDead&&!control.IsControlLocked){if(defence.Blocking)frame=2;else if(Time.time-defence.LastWallJump<.12f&&(!GetComponent<PlayerCombat>()||!GetComponent<PlayerCombat>().HasAttackPose))frame=1;else if(!control.IsGrounded&&defence.WallSide!=0&&GetComponent<Rigidbody2D>().velocity.y<=0)frame=0;}
        bool vesper=GetComponent<VesperPlayer>();if(vesper&&frame>=0)frame+=4;
        art.enabled=frame>=0;
        var body=vesper?transform.Find("Vesper playable drawing")?.GetComponent<SpriteRenderer>():original;
        if(frame<0){if(hidden&&body)body.enabled=true;hidden=false;return;}
        if(body)body.enabled=false;hidden=true;art.sprite=set.frames[frame];
        float scale=2.6f/(set.bounds[vesper?4:0].size.y*Mathf.Abs(transform.lossyScale.y));
        art.transform.localScale=Vector3.one*scale;
        var b=set.bounds[frame];float foot=transform.InverseTransformPoint(GetComponent<Collider2D>().bounds.min).y;
        art.transform.localPosition=new Vector3(-b.center.x*scale,foot-b.min.y*scale,0);
        // Cling frames face left; rebound and guard frames face right.
        bool wantsLeft=frame%4==0?defence.WallSide<0:frame%4==1?defence.WallJumpDirection<0:transform.localScale.x<0;
        bool sourceLeft=frame%4==0;art.flipX=wantsLeft!=(sourceLeft^(transform.localScale.x<0));
    }
    void OnDisable(){if(hidden&&original&&!GetComponent<VesperPlayer>())original.enabled=true;if(art)art.enabled=false;}
}
