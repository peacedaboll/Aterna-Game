using UnityEngine;

namespace Aterna.Arama
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class AramaTraversal : MonoBehaviour
    {
        public float returnBelowY = -7.7f;
        private Vector3 safePosition;
        private Rigidbody2D body;
        private PlayerGrapple grapple;
        private Health health;
        public Vector3 SafePosition => safePosition;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>(); grapple = GetComponent<PlayerGrapple>();health=GetComponent<Health>();
            safePosition = transform.position;
        }
        public void SetCheckpoint(Vector3 position) { safePosition = position; }
        private void Update() { if ((!health||!health.IsDead)&&transform.position.y < returnBelowY){DifficultyRules.Hazard(health);if(!health.IsDead)ReturnToCheckpoint();var hud=FindObjectOfType<PlayerHUD>();if(hud)hud.ShowNotification(RootwaysText.Pick("",""));} }
        public void ReturnToCheckpoint()
        {
            if(health&&health.IsDead)return;
            foreach(var arena in FindObjectsOfType<BossArenaSeal>())if(arena.Locked){var point=new Vector2(Mathf.Clamp(transform.position.x,arena.left+2,arena.right-2),arena.floor+1.5f);body.velocity=Vector2.zero;body.position=point;transform.position=point;return;}
            if (grapple && grapple.IsGrappling) grapple.StopGrapple();
            body.velocity = Vector2.zero;
            body.angularVelocity = 0f;
            body.position = safePosition;
            transform.position = safePosition;
        }
    }
}
