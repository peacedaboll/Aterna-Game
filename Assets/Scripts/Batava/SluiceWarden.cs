using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Aterna.Arama;
namespace Aterna.Batava
{
 public sealed class SluiceWarden:MonoBehaviour
 {
    public SpriteRenderer art;public Sprite[] frames;public bool Engaged{get;private set;}public string State{get;private set;}="Idle";public int Attacks{get;private set;}public float floor=-14;
    Health hp,target;GameObject player;Vector3 home;Coroutine pattern;Canvas hud;Image bar;int pose;bool stagger;float hurtUntil,facing=1;
    void Start(){hp=GetComponent<Health>();hp.SetBaseHealth(520);hp.CanTakeDamage=false;hp.Died+=Death;hp.Damaged+=Hurt;home=transform.position;player=GameObject.FindGameObjectWithTag("Player");target=player.GetComponent<Health>();hud=AternaUIStyle.Canvas("Sluice Warden HUD",34);var panel=AternaUIStyle.Box(hud.transform,"Frame",new Vector2(0,445),new Vector2(1000,100),AternaUIStyle.Ink);AternaUIStyle.Frame(panel,null);AternaUIStyle.Label(panel.transform,"Title",new Vector2(0,20),new Vector2(900,40),26,null).gameObject.AddComponent<LocalizedText>().SetKey("boss.warden");bar=AternaUIStyle.Meter(panel.transform,"Health",new Vector2(0,-20),new Vector2(900,15),AternaUIStyle.Blood);hud.gameObject.SetActive(false);if(BatavaProgress.Current.wardenDefeated)gameObject.SetActive(false);}
    void Update(){if(hp.IsDead)return;bool near=!target.IsDead&&player.transform.position.y<floor+5&&player.transform.position.y>floor-2&&player.transform.position.x>105&&player.transform.position.x<125;if(!Engaged&&near){Engaged=true;hp.CanTakeDamage=true;hud.gameObject.SetActive(true);pattern=StartCoroutine(Pattern());}if(Engaged&&target.IsDead)ResetFight();if(frames.Length>0)art.sprite=frames[Mathf.Min(frames.Length-1,Time.time<hurtUntil?5:pose)];art.flipX=State=="Windup"||State=="Strike"||pose==1?facing<0:player.transform.position.x<transform.position.x;if(bar)AternaUIStyle.Fill(bar,hp.CurrentHealth/hp.MaxHealth,900);}
    IEnumerator Pattern(){int turn=0;while(Engaged){bool pulse=turn++%2==1;float side=Mathf.Sign(player.transform.position.x-transform.position.x);facing=side;State="Windup";pose=2;stagger=false;hp.IncomingDamageScale=.45f;float center=pulse?transform.position.x:transform.position.x+side*3;var warning=new GameObject("Warden committed pressure warning");warning.transform.position=new Vector3(center,floor);warning.AddComponent<AramaBossTelegraph>().Setup(pulse?13:6,1.05f,false);Aterna.Audio.AternaAudio.Play(Aterna.Audio.SoundCue.BossWarning);yield return new WaitForSeconds(1.05f);if(!stagger){State="Strike";pose=pulse?4:3;Attacks++;Vector2 delta=player.transform.position-new Vector3(center,floor);if(Mathf.Abs(delta.x)<(pulse?6.8f:3.3f)&&delta.y<2.4f&&delta.y>-.5f&&target.TryTakeDamageFrom(2,transform.position))player.GetComponent<PlayerController>().ApplyBossKnockback(new Vector2(side*6,3),.2f);BriarBurst.Spawn(new Vector2(center,floor+1),Vector2.up,10);yield return new WaitForSeconds(.25f);}State="Recovery";hp.IncomingDamageScale=1;pose=stagger?5:0;yield return new WaitForSeconds(1.7f);float from=transform.position.x,to=Mathf.Clamp(player.transform.position.x-side*3,110,121);pose=1;if(Mathf.Abs(to-from)>.1f)facing=Mathf.Sign(to-from);for(float t=0;t<.55f;t+=Time.deltaTime){transform.position=new Vector3(Mathf.Lerp(from,to,t/.55f),floor);yield return null;}}
    }
    void Hurt(float amount){hurtUntil=Time.time+.18f;if(State=="Windup"&&amount>=16)stagger=true;}
    public void ResetFight(){if(pattern!=null)StopCoroutine(pattern);pattern=null;Engaged=false;State="Idle";pose=0;transform.position=home;hp.ResetToFull();hp.CanTakeDamage=false;hud.gameObject.SetActive(false);}
    void Death(){if(pattern!=null)StopCoroutine(pattern);Engaged=false;State="Death";hud.gameObject.SetActive(false);foreach(var c in GetComponents<Collider2D>())c.enabled=false;BatavaProgress.Current.wardenDefeated=true;BatavaProgress.Save();AramaProgress.Collect("batava.pressure-heart");AramaProgress.AwardExperience("batava.warden",40);FindObjectOfType<PlayerHUD>()?.ShowNotification(BatavaProgress.Text("Сердце давления · +2 HP","Pressure Heart · +2 HP"));StartCoroutine(Collapse());}
    IEnumerator Collapse(){for(float t=0;t<1.2f;t+=Time.deltaTime){art.sprite=frames[t<.35f?5:t<.7f?6:7];art.color=new Color(1,1,1,Mathf.Clamp01((1.2f-t)/.3f));yield return null;}art.enabled=false;}
    void OnDestroy(){if(hp){hp.Died-=Death;hp.Damaged-=Hurt;}if(hud)Destroy(hud.gameObject);}
 }
}


