using UnityEngine;

public class PlayerGrapple : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField, Min(0f)] private float maxDistance = 12f;
    [SerializeField, Min(0f)] private float pullSpeed = 20f;
    [SerializeField] private LayerMask grappleLayer;

    [Header("References")]
    [SerializeField] private PlayerEquipment equipment;
    [SerializeField] private LineRenderer lineRenderer;

    private Rigidbody2D rb;
    private Camera mainCamera;
    private bool isGrappling = false;
    private Vector2 grapplePoint;
    private float originalGravity;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        mainCamera = Camera.main;
        originalGravity = rb.gravityScale; // Запоминаем твою гравитацию (например, 3)

        if (lineRenderer != null)
            lineRenderer.enabled = false;
    }

    private void Update()
    {
        if (equipment == null || equipment.currentItem != PlayerEquipment.EquippedItem.GrappleHook)
            return;

        // Если мы уже летим, нажатие ПРОБЕЛА или ЛКМ отцепит нас
        if (isGrappling)
        {
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0))
            {
                StopGrapple();
                return;
            }
        }

        // Выстрел крюком (только если еще не летим)
        if (!isGrappling && Input.GetMouseButtonDown(0))
        {
            Vector3 mousePos = mainCamera.ScreenToWorldPoint(Input.mousePosition);
            mousePos.z = 0f;
            Vector2 direction = (mousePos - transform.position).normalized;
            RaycastHit2D hit = Physics2D.Raycast(transform.position, direction, maxDistance, grappleLayer);

            if (hit.collider != null)
            {
                StartGrapple(hit.point);
            }
        }
    }

    private void FixedUpdate()
    {
        if (isGrappling)
        {
            // Тянем к точке
            Vector2 direction = (grapplePoint - (Vector2)transform.position).normalized;
            rb.velocity = direction * pullSpeed;

            // Обновляем веревку
            if (lineRenderer != null)
                lineRenderer.SetPosition(1, transform.position);

            // Если мы долетели (дистанция стала меньше 2 метров) - отцепляемся
            // 2 метра - это безопасное расстояние, чтобы не врезаться в стену намертво
            if (Vector2.Distance(transform.position, grapplePoint) < 2f)
            {
                StopGrapple();
            }
        }
    }

    private void StartGrapple(Vector2 point)
    {
        isGrappling = true;
        grapplePoint = point;
        rb.gravityScale = 0f;

        if (lineRenderer != null)
        {
            lineRenderer.enabled = true;
            lineRenderer.SetPosition(0, grapplePoint);
            lineRenderer.SetPosition(1, transform.position);
        }
    }

    private void StopGrapple()
    {
        isGrappling = false;
        rb.gravityScale = originalGravity; // Возвращаем гравитацию

        if (lineRenderer != null)
            lineRenderer.enabled = false;
    }
}