using UnityEngine;

public class CameraFollow2D : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform target;
    [SerializeField, Min(0.01f)] private float smoothSpeed = 5f;
    [SerializeField] private Vector3 offset = new Vector3(0f, 1f, -10f);
    [SerializeField, Min(0f)] private float lookAhead = 1.5f;

    [Header("Vertical lock")]
    [Tooltip("≈сли выключено Ч камера не двигаетс€ по Y (не прыгает вместе с игроком).")]
    [SerializeField] private bool followY = false;
    [Tooltip("‘иксированна€ высота камеры, когда followY = false.")]
    [SerializeField] private float lockedY = 1f;
    [Tooltip("Ѕрать lockedY из стартовой позиции камеры в Awake (перебивает значение lockedY).")]
    [SerializeField] private bool autoYFromStart = true;

    [Header("Horizontal bounds (кра€ фона)")]
    [Tooltip("¬ключи, только если реально нужны кра€ фона. »наче камера упрЄтс€ и перестанет следовать.")]
    [SerializeField] private bool clampX = false;
    [SerializeField] private float minX = -10f;
    [SerializeField] private float maxX = 50f;

    [Tooltip("≈сли игрок вышел за границы Ч разрешить камере всЄ равно следовать (страховка от 'камера застр€ла').")]
    [SerializeField] private bool followOutsideBounds = true;

    private float facingDirection = 1f;
    public float? AreaHeightOverride { get; set; }
    public float? AreaXOverride { get; set; }

    private void Awake()
    {
        if (!followY && autoYFromStart)
            lockedY = transform.position.y;
    }

    private void LateUpdate()
    {
        if (target == null)
            return;

        // --- Ќаправление взгл€да ---
        float horizontal = Input.GetAxisRaw("Horizontal");
        if (horizontal > 0.01f) facingDirection = 1f;
        else if (horizontal < -0.01f) facingDirection = -1f;

        // --- X ---
        float targetX = target.position.x + offset.x + facingDirection * lookAhead;

        if (clampX)
        {
            // —траховка: если цель уже вне границ Ч не зажимаем камеру намертво,
            // иначе она "отцепитс€" от игрока.
            bool targetOutside = target.position.x < minX || target.position.x > maxX;
            if (!(followOutsideBounds && targetOutside))
                targetX = Mathf.Clamp(targetX, minX, maxX);
        }

        // --- Y ---
        if(AreaXOverride.HasValue)targetX=AreaXOverride.Value;
        float targetY = followY
            ? target.position.y + offset.y
            : lockedY;

        if (AreaHeightOverride.HasValue) targetY = AreaHeightOverride.Value;
        Vector3 desiredPosition = new Vector3(
            targetX,
            targetY,
            transform.position.z
        );

        // Ёкспоненциальное сглаживание Ч не зависит от FPS
        float t = 1f - Mathf.Exp(-smoothSpeed * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, desiredPosition, t);
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        if (!clampX) return;
        Gizmos.color = Color.yellow;
        float z = transform.position.z;
        Gizmos.DrawLine(new Vector3(minX, -50f, z), new Vector3(minX, 50f, z));
        Gizmos.DrawLine(new Vector3(maxX, -50f, z), new Vector3(maxX, 50f, z));
    }
#endif
}