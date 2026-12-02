using System.Collections;
using UnityEngine;

namespace Aterna.Arama
{
    public sealed partial class AramaBoss
    {
        [Min(1f)] public float deathSeconds = 2.8f;
        public bool DeathAnimationFinished { get; private set; }
        private Coroutine deathRoutine;

        private IEnumerator DeathSequence()
        {
            CurrentAttack = "Death";
            visual.color = normalColor;
            if (grabAnimation) grabAnimation.BeginDeath();
            bool shattered = false, rootsBroken = false;
            for (float elapsed = 0; elapsed < deathSeconds; elapsed += Time.deltaTime)
            {
                float t = elapsed / deathSeconds;
                float alpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - .64f) / .36f));
                if (grabAnimation && grabAnimation.death)
                {
                    grabAnimation.Show("Death", t);
                    grabAnimation.SetDeathAlpha(alpha);
                }
                else visual.color = new Color(normalColor.r, normalColor.g, normalColor.b, alpha);
                if (!shattered && t >= .32f) { shattered = true; ScatterEmbers(24, 2.7f); }
                if (!rootsBroken && t >= .59f) { rootsBroken = true; ScatterEmbers(16, 1.1f); }
                yield return null;
            }
            HideDefeatedBody();
            var step = FindObjectOfType<AramaRootStep>();
            if (step) step.AnnounceReward();
            deathRoutine = null;
        }

        private void ScatterEmbers(int count, float height)
        {
            var sprite = thornSprite ? thornSprite : shockwaveSprite;
            if (!sprite) return;
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("MorGrath harmless dying ember");
                go.transform.SetParent(transform, false);
                go.transform.position = new Vector3(transform.position.x + Random.Range(-1f, 1f), floorY + height + Random.Range(-.4f, .4f), 0);
                go.AddComponent<AramaBossDeathFragment>().Launch(sprite, new Vector2(Random.Range(-2.3f, 2.3f), Random.Range(.8f, 3.4f)));
            }
        }

        private void HideDefeatedBody()
        {
            DeathAnimationFinished = true;
            CurrentAttack = "Defeated";
            if (grabAnimation) grabAnimation.HideDefeated();
            foreach (var art in GetComponentsInChildren<SpriteRenderer>(true)) art.enabled = false;
        }
    }

    public sealed class AramaBossDeathFragment : MonoBehaviour
    {
        private SpriteRenderer art;
        private Vector2 velocity;
        private float age, spin;
        private const float Lifetime = 1.05f;
        public void Launch(Sprite sprite, Vector2 speed)
        {
            art = gameObject.AddComponent<SpriteRenderer>(); art.sprite = sprite; art.sortingOrder = 8;
            transform.localScale = Vector3.one * (Random.Range(.12f, .32f) / Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y));
            transform.rotation = Quaternion.Euler(0, 0, Random.Range(0f, 360f));
            velocity = speed; spin = Random.Range(-240f, 240f);
        }
        private void Update()
        {
            age += Time.deltaTime;
            transform.position += (Vector3)(velocity * Time.deltaTime);
            velocity += Vector2.down * (2.5f * Time.deltaTime);
            transform.Rotate(0, 0, spin * Time.deltaTime);
            art.color = new Color(1f, .8f, .5f, Mathf.Clamp01(1f - age / Lifetime));
            if (age >= Lifetime) Destroy(gameObject);
        }
    }
}
