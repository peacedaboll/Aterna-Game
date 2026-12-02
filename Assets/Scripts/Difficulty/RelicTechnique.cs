using System.Linq;
using UnityEngine;
using Aterna.Arama;
// Shared discoveries grant different effects to the two character kits.
public sealed class RelicTechnique:MonoBehaviour
{
    public const string Ink="showcase.ink",Edge="showcase.edge",Ward="showcase.ward",Blood="showcase.blood",ThornArm="showcase.thorn-arm",CopperArm="showcase.copper-arm";
    PlayerDefence guard;int parries;InventoryCatalog local;
    void Start()
    {
        guard=GetComponent<PlayerDefence>();var inventory=GetComponent<InventoryUI>();if(inventory&&inventory.catalog){local=Instantiate(inventory.catalog);inventory.catalog=local;bool vesper=GetComponent<VesperPlayer>();string[] ids={Ink,Edge,Ward,Blood},ru=vesper?new[]{"Разлом Бездны","Зубец затмения","Чёрная печать","Голодная тень"}:new[]{"Веер шипов","Длинный клинок","Печать ответа","Живой корень"},en=vesper?new[]{"Abyss Rift","Eclipse Tooth","Black Seal","Hungry Shade"}:new[]{"Thorn Fan","Long Blade","Answer Seal","Living Root"};string[] descriptions=vesper?new[]{"Z · разлом перед собой. 20 натиска, откат 6 с.","Третий удар комбо сильнее на 20%.","Парирование возвращает 10 натиска.","Победа вблизи возвращает 2 HP."}:new[]{"Z · три шипа веером. 1 сосредоточение, откат 6 с.","Меч достаёт на 30% дальше.","Парирование возвращает сосредоточение.","Победа вблизи возвращает 0,5 HP."};string[] english=vesper?new[]{"Z · rift ahead. 20 onslaught, 6 s cooldown.","Third combo hit deals 20% more damage.","Parrying restores 10 onslaught.","Nearby defeat restores 2 HP."}:new[]{"Z · three thorn seeds. 1 focus, 6 s cooldown.","Sword reach increased by 30%.","Parrying restores focus.","Nearby defeat restores 0.5 HP."};var entries=local.entries.ToList();for(int i=0;i<ids.Length;i++)if(!entries.Any(e=>e.id==ids[i]))entries.Add(new InventoryCatalog.Entry{id=ids[i],rune=i==0?"Z":"",russianName=ru[i],englishName=en[i],russianDescription=descriptions[i],englishDescription=english[i],category=i==0?InventoryCatalog.Category.Abilities:InventoryCatalog.Category.Relics,icon=FinalArtSet.Current&&FinalArtSet.Current.memories.Length>0?FinalArtSet.Current.memories[i%FinalArtSet.Current.memories.Length]:null});local.entries=entries.ToArray();}
        if(AramaProgress.Has(ThornArm))GrantArmory(GetComponent<PlayerController>(),ThornArm,false);if(AramaProgress.Has(CopperArm))GrantArmory(GetComponent<PlayerController>(),CopperArm,false);
        if(local){bool vesper=GetComponent<VesperPlayer>();var extra=local.entries.ToList();extra.Add(new InventoryCatalog.Entry{id=ThornArm,russianName=vesper?"Четвёртый серп":"Арсенал шипов",englishName=vesper?"Fourth Crescent":"Thorn Armory",russianDescription=vesper?"R выпускает четыре серпа вместо трёх.":"Открывает шипомёт. Выбери его во вкладке снаряжения.",englishDescription=vesper?"R releases four crescents instead of three.":"Unlocks the thornshoot. Equip it from the equipment tab.",category=InventoryCatalog.Category.Relics,icon=local.entries[0].icon});extra.Add(new InventoryCatalog.Entry{id=CopperArm,russianName=vesper?"Стремительная тень":"Медный арсенал",englishName=vesper?"Swift Shade":"Copper Armory",russianDescription=vesper?"Натиск восстанавливается за 0,8 с.":"Открывает медное копьё в снаряжении.",englishDescription=vesper?"Charge recovers in 0.8 s.":"Unlocks the copper spear in equipment.",category=InventoryCatalog.Category.Relics,icon=local.entries[0].icon});local.entries=extra.ToArray();}
        string scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;if(scene=="Arama"){Pickup(Ink,91);Pickup(Blood,236);}else if(scene=="Batava"){Pickup(Ward,68);Pickup(Edge,130);}else if(scene=="CTown"){Pickup(Edge,125);Pickup(Blood,160);}else if(scene=="ZeroHour"){Pickup(Ward,64);Pickup(Blood,207);}
        if(DifficultyRules.Selected==GameDifficulty.Trial){Pickup(Ink,scene=="Arama"?40:scene=="Batava"?23:scene=="CTown"?24:8);Pickup(Edge,scene=="Arama"?100:scene=="Batava"?55:scene=="CTown"?44:50);Pickup(ThornArm,scene=="Arama"?55:scene=="Batava"?45:scene=="CTown"?34:18);Pickup(CopperArm,scene=="Arama"?120:scene=="Batava"?90:scene=="CTown"?104:207);}
    }
    void Pickup(string key,float x)
    {
        if(AramaProgress.Has(key))return;var hit=Physics2D.Raycast(new Vector2(x,35),Vector2.down,70,1<<3);if(!hit||hit.collider.isTrigger)return;var go=new GameObject("Hidden relic "+key);go.transform.position=(Vector3)hit.point+Vector3.up*.9f;go.AddComponent<CircleCollider2D>().isTrigger=true;go.GetComponent<CircleCollider2D>().radius=.65f;go.AddComponent<ShowcaseRelicPickup>().key=key;
    }
    void Update(){if(Time.timeScale<=0)return;if(guard&&guard.Parries>parries){parries=guard.Parries;if(AramaProgress.Has(Ward)){var vesper=GetComponent<VesperPlayer>();if(vesper)vesper.GainPower(10);else GetComponent<PlayerAbilities>()?.EarnRelicFocus();}}if(Input.GetKeyDown(KeyCode.Z)){var vesper=GetComponent<VesperPlayer>();if(vesper)vesper.TryRift();else GetComponent<PlayerAbilities>()?.TryVolley();}}
    public void DefeatedNearby(){if(AramaProgress.Has(Blood))GetComponent<Health>().Heal(GetComponent<VesperPlayer>()?2:.5f);}
    public static void GrantArmory(PlayerController p,string key,bool equip)
    {
        if(p.GetComponent<VesperPlayer>())return;
        if(key==ThornArm&&!p.GetComponent<PlayerEquipment>().hasGun){var selected=p.GetComponent<PlayerEquipment>().currentItem;p.GetComponent<PlayerEquipment>().UnlockGun();if(!equip)p.GetComponent<PlayerEquipment>().TryEquip(selected);}
        if(key==CopperArm){Aterna.Batava.BatavaProgress.Current.spear=true;Aterna.Batava.BatavaProgress.Save();if(!p.GetComponent<Aterna.Batava.BatavaArms>())p.gameObject.AddComponent<Aterna.Batava.BatavaArms>();var rewards=Resources.Load<Aterna.Batava.CampaignRewardAssets>("Campaign/BatavaRewards");if(rewards)p.GetComponent<PlayerTechniqueVisual>().ApplyAnimationSet(rewards.animations);if(equip)p.GetComponent<Aterna.Batava.BatavaArms>().EquipSpear();}
    }
    void OnDestroy(){if(local)Destroy(local);}
}
public sealed class ShowcaseRelicPickup:MonoBehaviour
{
    public string key;SpriteRenderer art;
    void Start(){var set=FinalArtSet.Current;if(!set||set.memories.Length==0)return;var child=new GameObject("Relic");child.transform.SetParent(transform,false);art=child.AddComponent<SpriteRenderer>();art.sprite=set.memories[Mathf.Abs(key.GetHashCode()%set.memories.Length)];art.sortingOrder=10;float scale=1.2f/art.sprite.bounds.size.y;child.transform.localScale=Vector3.one*scale;child.transform.localPosition=-art.sprite.bounds.center*scale;}
    void OnTriggerEnter2D(Collider2D other){var p=other.GetComponentInParent<PlayerController>();if(!p||p.GetComponent<Health>().IsDead||p.IsControlLocked)return;AramaProgress.Collect(key);AramaProgress.DiscoverSecret(key);RelicTechnique.GrantArmory(p,key,true);Aterna.Audio.AternaAudio.Play(Aterna.Audio.SoundCue.Pickup);FindObjectOfType<PlayerHUD>()?.ShowNotification(RootwaysText.Pick("Реликвия найдена · TAB","Relic discovered · TAB"));Destroy(gameObject);}
}
