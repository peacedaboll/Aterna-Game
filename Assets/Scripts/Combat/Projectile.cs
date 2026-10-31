using UnityEngine;

public class Projectile : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private float speed = 15f;
    [SerializeField] private float damage = 15f;
    [SerializeField] private float lifeTime = 2f;

    private Rigidbody2D rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    private void Start()
    {
        Destroy(gameObject, lifeTime);
    }

    public void Setup(Vector2 direction)
    {
        rb.velocity = direction * speed;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.AngleAxis(angle, Vector3.forward);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player")) return; // Не бьем себя

        // 1. ПРОВЕРКА НА РАЗРУШАЕМУЮ СТЕНУ
        DestructibleWall wall = other.GetComponentInParent<DestructibleWall>();
        if (wall != null)
        {
            wall.DestroyWall();
            Destroy(gameObject); // Уничтожаем пулю
            return; // Выходим, чтобы не проверять дальше
        }

        // 2. ПРОВЕРКА НА ВРАГА
        Health health = other.GetComponentInParent<Health>();
        if (health != null)
        {
            health.TakeDamage(damage);
        }

        // Если во что-то попали (стена, враг) — пуля исчезает
        Destroy(gameObject);
    }
}