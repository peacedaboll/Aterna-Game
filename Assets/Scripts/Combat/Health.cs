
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
    public float MaxHealth => maxHealth;
    public bool IsDead { get; private set; }

    public event Action<float, float> HealthChanged;
    public event Action<float> Damaged;
    public event Action Died;

    private TrainingManager trainingManager;

    private void Awake()
    {
        CurrentHealth = maxHealth;
    }

    private void Start()
    {
        HealthChanged?.Invoke(CurrentHealth, MaxHealth);

        if (countsForTraining)
            trainingManager = FindObjectOfType<TrainingManager>();
    }

    public void TakeDamage(float damage)
    {
        if (IsDead || damage <= 0f)
            return;

        CurrentHealth = Mathf.Max(0f, CurrentHealth - damage);
        HealthChanged?.Invoke(CurrentHealth, MaxHealth);

        if (CurrentHealth <= 0f)
            Die();
        else
            Damaged?.Invoke(damage);
    }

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

        if (countsForTraining && trainingManager != null)
            trainingManager.RegisterEnemyKilled();

        Died?.Invoke();

        if (destroyOnDeath)
            Destroy(gameObject);
    }
}
