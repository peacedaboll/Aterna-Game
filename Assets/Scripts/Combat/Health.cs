
using System;
using UnityEngine;

public class Health : MonoBehaviour, IDamageable
{
    [Header("Health")]
    [SerializeField, Min(1f)] private float maxHealth = 100f;
    [SerializeField] private bool destroyOnDeath = false;

    [Header("Training")]
    [SerializeField] private bool countsForTraining = false;

    public float CurrentHealth { get; private set; }
    private float bonusHealth;
    public float MaxHealth => (CompareTag("Player")?DifficultyRules.PlayerHealth(GetComponent<VesperPlayer>()||VesperPlayer.Selected):maxHealth) + bonusHealth;
    public void SetBaseHealth(float value){maxHealth=Mathf.Max(1,value);bonusHealth=0;ResetToFull();}
    public float IncomingDamageScale { get; set; } = 1f;
    public void SetBonusHealth(float value) { if(GetComponent<VesperPlayer>())value=0;float difference = value - bonusHealth; bonusHealth = value; CurrentHealth = Mathf.Clamp(CurrentHealth + Mathf.Max(0,difference),0,MaxHealth); HealthChanged?.Invoke(CurrentHealth,MaxHealth); }
    public bool IsDead { get; private set; }
    public bool CanTakeDamage { get; set; } = true;
    public void ResetToFull() { IsDead = false; immuneUntil = 0; CurrentHealth = MaxHealth; HealthChanged?.Invoke(CurrentHealth, MaxHealth); }

    public event Action<float, float> HealthChanged;
    public event Action<float> Damaged;
    public event Action Died;

    private TrainingManager trainingManager;
    private float immuneUntil;
    public bool IsInvulnerable => CompareTag("Player") && !IsDead && Time.time < immuneUntil;

    private void Awake()
    {
        CurrentHealth = MaxHealth;
    }

    private void Start()
    {
        // Scene-loaded difficulty is captured after Awake; start the new chapter at its real maximum.
        if(CompareTag("Player"))CurrentHealth=MaxHealth;
        HealthChanged?.Invoke(CurrentHealth, MaxHealth);

        if (countsForTraining)
            trainingManager = FindObjectOfType<TrainingManager>();
    }

    public void TakeDamage(float damage)
    {
        TryTakeDamage(damage);
    }

    public bool TryTakeDamageFrom(float damage, Vector2 source)
    {
        if(IsDead||!CanTakeDamage||damage<=0||IsInvulnerable)return false;
        var guard=GetComponent<PlayerDefence>();
        if(guard&&guard.TryGuard(source))return false;
        bool hit=TryTakeDamage(damage);var actor=GetComponent<PlayerController>();if(hit&&actor&&!IsDead){float side=Mathf.Sign(transform.position.x-source.x);if(side==0)side=1;actor.ApplyBossKnockback(new Vector2(side*4,2.5f),.12f);}return hit;
    }

    public bool TryTakeDamage(float damage)
    {
        if (IsDead || !CanTakeDamage || damage <= 0f || (CompareTag("Player") && Time.time < immuneUntil))
            return false;
        if (CompareTag("Player")) immuneUntil = Time.time + .65f;

        damage *= IncomingDamageScale;
        var finale=GetComponent<FinalEncounter>();if(finale){damage=finale.LimitDamage(damage);if(damage<=.001f)return false;}
        if(CompareTag("Player"))damage=DifficultyRules.Incoming(damage,this);
        CurrentHealth = Mathf.Max(0f, CurrentHealth - damage);
        if (!CompareTag("Player"))
            if(GetComponent<VesperEncounter>())DistinctEncounterAudio.Cue(false,"hurt");else if(GetComponent<FinalEncounter>()&&GetComponent<FinalEncounter>().kind==3)DistinctEncounterAudio.Cue(true,"hurt");else Aterna.Audio.AternaAudio.At(Aterna.Audio.SoundCue.Hit, transform.position);
        HealthChanged?.Invoke(CurrentHealth, MaxHealth);

        if(CurrentHealth<=0&&finale&&finale.BeginRage()){Damaged?.Invoke(damage);return true;}
        if (CurrentHealth <= 0f)
            Die();
        else
        {
            var cue = CompareTag("Player") ? Aterna.Audio.SoundCue.PlayerHurt :
                GetComponent<Aterna.Arama.AramaBreakable>() ? Aterna.Audio.SoundCue.Break : Aterna.Audio.SoundCue.EnemyHurt;
            if(!GetComponent<VesperEncounter>()&&!(GetComponent<FinalEncounter>()&&GetComponent<FinalEncounter>().kind==3))Aterna.Audio.AternaAudio.At(cue, transform.position);
            Damaged?.Invoke(damage);
        }
        return true;
    }

    public bool KillByHazard(){if(IsDead||!CanTakeDamage)return false;CurrentHealth=0;HealthChanged?.Invoke(0,MaxHealth);Die();return true;}
    public void Heal(float amount)
    {
        if (IsDead || amount <= 0f)
            return;

        CurrentHealth = Mathf.Min(MaxHealth, CurrentHealth + amount);
        HealthChanged?.Invoke(CurrentHealth, MaxHealth);
    }

    private void Die()
    {
        if (IsDead)
            return;

        IsDead = true;
        if(!CompareTag("Player")&&(GetComponent<ClockEnemy>()||GetComponent<Aterna.Arama.AramaEnemy>()||GetComponent<Aterna.Batava.BatavaActor>()||VesperDamage.IsBoss(this))){var hero=GameObject.FindGameObjectWithTag("Player");if(hero&&Vector2.Distance(hero.transform.position,transform.position)<10)hero.GetComponent<RelicTechnique>()?.DefeatedNearby();}
        if (!GetComponent<Aterna.Arama.AramaBoss>())
            Aterna.Audio.AternaAudio.At(CompareTag("Player") ? Aterna.Audio.SoundCue.PlayerDeath : GetComponent<Aterna.Arama.AramaBreakable>() ? Aterna.Audio.SoundCue.Break : Aterna.Audio.SoundCue.EnemyDeath, transform.position);

        if (countsForTraining && trainingManager != null)
            trainingManager.RegisterEnemyKilled();

        Died?.Invoke();

        if (destroyOnDeath)
            Destroy(gameObject);
    }
}
