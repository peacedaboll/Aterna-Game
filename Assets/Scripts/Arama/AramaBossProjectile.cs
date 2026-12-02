using UnityEngine;

namespace Aterna.Arama
{
    public sealed class AramaBossProjectile : MonoBehaviour
    {
        public float Damage { get; private set; }
        public Vector2 Velocity { get; private set; }
        private AramaBoss owner;
        private float age;
        private readonly RaycastHit2D[] hits = new RaycastHit2D[32];

        public void Launch(AramaBoss source, Sprite sprite, Vector2 velocity, float damage)
        {
            owner = source; Velocity = velocity; Damage = damage;
            var art = gameObject.AddComponent<SpriteRenderer>(); art.sprite = sprite; art.sortingOrder = 6;
            float scale = 0.9f / Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y);
            transform.localScale = Vector3.one * scale;
            transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg);
        }

        private void FixedUpdate()
        {
            if (!owner || !owner.IsEngaged || owner.IsDefeated) { Destroy(gameObject); return; }
            float distance = Velocity.magnitude * Time.fixedDeltaTime;
            Vector2 direction = Velocity.normalized;
            var filter = new ContactFilter2D().NoFilter();
            int count = Physics2D.CircleCast(transform.position, 0.22f, direction, filter, hits, distance);
            for (int i = 0; i < count; i++)
            {
                var shape = hits[i].collider;
                if (!shape || shape.transform.IsChildOf(owner.transform)) continue;
                var hp = shape.GetComponentInParent<Health>();
                if (hp && hp.CompareTag("Player"))
                {
                    owner.TryDamagePlayer(Damage, Vector2.zero); Destroy(gameObject); return;
                }
                if (!shape.isTrigger && !hp) { Destroy(gameObject); return; }
            }
            transform.position += (Vector3)(Velocity * Time.fixedDeltaTime);
            age += Time.fixedDeltaTime;
            if (age > 6f) Destroy(gameObject);
        }
    }

    public sealed class AramaBossStrikeZone : MonoBehaviour
    {
        private AramaBoss owner;
        private Vector2 size;
        private float damage, remaining = 0.2f;
        private readonly Collider2D[] hits = new Collider2D[16];
        public void Setup(AramaBoss source, Vector2 box, float value) { owner = source; size = box; damage = value; }
        private void FixedUpdate()
        {
            if (!owner || !owner.IsEngaged || owner.IsDefeated) { Destroy(gameObject); return; }
            int count = Physics2D.OverlapBox(transform.position, size, 0, new ContactFilter2D().NoFilter(), hits);
            for (int i = 0; i < count; i++)
            {
                var hp = hits[i].GetComponentInParent<Health>();
                if (!hp || !hp.CompareTag("Player")) continue;
                float side = hp.transform.position.x < owner.transform.position.x ? -1f : 1f;
                owner.TryDamagePlayer(damage, new Vector2(side * 10f, 5f));
            }
            remaining -= Time.fixedDeltaTime;
            if (remaining <= 0) Destroy(gameObject);
        }
    }

    public sealed class AramaBossTelegraph : MonoBehaviour
    {
        private LineRenderer outline;
        private LineRenderer beam;
        private Material material;
        private float age, lifetime, width;
        private bool sky;
        public void Setup(float span, float seconds, bool fromSky)
        {
            width = span; lifetime = seconds; sky = fromSky;
            outline = gameObject.AddComponent<LineRenderer>();
            material = new Material(Shader.Find("Sprites/Default")); outline.sharedMaterial = material;
            outline.useWorldSpace = false; outline.positionCount = 33; outline.loop = true;
            outline.startWidth = 0.07f; outline.endWidth = 0.07f; outline.sortingOrder = 7;
            float half = width * 0.5f;
            for (int i = 0; i < outline.positionCount; i++)
            {
                float angle = i / (float)(outline.positionCount - 1) * Mathf.PI * 2f;
                outline.SetPosition(i, new Vector3(Mathf.Cos(angle) * half, 0.12f + Mathf.Sin(angle) * 0.12f, 0));
            }
            if (sky)
            {
                var go = new GameObject("Fading sky guide"); go.transform.SetParent(transform, false);
                beam = go.AddComponent<LineRenderer>(); beam.sharedMaterial = material;
                beam.useWorldSpace = false; beam.positionCount = 2;
                beam.SetPosition(0, Vector3.zero); beam.SetPosition(1, Vector3.up * 7.5f);
                beam.startWidth = 0.045f; beam.endWidth = 0.01f; beam.sortingOrder = 6;
            }
        }
        private void Update()
        {
            age += Time.deltaTime;
            if (age >= lifetime) { Destroy(gameObject); return; }
            float pulse = 0.65f + 0.35f * Mathf.Sin(age * 20f);
            outline.startColor = outline.endColor = new Color(1f, 0.6f, 0.16f, pulse);
            if (beam) { beam.startColor = new Color(1f, 0.65f, 0.2f, pulse * 0.6f); beam.endColor = new Color(1f, 0.65f, 0.2f, 0); }
        }
        private void OnDestroy() { if (material) Destroy(material); }
    }
}
