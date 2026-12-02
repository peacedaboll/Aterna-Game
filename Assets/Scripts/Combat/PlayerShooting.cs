using UnityEngine;
using Aterna.Arama;
// Keep the Gun slot and pickup identity compatible with existing saves.
public class PlayerShooting : MonoBehaviour
{
    [SerializeField] float fireRate=.45f;
    [SerializeField] Transform firePoint;
    [SerializeField] PlayerEquipment equipment;
    [SerializeField] GameObject projectilePrefab;
    [SerializeField] float regrowSeconds=2f;
    [SerializeField] Vector2 upperMuzzle=new Vector2(.65f,1.65f);
    [SerializeField] Vector2 lowerMuzzle=new Vector2(1.2f,-.4f);
    [SerializeField] Vector2 flatMuzzle=new Vector2(1.05f,.35f);
    public const int Capacity=3;
    public int MaxCharges=>Capacity+(CampaignPlayer.HasProgress(gameObject)&&AramaProgress.Has(RootReward.SeedCore)?1:0);
    float RegrowSeconds=>MaxCharges>Capacity?regrowSeconds*1.25f:regrowSeconds;
    public int Charges {get;private set;}=Capacity;
    public float RegrowProgress=>Charges==MaxCharges?1:regrow/RegrowSeconds;
    public bool IsEquipped=>!VesperPlayer.Selected&&equipment&&equipment.hasGun&&equipment.currentItem==PlayerEquipment.EquippedItem.Gun;
    public float LastShotAt { get; private set; } = -100;
    public Vector2 AimDirection { get; private set; } = Vector2.right;
    public Vector2 LastShotDirection { get; private set; } = Vector2.right;
    public Vector2 LastMuzzlePosition {get;private set;}
    float nextFire,regrow,recoil;Health health;Transform weapon;Camera view;PlayerController playerController;

    void OnDestroy(){if(weapon)Destroy(weapon.gameObject);}
    void Awake(){if(!equipment)equipment=GetComponent<PlayerEquipment>();health=GetComponent<Health>();playerController=GetComponent<PlayerController>();view=Camera.main;weapon=new GameObject("Living thornshoot").transform;weapon.gameObject.AddComponent<BriarVisual>();weapon.gameObject.SetActive(false);}
    void Update()
    {
        if(equipment&&equipment.hasGun&&Charges<MaxCharges&&Time.timeScale>0&&(!health||!health.IsDead)){regrow+=Time.deltaTime;if(regrow>=RegrowSeconds){regrow-=RegrowSeconds;Charges++;}}
        weapon.gameObject.SetActive(IsEquipped&&!GetComponent<PlayerTechniqueVisual>()&&(!health||!health.IsDead));if(!IsEquipped||Time.timeScale<=0||health&&health.IsDead||playerController&&playerController.IsControlLocked)return;
        Vector2 aim=view.ScreenToWorldPoint(Input.mousePosition)-transform.position;if(aim.sqrMagnitude<.01f)aim=Vector2.right;aim.Normalize();AimDirection=aim;recoil=Mathf.MoveTowards(recoil,0,Time.deltaTime*5);
        weapon.position=transform.position+(Vector3)(aim*(.55f-recoil*.12f))+Vector3.up*.15f;weapon.rotation=Quaternion.Euler(0,0,Mathf.Atan2(aim.y,aim.x)*Mathf.Rad2Deg);weapon.localScale=Vector3.one;
        if(Input.GetMouseButtonDown(0))TryFire(aim);
    }
    public bool TryFire(Vector2 direction)
    {
        var arms=GetComponent<Aterna.Batava.BatavaArms>();if(arms&&arms.Swimming)return false;
        if(AramaSanctuaryZone.BlockAttack(gameObject,true))return false;
        if(!IsEquipped||Time.timeScale<=0||health&&health.IsDead||playerController&&playerController.IsControlLocked||GetComponent<PlayerAbilities>()&&GetComponent<PlayerAbilities>().IsBusy||Charges==0||Time.time<nextFire||direction.sqrMagnitude<.001f)return false;
        direction.Normalize();AimDirection=direction;LastShotDirection=direction;LastShotAt=Time.time;Charges--;nextFire=Time.time+Mathf.Max(.45f,fireRate);recoil=1;
        var origin=(Vector2)transform.position+Vector2.up*.15f;var start=origin+direction*.7f;var pose=GetComponent<PlayerTechniqueVisual>();
        if(pose&&pose.animationSet&&pose.animationSet.Get("GunUpFire")!=null){float side=Mathf.Abs(direction.x)>.1f?Mathf.Sign(direction.x):transform.localScale.x<0?-1:1;Vector2 muzzle=direction.y>.55f?upperMuzzle:direction.y<-.45f?lowerMuzzle:flatMuzzle;start=(Vector2)transform.position+new Vector2(muzzle.x*side,muzzle.y);}
        float reach=Vector2.Distance(origin,start);Vector2 ray=(start-origin).normalized;
        foreach(var hit in Physics2D.LinecastAll(origin,start,1<<3))if(hit.collider&&!hit.collider.isTrigger&&!hit.collider.usedByEffector)reach=Mathf.Min(reach,Mathf.Max(0,hit.distance-.08f));start=origin+ray*reach;LastMuzzlePosition=start;
        var shot=new GameObject("Thorn seed");shot.transform.position=start;shot.AddComponent<ThornSeed>().Launch(direction,GetComponent<Collider2D>());BriarBurst.Spawn(start,-direction,5);Aterna.Audio.AternaAudio.At(Aterna.Audio.SoundCue.ThornFire,transform.position);return true;
    }
}
