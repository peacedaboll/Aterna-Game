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
    public bool IsGrappling => isGrappling;
    private Vector2 grapplePoint;
    private float originalGravity;
    private Health health;
    private PlayerController controller;
    private readonly RaycastHit2D[] grappleHits = new RaycastHit2D[32];
    public Vector2 GrapplePoint => grapplePoint;
    public float StartedAt {get;private set;} = -100;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        health = GetComponent<Health>();
        controller = GetComponent<PlayerController>();
        if (!equipment) equipment = GetComponent<PlayerEquipment>();
        mainCamera = Camera.main;
        originalGravity = rb.gravityScale; // ���������� ���� ���������� (��������, 3)

        if (lineRenderer != null)
            lineRenderer.enabled = false;
    }

    private void Update()
    {
        if(VesperPlayer.Selected)return;
        if (health && health.IsDead || controller && controller.IsControlLocked)
        {
            if (isGrappling) StopGrapple();
            return;
        }
        if (Time.timeScale <= 0) return;
        if (equipment == null || equipment.currentItem != PlayerEquipment.EquippedItem.GrappleHook)
        {
            if (isGrappling) StopGrapple();
            return;
        }

        // ���� �� ��� �����, ������� ������� ��� ��� ������� ���
        if (isGrappling)
        {
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0))
            {
                StopGrapple();
                return;
            }
        }

        // ������� ������ (������ ���� ��� �� �����)
        if (!isGrappling && Input.GetMouseButtonDown(0))
        {
            Vector3 mousePos = mainCamera.ScreenToWorldPoint(Input.mousePosition);
            mousePos.z = 0f;
            TryStartGrapple(mousePos);
        }
    }

    private void FixedUpdate()
    {
        if (isGrappling)
        {
            if(VesperPlayer.Selected){StopGrapple();return;}
        if (health && health.IsDead || controller && controller.IsControlLocked) { StopGrapple(); return; }
            // ����� � �����
            Vector2 direction = (grapplePoint - (Vector2)transform.position).normalized;
            rb.velocity = direction * pullSpeed;

            // ��������� �������
            if (lineRenderer != null)
                lineRenderer.SetPosition(1, transform.position);

            // ���� �� �������� (��������� ����� ������ 2 ������) - �����������
            // 2 ����� - ��� ���������� ����������, ����� �� ��������� � ����� ��������
            if (Vector2.Distance(transform.position, grapplePoint) < 2f)
            {
                StopGrapple();
            }
        }
    }

    private void StartGrapple(Vector2 point)
    {
        isGrappling = true; StartedAt=Time.time; Aterna.Audio.AternaAudio.At(Aterna.Audio.SoundCue.Grapple, transform.position);
        grapplePoint = point;
        rb.gravityScale = 0f;

        if (lineRenderer != null)
        {
            lineRenderer.enabled = true;
            lineRenderer.SetPosition(0, grapplePoint);
            lineRenderer.SetPosition(1, transform.position);
        }
    }

    public bool TryStartGrapple(Vector2 worldPoint){return VesperPlayer.Selected?TryShadowChain(worldPoint):FindAnchor(worldPoint,false);}
    public bool TryShadowChain(Vector2 worldPoint){var v=GetComponent<VesperPlayer>();return VesperPlayer.Selected&&v&&v.ChainSelected&&FindAnchor(worldPoint,true); }
    bool FindAnchor(Vector2 worldPoint,bool shadow)
    {
        if (!isActiveAndEnabled || Time.timeScale <= 0f || !equipment || !shadow&&!equipment.hasGrappleHook ||
            (GetComponent<PlayerAbilities>() && GetComponent<PlayerAbilities>().IsBusy) ||
            !shadow&&equipment.currentItem != PlayerEquipment.EquippedItem.GrappleHook ||
            (health && health.IsDead) || (controller && controller.IsControlLocked)) return false;
        Vector2 direction = worldPoint - (Vector2)transform.position;
        if (direction.sqrMagnitude < .001f) return false;
        // Cyan grapple anchors ARE triggers. Exclude the boss, not every trigger.
        var filter = new ContactFilter2D(); filter.SetLayerMask(grappleLayer); filter.useTriggers = true;
        int count = Physics2D.Raycast(transform.position, direction.normalized, filter, grappleHits, maxDistance);
        for (int i = 0; i < count; i++)
        {
            var hit = grappleHits[i];
            if (!hit.collider || hit.collider.transform.root == transform.root ||
                hit.collider.GetComponentInParent<Aterna.Arama.AramaBoss>()) continue;
            // Anchors are triggers, but solid terrain in front of them blocks a pull.
            var obstruction = Physics2D.Linecast(transform.position, hit.point, 1 << 3);
            if (obstruction)
            {
                var platform = obstruction.collider.GetComponent<PlatformEffector2D>();
                if (!obstruction.collider.usedByEffector || !platform || Mathf.Abs(Mathf.DeltaAngle(platform.rotationalOffset,0)) > 1f) return false;
            }
            var heavyRing=hit.collider.GetComponent<Aterna.Batava.BatavaAnchor>();
            if(VesperPlayer.Selected){var vesper=GetComponent<VesperPlayer>();bool cast=vesper&&vesper.TryShadowAnchor(hit.collider.bounds.center);if(cast&&heavyRing)heavyRing.Activate();if(cast)hit.collider.GetComponent<ClockAnchor>()?.Activate();return cast;}
            if(heavyRing)heavyRing.Activate();
            StartGrapple(hit.point);
            return true;
        }
        return false;
    }

    public void StopGrapple()
    {
        isGrappling = false;
        rb.velocity = Vector2.ClampMagnitude(rb.velocity, 7f);
        rb.gravityScale = originalGravity; // ���������� ����������

        if (lineRenderer != null)
            lineRenderer.enabled = false;
    }
    private void OnDisable()
    {
        if (isGrappling && rb != null) StopGrapple();
    }
}
