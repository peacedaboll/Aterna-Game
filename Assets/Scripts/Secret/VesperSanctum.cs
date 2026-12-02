using UnityEngine;
using Aterna.Arama;
using Aterna.Batava;

[DefaultExecutionOrder(40)]
public sealed class VesperSanctum:MonoBehaviour
{
    public SpriteRenderer doorway;public VesperEncounter encounter;public Vector2 entrance=new Vector2(33,-2.5f),arrival=new Vector2(25,-28.67f);
    public int SequenceStep{get;private set;}static readonly int[] Code={1,0,2};
    GameObject player;bool inside;float oldReturn;
    void Start(){player=GameObject.FindGameObjectWithTag("Player");}
    public void Resonate(int id){if(!BatavaProgress.Current.abbot||BatavaProgress.Current.vesperDoor)return;SequenceStep=id==Code[SequenceStep]?SequenceStep+1:id==Code[0]?1:0;if(SequenceStep==Code.Length){BatavaProgress.Current.vesperDoor=true;BatavaProgress.Save();SequenceStep=0;}Aterna.Audio.AternaAudio.At(Aterna.Audio.SoundCue.BossWarning,transform.position);}
    public bool Enter(){if(!player||!BatavaProgress.Current.vesperDoor||player.GetComponent<Health>().IsDead)return false;oldReturn=player.GetComponent<AramaTraversal>().returnBelowY;player.GetComponent<AramaTraversal>().returnBelowY=-40;Move(arrival);Camera.main.transform.position=new Vector3(37,-27,Camera.main.transform.position.z);Camera.main.orthographicSize=Mathf.Max(9,32/(2*Camera.main.aspect));inside=true;return true;}
    public bool Leave(){if(VesperEncounter.StoryActive||!inside||encounter.Engaged||encounter.AwaitingMercy)return false;Move(new Vector2(33,2.93f));Camera.main.transform.position=new Vector3(33,4,Camera.main.transform.position.z);player.GetComponent<AramaTraversal>().returnBelowY=oldReturn;inside=false;return true;}
    void Move(Vector2 at){var hook=player.GetComponent<PlayerGrapple>();if(hook&&hook.IsGrappling)hook.StopGrapple();player.GetComponent<Rigidbody2D>().velocity=Vector2.zero;player.GetComponent<Rigidbody2D>().position=at;player.transform.position=at;Physics2D.SyncTransforms();}
    void Update(){if(!player)return;if(doorway)doorway.enabled=BatavaProgress.Current.vesperDoor;if(inside&&player.transform.position.y>-15){inside=false;player.GetComponent<AramaTraversal>().returnBelowY=oldReturn;}if(Time.timeScale<=0||InventoryUI.IsOpen||BatavaWorld.MapOpen||player.GetComponent<Health>().IsDead)return;if(Input.GetKeyDown(KeyCode.E)){if(!inside&&Vector2.Distance(player.transform.position,entrance)<2)Enter();else if(inside&&player.transform.position.x<27)Leave();}if(inside){var follow=Camera.main.GetComponent<CameraFollow2D>();follow.AreaXOverride=37;follow.AreaHeightOverride=-27;Camera.main.orthographicSize=Mathf.Max(9,32/(2*Camera.main.aspect));}}
    void OnDisable(){if(inside&&player)player.GetComponent<AramaTraversal>().returnBelowY=oldReturn;}
}


