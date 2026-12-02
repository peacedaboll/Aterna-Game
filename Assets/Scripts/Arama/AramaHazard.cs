using System.Collections.Generic;
using UnityEngine;

namespace Aterna.Arama
{
    [RequireComponent(typeof(Collider2D))]
    public sealed class AramaHazard : MonoBehaviour
    {
        public float damage = 1f;
        public float hitInterval = 1f;
        public bool armed = true;
        public AramaBoss bossOwner;
        private readonly Dictionary<Health, float> nextHits = new Dictionary<Health, float>();
        private readonly Collider2D[] overlaps = new Collider2D[16];
        private Collider2D shape;

        private void Awake() { shape = GetComponent<Collider2D>(); }
        private void FixedUpdate()
        {
            if (!armed || !shape.enabled || Time.timeScale <= 0f) return;
            // Sleeping players may not receive OnTriggerStay callbacks. Query the real shape too.
            int count = shape.OverlapCollider(new ContactFilter2D().NoFilter(), overlaps);
            for (int i = 0; i < count; i++) TryHit(overlaps[i]);
        }

        private void OnTriggerEnter2D(Collider2D other) { TryHit(other); }
        private void OnTriggerStay2D(Collider2D other) { TryHit(other); }

        public bool TryHit(Collider2D other)
        {
            if (!armed || Time.timeScale <= 0f || !other) return false;
            var health = other.GetComponentInParent<Health>();
            if (!health || !health.CompareTag("Player") || health.IsDead) return false;
            if (nextHits.TryGetValue(health, out float next) && Time.time < next) return false;
            nextHits[health] = Time.time + Mathf.Max(0.05f, hitInterval);
            if (bossOwner) return bossOwner.TryDamagePlayer(damage, Vector2.zero);
            return DifficultyRules.Hazard(health);
        }

        private void OnDisable() { nextHits.Clear(); }
    }
}
