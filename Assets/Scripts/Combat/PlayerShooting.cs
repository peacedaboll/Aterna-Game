using UnityEngine;

public class PlayerShooting : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private float fireRate = 0.3f;
    [SerializeField] private Transform firePoint;

    [Header("References")]
    [SerializeField] private PlayerEquipment equipment;
    [SerializeField] private GameObject projectilePrefab;

    private Camera mainCamera;
    private float nextFireTime;

    private void Awake()
    {
        mainCamera = Camera.main;
    }

    private void Update()
    {
        if (equipment == null || equipment.currentItem != PlayerEquipment.EquippedItem.Gun) return;

        if (Input.GetMouseButtonDown(0) && Time.time >= nextFireTime)
        {
            Shoot();
        }
    }

    private void Shoot()
    {
        nextFireTime = Time.time + fireRate;

        // ѕолучаем позицию мышки
        Vector3 mousePos = mainCamera.ScreenToWorldPoint(Input.mousePosition);

        // явно приводим к Vector2 дл€ математики
        Vector2 mousePos2D = new Vector2(mousePos.x, mousePos.y);
        Vector2 firePointPos2D = new Vector2(firePoint.position.x, firePoint.position.y);

        // —читаем направление
        Vector2 direction = (mousePos2D - firePointPos2D).normalized;

        GameObject proj = Instantiate(projectilePrefab, firePoint.position, Quaternion.identity);
        Projectile projScript = proj.GetComponent<Projectile>();
        if (projScript != null) projScript.Setup(direction);
    }
}