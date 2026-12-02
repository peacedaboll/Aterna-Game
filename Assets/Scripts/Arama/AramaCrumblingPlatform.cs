using UnityEngine;

namespace Aterna.Arama
{
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class AramaCrumblingPlatform : MonoBehaviour
    {
        public SpriteRenderer visual;
        public float delay = 0.8f;
        public float respawnDelay = 4f;
        private BoxCollider2D surface;
        private Vector3 visualHome;
        private Color normalColor;
        private float clock;
        private bool triggered;
        private bool collapsed;
        public bool IsCollapsed => collapsed;

        private void Awake()
        {
            surface = GetComponent<BoxCollider2D>();
            if (visual) { visualHome = visual.transform.localPosition; normalColor = visual.color; }
        }
        private void OnCollisionEnter2D(Collision2D collision) { CheckLanding(collision); }
        private void OnCollisionStay2D(Collision2D collision) { CheckLanding(collision); }
        private void CheckLanding(Collision2D collision)
        {
            var health = collision.collider.GetComponentInParent<Health>();
            if (!health || !health.CompareTag("Player") || health.IsDead || triggered || collapsed) return;
            if (collision.collider.bounds.center.y > surface.bounds.max.y &&
                collision.collider.bounds.min.y >= surface.bounds.max.y - 0.2f)
            { triggered = true; clock = 0f; Aterna.Audio.AternaAudio.At(Aterna.Audio.SoundCue.TrapWarning, transform.position); }
        }
        private void Update()
        {
            if (!triggered && !collapsed) return;
            clock += Time.deltaTime;
            if (!collapsed)
            {
                if (visual)
                {
                    visual.color = Color.Lerp(normalColor, new Color(1f, 0.6f, 0.2f), 0.4f);
                    visual.transform.localPosition = visualHome + Vector3.right * Mathf.Sin(clock * 55f) * 0.035f;
                }
                if (clock < Mathf.Max(0.1f, delay)) return;
                collapsed = true; triggered = false; clock = 0f; Aterna.Audio.AternaAudio.At(Aterna.Audio.SoundCue.Crumble, transform.position);
                surface.enabled = false;
                if (visual) visual.enabled = false;
            }
            else if (clock >= Mathf.Max(0.5f, respawnDelay))
            {
                Vector2 center = transform.TransformPoint(surface.offset);
                Vector2 size = Vector2.Scale(surface.size, transform.lossyScale);
                foreach (var hit in Physics2D.OverlapBoxAll(center, size + Vector2.one * 0.1f, transform.eulerAngles.z))
                {
                    var health = hit.GetComponentInParent<Health>();
                    if (health && health.CompareTag("Player")) return;
                }
                collapsed = false; clock = 0f; surface.enabled = true;
                if (visual) { visual.enabled = true; visual.transform.localPosition = visualHome; visual.color = normalColor; }
            }
        }
    }
}
