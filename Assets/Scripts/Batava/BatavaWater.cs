using UnityEngine;
namespace Aterna.Batava
{
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class BatavaWater:MonoBehaviour
    {
        public bool drainedByPumps;
        GameObject swimmer;float gravity,returnAt,splashAt;MarshWaterView view;
        void Awake(){view=GetComponent<MarshWaterView>();if(!view)view=gameObject.AddComponent<MarshWaterView>();var box=GetComponent<BoxCollider2D>();view.dimensions=box.size;view.offset=box.offset;view.fill=drainedByPumps&&BatavaProgress.CanFightAbbot?0:1;}
        void Update()
        {
            if(swimmer){var actor=swimmer.GetComponent<PlayerController>();if(!actor||actor.GetComponent<Health>().IsDead||drainedByPumps&&BatavaProgress.CanFightAbbot)Restore();}
            if(view&&Application.isPlaying)view.fill=Mathf.MoveTowards(view.fill,drainedByPumps&&BatavaProgress.CanFightAbbot?0:1,Time.deltaTime/.9f);
        }
        void Splash(Collider2D other)
        {
            var player=other.GetComponentInParent<PlayerController>();if(!player||Time.time<splashAt||drainedByPumps&&BatavaProgress.CanFightAbbot)return;splashAt=Time.time+.25f;
            var b=GetComponent<BoxCollider2D>().bounds;MarshWaterBurst.Spawn(new Vector2(Mathf.Clamp(player.transform.position.x,b.min.x,b.max.x),b.max.y-.12f));
        }
        void OnTriggerEnter2D(Collider2D other){Splash(other);}
        void OnTriggerStay2D(Collider2D other)
        {
            if(Time.timeScale<=0)return;var p=other.GetComponentInParent<PlayerController>();if(!p||p.GetComponent<Health>().IsDead||drainedByPumps&&BatavaProgress.CanFightAbbot)return;
            if(!BatavaProgress.Current.abbot&&!VesperPlayer.Selected){var world=FindObjectOfType<BatavaWorld>();if(world)world.WaterReturn();else if(Time.time>=returnAt){returnAt=Time.time+1.5f;p.GetComponent<Health>().TryTakeDamage(1);if(!p.GetComponent<Health>().IsDead)p.GetComponent<Aterna.Arama.AramaTraversal>().ReturnToCheckpoint();}return;}
            var hook=p.GetComponent<PlayerGrapple>();if(p.HasForcedMotion||hook&&hook.IsGrappling){if(swimmer)Restore();return;}
            var body=p.GetComponent<Rigidbody2D>();if(!swimmer){swimmer=p.gameObject;gravity=body.gravityScale;p.GetComponent<BatavaArms>().Swimming=true;}
            body.gravityScale=0;body.velocity=new Vector2(Input.GetAxisRaw("Horizontal")*4,Input.GetAxisRaw("Vertical")*4);
        }
        void OnTriggerExit2D(Collider2D other){Splash(other);if(swimmer&&other.GetComponentInParent<PlayerController>()?.gameObject==swimmer)Restore();}
        void Restore(){if(!swimmer)return;var actor=swimmer.GetComponent<PlayerController>();var hook=swimmer.GetComponent<PlayerGrapple>();if(!actor.IsControlLocked&&(!hook||!hook.IsGrappling))swimmer.GetComponent<Rigidbody2D>().gravityScale=gravity;swimmer.GetComponent<BatavaArms>().Swimming=false;swimmer=null;}
        void OnDisable(){Restore();}
    }
}
