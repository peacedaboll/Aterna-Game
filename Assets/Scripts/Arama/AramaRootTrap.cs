using UnityEngine;

namespace Aterna.Arama
{
    [RequireComponent(typeof(AramaHazard))]
    public sealed class AramaRootTrap : MonoBehaviour
    {
        public SpriteRenderer visual;
        public float restDuration = 1.8f;
        public float warningDuration = 0.7f;
        public float activeDuration = 0.8f;
        private AramaHazard hazard;
        private Collider2D hitbox;
        private Vector3 fullScale;
        private Vector3 fullPosition;
        private Color normalColor;
        private float clock; private bool wasWarning, wasActive;
        public bool IsActive => hazard && hazard.armed;

        private void Awake()
        {
            hazard = GetComponent<AramaHazard>();
            hitbox = GetComponent<Collider2D>();
            if (visual) { fullScale = visual.transform.localScale; fullPosition = visual.transform.localPosition; normalColor = visual.color; }
            ApplyPhase();
        }

        private void OnEnable() { clock = 0f; if (hazard) ApplyPhase(); }
        private void Update() { clock += Time.deltaTime; ApplyPhase(); }

        private void ApplyPhase()
        {
            float rest = Mathf.Max(0.1f, restDuration);
            float warning = Mathf.Max(0.2f, warningDuration);
            float phase = Mathf.Repeat(clock, rest + warning + Mathf.Max(0.1f, activeDuration));
            bool warn = phase >= rest && phase < rest + warning;
            hazard.armed = phase >= rest + warning;
            if (warn && !wasWarning) Aterna.Audio.AternaAudio.At(Aterna.Audio.SoundCue.TrapWarning, transform.position);
            if (hazard.armed && !wasActive) Aterna.Audio.AternaAudio.At(Aterna.Audio.SoundCue.TrapRise, transform.position);
            wasWarning = warn; wasActive = hazard.armed;
            hitbox.enabled = hazard.armed;
            if (!visual) return;
            float growth = hazard.armed ? 1f : warn ? 0.3f : 0.12f;
            visual.transform.localScale = new Vector3(fullScale.x, fullScale.y * growth, fullScale.z);
            visual.transform.localPosition = fullPosition - Vector3.up *
                (visual.sprite.bounds.size.y * fullScale.y * (1f - growth) * 0.5f);
            visual.color = warn ? new Color(1f, 0.65f, 0.2f, 1f) : normalColor;
        }
    }
}
