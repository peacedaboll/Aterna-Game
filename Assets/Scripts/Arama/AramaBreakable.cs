using UnityEngine;

namespace Aterna.Arama
{
    [RequireComponent(typeof(Health))]
    public sealed class AramaBreakable : MonoBehaviour
    {
        public SpriteRenderer visual;
        private Health health;
        private Color normalColor;
        private float flash;

        private void Awake() { health = GetComponent<Health>(); if (visual) normalColor = visual.color; }
        private void OnEnable()
        {
            if (!health) health = GetComponent<Health>();
            health.Damaged += OnDamaged;
            health.Died += OnDied;
        }
        private void OnDisable() { if (health) { health.Damaged -= OnDamaged; health.Died -= OnDied; } }
        private void OnDamaged(float amount) { flash = 0.15f; }
        private void OnDied()
        {
            foreach (var collider in GetComponentsInChildren<Collider2D>()) collider.enabled = false;
            if (visual) visual.enabled = false;
        }
        private void Update()
        {
            flash = Mathf.Max(0f, flash - Time.deltaTime);
            if (visual) visual.color = flash > 0f ? new Color(1f, 0.65f, 0.3f) : normalColor;
        }
    }
}
