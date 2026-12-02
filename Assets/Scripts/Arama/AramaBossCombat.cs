using System.Collections;
using UnityEngine;

namespace Aterna.Arama
{
    public sealed partial class AramaBoss
    {
        public Sprite thornSprite;
        public float throwSpeed = 12f;
        public float throwMomentumSeconds = 0.6f;
        public bool IsEnraged => health && health.CurrentHealth <= health.MaxHealth * 0.5f;
        public bool IsDesperate => health && health.CurrentHealth <= health.MaxHealth * 0.25f;
        public float CurrentWarningSeconds => Mathf.Max(0.7f, warningTime * (IsDesperate ? 0.68f : IsEnraged ? 0.8f : 1f));
        public float CurrentRecoverySeconds => IsDesperate ? 0.95f : IsEnraged ? 1.25f : 2f;
        public string CurrentAttack { get; private set; } = "Idle";
        public int IntrusionCount { get; private set; }
        public bool RetaliationPending { get; private set; }
        private Collider2D bodyShape;
        private readonly Collider2D[] bodyOverlaps = new Collider2D[16];
        private float nextPlayerHit, attackFacing = -1f;
        private bool rageAnnounced;
        private bool intrusionAccepted;
        private float outsideBodyTime;

        private void FixedUpdate()
        {
            if (!IsEngaged || IsDefeated || !bodyShape || !bodyShape.enabled) return;
            var playerShape = player ? player.GetComponent<Collider2D>() : null;
            // The antler/crown space is not a safe perch even above the torso hurtbox.
            bool aboveCrown = playerShape && Mathf.Abs(playerShape.bounds.center.x - bodyShape.bounds.center.x) < 1.65f &&
                playerShape.bounds.min.y >= bodyShape.bounds.max.y - 0.15f && playerShape.bounds.min.y < floorY + 6.2f;
            bool intruding = aboveCrown;
            int count = bodyShape.OverlapCollider(new ContactFilter2D().NoFilter(), bodyOverlaps);
            for (int i = 0; i < count; i++)
            {
                if (bodyOverlaps[i].GetComponentInParent<Health>() != playerHealth) continue;
                intruding = true;
                break;
            }
            if (!intruding)
            {
                outsideBodyTime += Time.fixedDeltaTime;
                if (outsideBodyTime >= .25f) intrusionAccepted = false;
                return;
            }
            outsideBodyTime = 0f;
            PunishIntrusion();
        }

        private void PunishIntrusion()
        {
            // A prolonged overlap is one mistake, not a new offence every .8 s.
            // Staying inside still hurts, but cannot silently escalate to 6/7 HP.
            int offence = intrusionAccepted ? 1 : IntrusionCount + 1;
            float damage = offence == 1 ? (IsEnraged ? 2f : 1f) : offence == 2 ? (IsEnraged ? 5f : 4f) : (IsEnraged ? 7f : 6f);
            float delta = player.position.x - transform.position.x;
            float side = Mathf.Abs(delta) < .1f ? attackFacing : Mathf.Sign(delta);
            float momentum = offence == 1 ? .3f : .55f;
            float room = side < 0 ? player.position.x - arenaLeft - 1.1f : arenaRight - player.position.x - 1.1f;
            float speed = Mathf.Min(offence == 1 ? 10f : 15f, Mathf.Max(4f, room / momentum));
            if (!TryDamagePlayer(damage, new Vector2(side * speed, offence == 1 ? 5f : 7f), momentum)) return;
            if (!intrusionAccepted)
            {
                IntrusionCount = offence;
                var hud=FindObjectOfType<PlayerHUD>();if(hud)hud.ShowNotification(offence==1?RootwaysText.Pick("",""):RootwaysText.Pick("",""));
                if (offence >= 2) RetaliationPending = true;
                intrusionAccepted = true;
            }
        }

        // Shared boss-only grace period prevents several overlapping attack colliders from
        // deleting all ten HP in one frame. The boss remains vulnerable during every tell.
        public bool TryDamagePlayer(float damage, Vector2 knockback, float momentumSeconds = .3f)
        {
            if (!IsEngaged || IsDefeated || Time.timeScale <= 0 || Time.time < nextPlayerHit ||
                !playerHealth || playerHealth.IsDead || !playerHealth.CanTakeDamage) return false;
            var control = player.GetComponent<PlayerController>();
            if (control && control.IsControlLocked) return false;
            if (!playerHealth.TryTakeDamageFrom(damage,transform.position)) return false;
            nextPlayerHit = Time.time + 0.8f;
            if (control && knockback.sqrMagnitude > 0f) control.ApplyBossKnockback(knockback, momentumSeconds);
            return true;
        }

        private void Track(GameObject attack)
        {
            attacks.RemoveAll(a => !a);
            attacks.Add(attack);
        }

        private IEnumerator AnimateRecovery(string phase)
        {
            for (float elapsed = 0; elapsed < 0.32f; elapsed += Time.deltaTime)
            {
                if (grabAnimation) grabAnimation.Show(phase, 0.52f + elapsed / 0.32f * 0.47f);
                yield return null;
            }
            if (grabAnimation) grabAnimation.ResetPose();
        }

        private IEnumerator ThornVolley(Vector2 aim)
        {
            int count = IsEnraged ? 5 : 3;
            int bursts = IsDesperate ? 2 : 1;
            Vector2 source = new Vector2(transform.position.x + attackFacing * 2.3f, floorY + 2.4f);
            for (int burst = 0; burst < bursts; burst++)
            {
                if (grabAnimation) grabAnimation.Show("Cast", 0.65f);
                Aterna.Audio.AternaAudio.Play(Aterna.Audio.SoundCue.BossWave);
                for (int i = 0; i < count; i++)
                {
                    Vector2 direction = Quaternion.Euler(0, 0, (i - (count - 1) * 0.5f) * 14f) * aim;
                    SpawnThorn(source, direction * (IsEnraged ? 9f : 7f), IsEnraged ? 3f : 2f);
                }
                if (burst + 1 < bursts) yield return new WaitForSeconds(0.24f);
            }
        }

        private void SpawnThorn(Vector2 origin, Vector2 velocity, float damage)
        {
            var shot = new GameObject("MorGrath thorn projectile");
            shot.transform.position = origin;
            shot.AddComponent<AramaBossProjectile>().Launch(this, thornSprite ? thornSprite : shockwaveSprite, velocity, damage);
            Track(shot);
        }

        private IEnumerator SkyRain()
        {
            int count = IsEnraged ? 5 : 3;
            float spacing = 3.2f;
            float margin = (count - 1) * 0.5f * spacing + 1f;
            float center = Mathf.Clamp(player.position.x, arenaLeft + margin, arenaRight - margin);
            float warning = IsDesperate ? 0.75f : 1f;
            float[] lanes = new float[count];
            for (int i = 0; i < count; i++)
            {
                lanes[i] = center + (i - (count - 1) * 0.5f) * spacing;
                Marker(new Vector2(lanes[i], floorY + 0.08f), 1.05f, warning + 1.1f, true);
            }
            // Lanes are locked here; the markers do not chase the player's dodge.
            yield return new WaitForSeconds(warning);
            Aterna.Audio.AternaAudio.Play(Aterna.Audio.SoundCue.BossStrike);
            for (int i = 0; i < lanes.Length; i++)
                SpawnThorn(new Vector2(lanes[i], floorY + 9f), Vector2.down * (IsEnraged ? 11f : 9f), IsEnraged ? 3f : 2f);
        }

        private void Marker(Vector2 position, float width, float lifetime, bool sky = false)
        {
            var go = new GameObject(sky ? "MorGrath sky lane warning" : "MorGrath ground warning");
            go.transform.position = position;
            go.AddComponent<AramaBossTelegraph>().Setup(width, lifetime, sky);
            Track(go);
        }

        private void SlamMarker(float side, float duration)
        {
            Marker(new Vector2(transform.position.x + side * 3.6f, floorY + 0.08f), 5f, duration);
        }

        private void GroundSlam(float side)
        {
            Aterna.Audio.AternaAudio.Play(Aterna.Audio.SoundCue.BossStrike);
            Strike(new Vector2(transform.position.x + side * 3.6f, floorY + 1.1f), new Vector2(5f, 2.2f), IsEnraged ? 3f : 2f);
            Marker(new Vector2(transform.position.x + side * 3.6f, floorY + 0.1f), 5f, 0.3f);
        }

        private void Strike(Vector2 position, Vector2 size, float damage)
        {
            var go = new GameObject("MorGrath slam impact"); go.transform.position = position;
            go.AddComponent<AramaBossStrikeZone>().Setup(this, size, damage);
            Track(go);
        }

        private IEnumerator RageCall()
        {
            CurrentAttack = "Rage";
            float warning = 1.2f;
            Marker(new Vector2(transform.position.x, floorY + 0.08f), 7f, warning);
            Aterna.Audio.AternaAudio.Play(Aterna.Audio.SoundCue.BossWarning);
            for (float elapsed = 0; elapsed < warning; elapsed += Time.deltaTime)
            {
                if (grabAnimation) grabAnimation.Show("Roar", elapsed / warning);
                yield return null;
            }
            Strike(new Vector2(transform.position.x, floorY + 1.5f), new Vector2(7f, 3f), 2f);
            Aterna.Audio.AternaAudio.Play(Aterna.Audio.SoundCue.BossStrike);
            yield return AnimateRecovery("Roar");
        }

        private IEnumerator RepelIntruder()
        {
            RetaliationPending = false;
            CurrentAttack = "Rebuke";
            float tell = IsEnraged ? .8f : 1f;
            Marker(new Vector2(transform.position.x, floorY + .08f), 8.4f, tell);
            Aterna.Audio.AternaAudio.Play(Aterna.Audio.SoundCue.BossWarning);
            for (float elapsed = 0; elapsed < tell; elapsed += Time.deltaTime)
            {
                if (grabAnimation) grabAnimation.Show("Roar", elapsed / tell);
                yield return null;
            }
            Aterna.Audio.AternaAudio.Play(Aterna.Audio.SoundCue.BossStrike);
            Strike(new Vector2(transform.position.x, floorY + 3.5f), new Vector2(8.4f, 7f), IsEnraged ? 5f : 4f);
            for (int i = 0; i < 7; i++)
            {
                float angle = i * Mathf.PI / 6f;
                SpawnThorn(new Vector2(transform.position.x, floorY + 2.6f),
                    new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (IsEnraged ? 10f : 8f), IsEnraged ? 4f : 3f);
            }
            yield return AnimateRecovery("Roar");
        }
    }
}
