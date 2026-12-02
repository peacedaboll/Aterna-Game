using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Aterna.Arama
{
    /// <summary>Hollow Regent encounter, reset on retreat and persisted defeat.</summary>
    [RequireComponent(typeof(Health))]
    public sealed partial class AramaBoss : MonoBehaviour
    {
        public SpriteRenderer visual;
        public GameObject spikePrefab;
        public Sprite shockwaveSprite;
        public float arenaLeft = 179f;
        public float arenaRight = 211f;
        public float floorY = -4.4f;
        public float warningTime = 1.15f;
        public float grabReach = 3.5f;
        public float throwDamage = 2f;
        private Health health;
        public bool IsDefeated { get; private set; }
        private float damageFlash;
        private Transform player;
        private Health playerHealth;
        private Color normalColor;
        private Vector3 visualPosition;
        private Vector3 visualScale;
        private Vector3 encounterHome;
        private Coroutine pattern;
        private AramaBossGrabAnimation grabAnimation;
        private PlayerController grabbedPlayer;
        private readonly List<GameObject> attacks = new List<GameObject>();
        public bool IsEngaged { get; private set; }
        public int AttacksPerformed { get; private set; }

        private void Awake()
        {
            encounterHome = transform.position;
            bodyShape = GetComponent<Collider2D>();
            // Hittable hurtbox, never a platform or grapple anchor.
            if (bodyShape) bodyShape.isTrigger = true;
            grabAnimation = GetComponent<AramaBossGrabAnimation>();
            health = GetComponent<Health>(); health.CanTakeDamage = false; health.Died += Defeat; health.Damaged += OnDamaged;
            normalColor = visual.color; visualPosition = visual.transform.localPosition;
            visualScale = visual.transform.localScale;
        }
        private void Start()
        {
            foreach (var candidate in GameObject.FindGameObjectsWithTag("Player"))
                if (candidate.scene == gameObject.scene)
                { player = candidate.transform; playerHealth = candidate.GetComponent<Health>(); break; }
        }
        private void Update()
        {
            if (IsDefeated) return;
            if (AramaProgress.BossDefeated) { SetDefeatedVisual(); return; }
            bool inside = player && (!playerHealth || !playerHealth.IsDead) &&
                player.position.x >= arenaLeft && player.position.x <= arenaRight && player.position.y > -7.5f;
            inside=inside||(IsEngaged&&playerHealth&&!playerHealth.IsDead);health.CanTakeDamage = inside;
            damageFlash = Mathf.Max(0, damageFlash - Time.deltaTime);
            visual.color = damageFlash > 0 ? new Color(1f,.22f,.22f) : normalColor;
            if (inside && !IsEngaged) { IsEngaged = true; pattern = StartCoroutine(Pattern()); }
            else if (!inside && IsEngaged) ResetEncounter();
            if (grabAnimation && !IsEngaged) grabAnimation.ShowLivingIdle(Time.time, -1f, false);
        }
        private IEnumerator Pattern()
        {
            yield return new WaitForSeconds(1f);
            int turn = 0;
            while (IsEngaged)
            {
                if (RetaliationPending) yield return RepelIntruder();
                if (IsEnraged && !rageAnnounced)
                {
                    rageAnnounced = true;
                    yield return RageCall();
                }
                int attack = turn++ % 6;
                CurrentAttack = attack == 0 ? "Roots" : attack == 1 ? "Wave" : attack == 2 ? "Grab" :
                    attack == 3 ? "Volley" : attack == 4 ? "Rain" : "Slam";
                attackFacing = player.position.x < transform.position.x ? -1f : 1f;
                Vector2 aim = ((Vector2)player.position - new Vector2(transform.position.x + attackFacing * 2.3f, floorY + 2.4f)).normalized;
                Aterna.Audio.AternaAudio.Play(Aterna.Audio.SoundCue.BossWarning);
                visual.transform.localScale = Vector3.Scale(visualScale, new Vector3(.96f,1.04f,1));
                visual.transform.localPosition = visualPosition + Vector3.up * 0.18f;
                float tell = CurrentWarningSeconds;
                if (attack == 5) SlamMarker(attackFacing, tell);
                if (grabAnimation)
                {
                    grabAnimation.Face(attackFacing);
                    float elapsed = 0f;
                    while (elapsed < tell)
                    {
                        string pose = attack == 2 ? "Anticipation" : attack == 4 ? "Roar" : attack == 5 ? "Slam" : "Cast";
                        grabAnimation.Show(pose, elapsed / tell * (attack == 2 ? 1f : 0.44f));
                        yield return null;
                        elapsed += Time.deltaTime;
                    }
                }
                else yield return new WaitForSeconds(tell);
                visual.color = normalColor;
                visual.transform.localPosition = visualPosition;
                visual.transform.localScale = Vector3.Scale(visualScale, new Vector3(1.06f, 0.94f, 1f));
                if (attack == 2)
                    yield return GrabAndThrow();
                else if (attack == 0)
                    RootStrike();
                else if (attack == 1) { Wave(attackFacing); if (IsEnraged) Wave(-attackFacing); }
                else if (attack == 3) yield return ThornVolley(aim);
                else if (attack == 4) yield return SkyRain();
                else GroundSlam(attackFacing);
                if (attack != 2) yield return AnimateRecovery(attack == 5 ? "Slam" : attack == 4 ? "Roar" : "Cast");
                AttacksPerformed++;
                CurrentAttack = "Recovery";
                visual.transform.localScale = visualScale;
                float recovery = CurrentRecoverySeconds;
                for (float elapsed = 0f; elapsed < recovery; elapsed += Time.deltaTime)
                {
                    // Commit attacks from a stationary position; take a short,
                    // readable step only after the attack has finished.
                    float side = player.position.x < transform.position.x ? -1f : 1f;
                    bool walking = elapsed > .45f && elapsed < recovery - .2f &&
                        Mathf.Abs(player.position.x - transform.position.x) > 4.5f &&
                        Mathf.Abs(player.position.y - floorY) < 4f;
                    float destination = Mathf.Clamp(player.position.x - side * 4.5f,
                        Mathf.Max(arenaLeft + 3f, encounterHome.x - 4f),
                        Mathf.Min(arenaRight - 3f, encounterHome.x + 4f));
                    float next = Mathf.MoveTowards(transform.position.x, destination,
                        (IsEnraged ? 1.4f : 1f) * Time.deltaTime);
                    walking &= Mathf.Abs(next - transform.position.x) > .00001f;
                    if (walking) transform.position = new Vector3(next, encounterHome.y, encounterHome.z);
                    if (grabAnimation)
                    {
                        if (walking) grabAnimation.ShowPursuit(Time.time, side, IsEnraged);
                        else grabAnimation.ShowLivingIdle(Time.time, side, IsEnraged);
                    }
                    yield return null;
                }
            }
        }
        private IEnumerator GrabAndThrow()
        {
            grabbedPlayer = player ? player.GetComponent<PlayerController>() : null;
            // Grabbing is a close-range attack, not an arena-wide teleport.
            if (!grabbedPlayer || !playerHealth || playerHealth.IsDead ||
                Mathf.Abs(player.position.x - transform.position.x) > grabReach ||
                Mathf.Abs(player.position.y - (floorY + 1.1f)) > 2f)
            {
                grabbedPlayer = null;
                // A dodged grab has a recovery, not an unannounced replacement attack.
                yield return AnimateRecovery("Anticipation");
                yield break;
            }

            float direction = player.position.x < transform.position.x ? -1f : 1f;
            if (grabAnimation) grabAnimation.Face(direction);
            var playerShape = player.GetComponent<Collider2D>();
            var bossShape = GetComponent<Collider2D>();
            // Place the entire player collider outside the boss and above the floor.
            float separation = bossShape.bounds.extents.x + playerShape.bounds.extents.x + 0.15f;
            Vector2 offset = (Vector2)playerShape.bounds.center - (Vector2)player.position;
            Vector2 holdPosition = new Vector2(bossShape.bounds.center.x + direction * separation - offset.x,
                floorY + playerShape.bounds.extents.y + 0.1f - offset.y);
            if (!grabbedPlayer.BeginBossGrab(holdPosition))
            {
                grabbedPlayer = null;
                yield return AnimateRecovery("Anticipation");
                yield break;
            }

            visual.transform.localScale = Vector3.Scale(visualScale, new Vector3(1.14f, 0.84f, 1f));
            visual.transform.localPosition = visualPosition + Vector3.up * 0.15f;
            float holdDuration = grabAnimation ? grabAnimation.holdSeconds : 0.55f;
            float heldTime = 0f;
            while (heldTime < holdDuration)
            {
                if (!grabbedPlayer || !playerHealth || playerHealth.IsDead) break;
                float t = Mathf.Clamp01(heldTime / holdDuration);
                if (grabAnimation)
                {
                    grabAnimation.Show("Hold", t);
                    // Keep the body outside the boss while its hand lifts the captive.
                    float lift = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.18f) / 0.7f));
                    grabbedPlayer.MoveDuringBossGrab(holdPosition + Vector2.up * (lift * 2.6f));
                    grabAnimation.BindRoots(playerShape);
                }
                yield return null;
                heldTime += Time.deltaTime;
            }

            var grabbedHealth = grabbedPlayer ? grabbedPlayer.GetComponent<Health>() : null;
            if (grabbedPlayer && grabbedHealth && !grabbedHealth.IsDead)
            {
                float throwDirection = Mathf.Sign(grabbedPlayer.transform.position.x - transform.position.x);
                if (throwDirection == 0f) throwDirection = direction;
                float room = throwDirection < 0 ? player.position.x - arenaLeft - 1.1f : arenaRight - player.position.x - 1.1f;
                float speed = Mathf.Min(throwSpeed, Mathf.Max(4f, room / throwMomentumSeconds));
                grabbedPlayer.ReleaseFromBoss(new Vector2(throwDirection * speed, 7f),
                    throwDamage + (IsEnraged ? 1f : 0f), throwMomentumSeconds);
                nextPlayerHit = Time.time + 0.8f;
                Aterna.Audio.AternaAudio.Play(Aterna.Audio.SoundCue.BossStrike);
            }
            grabbedPlayer = null;
            if (grabAnimation)
            {
                grabAnimation.ReleaseRoots();
                float elapsed = 0f;
                while (elapsed < grabAnimation.recoverySeconds)
                {
                    grabAnimation.Show("Throw", elapsed / grabAnimation.recoverySeconds);
                    yield return null;
                    elapsed += Time.deltaTime;
                }
                grabAnimation.ResetPose();
            }
            if (visual)
            {
                visual.transform.localScale = visualScale;
                visual.transform.localPosition = visualPosition;
            }
        }
        private void RootStrike()
        {
            Aterna.Audio.AternaAudio.Play(Aterna.Audio.SoundCue.BossStrike); float center = Mathf.Clamp(player.position.x, arenaLeft + 3f, arenaRight - 3f);
            for (int i = -1; i <= 1; i++)
            {
                var root = Instantiate(spikePrefab, new Vector3(center + i * 3f, floorY, 0f), Quaternion.identity);
                var trap = root.GetComponent<AramaRootTrap>();
                var hazard = root.GetComponent<AramaHazard>();
                hazard.bossOwner = this; hazard.damage = IsEnraged ? 2f : 1f;
                trap.restDuration = 0.1f; trap.warningDuration = 0.9f; trap.activeDuration = 0.65f;
                attacks.Add(root); Destroy(root, 1.8f);
            }
            attacks.RemoveAll(a => !a);
        }
        private void Wave(float direction = 0f)
        {
            Aterna.Audio.AternaAudio.Play(Aterna.Audio.SoundCue.BossWave); var wave = new GameObject("Regent — ground shockwave");
            if (direction == 0f) direction = player.position.x < transform.position.x ? -1f : 1f;
            wave.transform.position = new Vector3(transform.position.x + direction * 2.5f, floorY + 0.5f, 0f);
            var body = wave.AddComponent<Rigidbody2D>(); body.bodyType = RigidbodyType2D.Kinematic;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            var shape = wave.AddComponent<CircleCollider2D>(); shape.isTrigger = true; shape.radius = 0.45f;
            var sr = wave.AddComponent<SpriteRenderer>(); sr.sprite = shockwaveSprite; sr.sortingOrder = 4;
            wave.transform.localScale = Vector3.one * (0.95f / shockwaveSprite.bounds.size.y);
            // Keep physics size independent of texture resolution.
            shape.radius = 0.45f / wave.transform.localScale.x;
            var hazard = wave.AddComponent<AramaHazard>(); hazard.damage = IsEnraged ? 2f : 1f; hazard.bossOwner = this;
            var motion = wave.AddComponent<AramaShockwave>();
            motion.speed = direction * (IsEnraged ? 7f : 5f);
            motion.lifetime = 5f;
            attacks.Add(wave); attacks.RemoveAll(a => !a);
        }
        private void ResetEncounter()
        {
            if (!IsDefeated) transform.position = encounterHome;
            intrusionAccepted = false; outsideBodyTime = 0f;
            RetaliationPending = false;
            CurrentAttack = "Idle"; rageAnnounced = false; nextPlayerHit = 0f;
            if (grabAnimation) grabAnimation.ResetPose();
            IsEngaged = false;
            if (grabbedPlayer) grabbedPlayer.CancelBossGrab();
            grabbedPlayer = null;
            if (health && !IsDefeated && !health.IsDead) health.ResetToFull();
            if (pattern != null) StopCoroutine(pattern);
            foreach (var attack in attacks) if (attack) Destroy(attack);
            attacks.Clear();
            visual.color = normalColor;
            visual.transform.localPosition = visualPosition;
            visual.transform.localScale = visualScale;
        }
        private void OnDamaged(float amount) { damageFlash = .13f; }
        private void Defeat()
        {
            IsDefeated = true;
            ResetEncounter();
            Aterna.Audio.AternaAudio.Play(Aterna.Audio.SoundCue.BossDeath); AramaProgress.DefeatBoss();
            health.CanTakeDamage = false;
            foreach (var shape in GetComponents<Collider2D>()) shape.enabled = false;
            deathRoutine = StartCoroutine(DeathSequence());
        }
        private void SetDefeatedVisual()
        {
            IsDefeated = true; IsEngaged = false; health.CanTakeDamage = false;
            foreach (var shape in GetComponents<Collider2D>()) shape.enabled = false;
            HideDefeatedBody();
            var step = FindObjectOfType<AramaRootStep>();
            if (step) step.AnnounceReward();
        }
        private void OnDestroy() { if (health) { health.Died -= Defeat; health.Damaged -= OnDamaged; } }
        private void OnDisable()
        {
            if (deathRoutine != null) { StopCoroutine(deathRoutine); deathRoutine = null; }
            if (IsDefeated) HideDefeatedBody();
            else if (visual) ResetEncounter();
        }
    }
}
