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
    [SerializeField] private PlayerEquipment equipment; // Ссылка на инвентарь

    private float nextAttackTime;
    private bool isAttacking;
    private int attackEquipmentRevision;
    private PlayerController playerController;
    public bool IsAttacking => isAttacking;
    public float AttackStartedAt {get;private set;}
    public float AttackVisualUntil {get;private set;}
    public bool HasAttackPose => Time.time<AttackVisualUntil&&(!equipment||equipment.currentItem==PlayerEquipment.EquippedItem.Sword&&equipment.Revision==attackEquipmentRevision);
    Health ownHealth;int attackGeneration;
    public float Damage => (GetComponent<PlayerDefence>()&&Time.time<GetComponent<PlayerDefence>().CounterUntil?(!VesperPlayer.Selected&&Aterna.Arama.AramaProgress.Has("vesper.execution-relic")?2.5f:1.5f):1)*BaseDamage;
    float BaseDamage => GetComponent<VesperPlayer>()?GetComponent<VesperPlayer>().Damage:damage + (CampaignPlayer.HasProgress(gameObject) && Aterna.Arama.AramaProgress.Has(Aterna.Arama.AramaProgress.Seal) ? 10f : 0f);

    private void Awake()
    {
        if (animator == null)
            animator = GetComponent<Animator>();
        equipment = GetComponent<PlayerEquipment>();
        playerController = GetComponent<PlayerController>();
        ownHealth=GetComponent<Health>();
    }
    void OnEnable(){if(ownHealth){ownHealth.Damaged+=Interrupt;ownHealth.Died+=CancelAttack;}}
    void OnDisable(){if(ownHealth){ownHealth.Damaged-=Interrupt;ownHealth.Died-=CancelAttack;}CancelAttack();}
    void Interrupt(float damage){CancelAttack();}
    void CancelAttack(){attackGeneration++;isAttacking=false;AttackVisualUntil=0;}

    private void Update()
    {
        if(GetComponent<VesperPlayer>()&&GetComponent<VesperPlayer>().ChainSelected)return;
        if (Time.timeScale <= 0 || (GetComponent<Health>() && GetComponent<Health>().IsDead) ||
            (playerController && playerController.IsControlLocked)) return;
        if (Input.GetMouseButtonDown(0)&&(!UnityEngine.EventSystems.EventSystem.current||!UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject()))
        {
            // Бьем ТОЛЬКО если в руках меч (или если скрипта инвентаря нет, для страховки)
            if (equipment == null || equipment.currentItem == PlayerEquipment.EquippedItem.Sword)
            {
                TryAttack();
            }
        }
    }

    public void RequestAttack(){TryAttack();}
    public void CancelForEquipmentChange(){CancelAttack();}
    private void TryAttack()
    {
        if(GetComponent<VesperLegacy>()&&GetComponent<VesperLegacy>().WeaponSelected)return;
        if(GetComponent<VesperPlayer>()&&GetComponent<VesperPlayer>().ChainSelected)return;
        if(GetComponent<PlayerDefence>()&&GetComponent<PlayerDefence>().Blocking)return;
        if(GetComponent<VesperPlayer>()&&GetComponent<VesperPlayer>().IsEclipsing)return;
        if(GetComponent<Aterna.Batava.BatavaArms>()&&GetComponent<Aterna.Batava.BatavaArms>().Swimming)return;
        if(Time.timeScale<=0||ownHealth&&ownHealth.IsDead||playerController&&playerController.IsControlLocked||equipment&&equipment.currentItem!=PlayerEquipment.EquippedItem.Sword)return;
        if(Aterna.Arama.AramaSanctuaryZone.BlockAttack(gameObject,true))return;
        if (isAttacking || Time.time < nextAttackTime || (GetComponent<PlayerAbilities>() && GetComponent<PlayerAbilities>().IsBusy))
            return;

        nextAttackTime = Time.time + (GetComponent<VesperPlayer>()?.3f:GetComponent<Aterna.Batava.BatavaArms>()&&GetComponent<Aterna.Batava.BatavaArms>().SpearHeld?.9f:attackCooldown);
        if(GetComponent<VesperPlayer>())GetComponent<VesperPlayer>().Swing();
        StartCoroutine(AttackRoutine());
    }

    private IEnumerator AttackRoutine()
    {
        isAttacking = true; Aterna.Audio.AternaAudio.At(Aterna.Audio.SoundCue.Sword, transform.position);
        attackEquipmentRevision = equipment ? equipment.Revision : 0;
        AttackStartedAt=Time.time;AttackVisualUntil=Time.time+(GetComponent<Aterna.Batava.BatavaArms>()&&GetComponent<Aterna.Batava.BatavaArms>().SpearHeld?.6f:.43f);int generation=attackGeneration;

        if (animator != null)
            animator.SetTrigger(attackTrigger);

        // Spear extends on frame 1 at 5 fps; hit within that frame.
        bool spear = GetComponent<Aterna.Batava.BatavaArms>() && GetComponent<Aterna.Batava.BatavaArms>().SpearHeld;
        yield return new WaitForSeconds(spear ? .25f : hitDelay);

        if(generation==attackGeneration){DealDamage();isAttacking = false;}
    }

    private void DealDamage()
    {
        if(Aterna.Arama.AramaSanctuaryZone.BlockAttack(gameObject))return;
        if (attackPoint == null || (playerController && playerController.IsControlLocked) ||
            (equipment && (equipment.currentItem != PlayerEquipment.EquippedItem.Sword || equipment.Revision != attackEquipmentRevision)) ||
            (GetComponent<Health>() && GetComponent<Health>().IsDead))
            return;

        bool spear=GetComponent<Aterna.Batava.BatavaArms>()&&GetComponent<Aterna.Batava.BatavaArms>().SpearHeld;
        bool vesper=GetComponent<VesperPlayer>();
        Vector2 center=spear||vesper?(Vector2)transform.position+Vector2.right*(transform.localScale.x<0?-1.9f:1.9f):(Vector2)attackPoint.position;
        Collider2D[] hits = Physics2D.OverlapBoxAll(
            center,
            vesper?new Vector2(3.8f,2.3f):spear?new Vector2(2.2f,1f):new Vector2(attackSize.x*(Aterna.Arama.AramaProgress.Has(RelicTechnique.Edge)?1.3f:1),attackSize.y),
            0f,
            targetLayers
        );

        var damaged = new System.Collections.Generic.HashSet<Health>();
        foreach (Collider2D hit in hits)
        {
            if (hit.transform.root == transform.root)
                continue;

            Health health = hit.GetComponentInParent<Health>();

            if (health != null && damaged.Add(health) && CombatVisibility.Clear(transform.position, hit.bounds.center) && (vesper?VesperDamage.Hit(health,Damage,VesperDamage.Kind.Melee,transform.position):BossChallengeDefence.Hit(health,Damage*(spear?.85f:1),false,false,transform.position)))
            {
                var abilities = GetComponent<PlayerAbilities>();
                if (abilities) abilities.EarnFocus(health);if(vesper)GetComponent<VesperPlayer>().MeleeReward();
            }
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
