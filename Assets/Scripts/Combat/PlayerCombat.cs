using System.Collections;
using UnityEngine;

public class PlayerCombat : MonoBehaviour
{
    [Header("Attack")]
    [SerializeField] private float damage = 25f;
    [SerializeField] private float attackCooldown = 0.6f;
    [SerializeField] private float hitDelay = 0.15f;

    [Header("Hit Detection")]
    [SerializeField] private Transform attackPoint;
    [SerializeField] private Vector2 attackSize = new Vector2(1.2f, 1f);
    [SerializeField] private LayerMask targetLayers;

    [Header("Animation")]
    [SerializeField] private Animator animator;
    [SerializeField] private string attackTrigger = "Attack";

    [Header("Equipment")]
    [SerializeField] private PlayerEquipment equipment; // —сылка на инвентарь

    private float nextAttackTime;
    private bool isAttacking;
    private bool isFacingRight = true;

    private void Awake()
    {
        if (animator == null)
            animator = GetComponent<Animator>();
    }

    private void Update()
    {
        // ќтслеживаем направление дл€ атаки
        float horizontal = Input.GetAxisRaw("Horizontal");
        if (horizontal > 0.01f) isFacingRight = true;
        else if (horizontal < -0.01f) isFacingRight = false;

        if (Input.GetMouseButtonDown(0))
        {
            // Ѕьем “ќЋ№ ќ если в руках меч (или если скрипта инвентар€ нет, дл€ страховки)
            if (equipment == null || equipment.currentItem == PlayerEquipment.EquippedItem.Sword)
            {
                TryAttack();
            }
        }
    }

    private void TryAttack()
    {
        if (isAttacking || Time.time < nextAttackTime)
            return;

        nextAttackTime = Time.time + attackCooldown;
        StartCoroutine(AttackRoutine());
    }

    private IEnumerator AttackRoutine()
    {
        isAttacking = true;

        if (animator != null)
            animator.SetTrigger(attackTrigger);

        yield return new WaitForSeconds(hitDelay);

        DealDamage();
        isAttacking = false;
    }

    private void DealDamage()
    {
        if (attackPoint == null)
            return;

        Collider2D[] hits = Physics2D.OverlapBoxAll(
            attackPoint.position,
            attackSize,
            0f,
            targetLayers
        );

        foreach (Collider2D hit in hits)
        {
            if (hit.transform.root == transform.root)
                continue;

            Health health = hit.GetComponentInParent<Health>();

            if (health != null)
                health.TakeDamage(damage);
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (attackPoint == null)
            return;

        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(attackPoint.position, attackSize);
    }
}