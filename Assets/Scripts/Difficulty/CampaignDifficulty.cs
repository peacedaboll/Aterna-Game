using System;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Aterna.Arama;

public sealed class CampaignDifficulty:MonoBehaviour
{
    public const string SaveKey="Aterna.RestPoints.v1";
    [Serializable] public class Point {public string scene;public Vector3 position;}
    [Serializable] public class Record {public List<Point> points=new List<Point>();}
    static readonly HashSet<LanternRest> allowed=new HashSet<LanternRest>();
    static bool configured;GameObject player;
    public static bool RestAvailable(LanternRest rest)=>!configured||!DifficultyRules.IsCampaign||allowed.Contains(rest);
    public static bool CheckpointAvailable(Vector3 position)=>!configured||DifficultyRules.Selected==GameDifficulty.Easy||allowed.Any(r=>r&&Vector2.Distance(position,r.transform.position)<6);
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void Boot(){SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded;allowed.Clear();configured=false;}
    static void Loaded(Scene scene,LoadSceneMode mode){configured=false;allowed.Clear();DifficultyRules.EnterChapter();if(DifficultyRules.IsCampaign)new GameObject("Campaign difficulty").AddComponent<CampaignDifficulty>();}
    static Record Read(){try{return JsonUtility.FromJson<Record>(PlayerPrefs.GetString(SaveKey,""))??new Record();}catch{return new Record();}}
    public static void Remember(PlayerController actor)
    {
        if(!DifficultyRules.IsCampaign||!actor)return;var data=Read();string scene=SceneManager.GetActiveScene().name;data.points.RemoveAll(p=>p.scene==scene);data.points.Add(new Point{scene=scene,position=actor.transform.position});PlayerPrefs.SetString(SaveKey,JsonUtility.ToJson(data));PlayerPrefs.Save();actor.GetComponent<AramaTraversal>()?.SetCheckpoint(actor.transform.position);
    }
    IEnumerator Start()
    {
        yield return null;yield return null;player=GameObject.FindGameObjectWithTag("Player");if(!player)yield break;
        if(FindObjectOfType<ClockWorld>())gameObject.AddComponent<ShowcaseBackdrop>();
        if(DifficultyRules.Selected==GameDifficulty.Easy)ExtraRests();
        if(player.GetComponent<VesperPlayer>()&&!player.GetComponent<VesperLegacy>())player.AddComponent<VesperLegacy>();if(!player.GetComponent<RelicTechnique>())player.AddComponent<RelicTechnique>();
        var all=FindObjectsOfType<LanternRest>().OrderBy(r=>r.transform.position.y< -8?1000+r.transform.position.x:r.transform.position.x).ToArray();
        int count=Mathf.Min(all.Length,DifficultyRules.RestLimit);
        for(int i=0;i<count;i++)allowed.Add(all[count==1?0:Mathf.RoundToInt(i*(all.Length-1f)/(count-1))]);
        var saved=Read().points.FirstOrDefault(p=>p.scene==SceneManager.GetActiveScene().name);
        if(saved!=null&&all.Length>0){var nearest=all.OrderBy(r=>Vector2.Distance(saved.position,r.transform.position)).First();if(!allowed.Contains(nearest)){var replace=allowed.OrderBy(r=>Vector2.Distance(nearest.transform.position,r.transform.position)).FirstOrDefault();if(replace)allowed.Remove(replace);allowed.Add(nearest);}var traversal=player.GetComponent<AramaTraversal>();traversal?.SetCheckpoint(saved.position);traversal?.ReturnToCheckpoint();}
        configured=true;
        gameObject.AddComponent<ShowcaseScenery>();
        foreach(var enemy in FindObjectsOfType<AramaEnemy>()){enemy.speed*=DifficultyRules.Combat==GameDifficulty.Trial?1.7f:DifficultyRules.Combat==GameDifficulty.Normal?1.2f:1;enemy.windup*=DifficultyRules.Tempo;enemy.cooldown*=DifficultyRules.Tempo;}
        foreach(var rest in all)if(!allowed.Contains(rest)){if(rest.hint)rest.hint.gameObject.SetActive(false);var art=rest.GetComponent<SpriteRenderer>();if(art)art.color=new Color(.3f,.32f,.38f);}
        foreach(var health in FindObjectsOfType<Health>())if(VesperDamage.IsBoss(health)){if(!health.GetComponent<BossChallengeDefence>())health.gameObject.AddComponent<BossChallengeDefence>();if(!health.GetComponent<BossWallReprisal>())health.gameObject.AddComponent<BossWallReprisal>();}
        if(DifficultyRules.Combat==GameDifficulty.Trial)StartCoroutine(Ambushes());
    }
    void ExtraRests()
    {
        var source=FindObjectsOfType<LanternRest>().FirstOrDefault();if(!source)return;var visual=source.GetComponentInChildren<SpriteRenderer>();if(!visual)return;
        string scene=SceneManager.GetActiveScene().name;float[] points=scene=="Arama"?new[]{48f,100,148,190,236}:scene=="Batava"?new[]{30f,65,90,130}:scene=="CTown"?new[]{24f,44,96,120,162}:new[]{45f,79,124,154,194,218,270};
        points=points.Concat(Enumerable.Range(1,24).Select(i=>i*16f)).Distinct().ToArray();int added=0;
        foreach(float x in points){if(added>=5)break;var hit=Physics2D.Raycast(new Vector2(x,35),Vector2.down,65,1<<3);if(!hit||hit.collider.isTrigger)continue;Vector2 at=hit.point;if(FindObjectsOfType<BossArenaSeal>().Any(a=>x>a.left-3&&x<a.right+3&&Mathf.Abs(at.y-a.floor)<15)||FindObjectsOfType<LanternRest>().Any(r=>Vector2.Distance(at,r.transform.position)<10)||Physics2D.OverlapCircleAll(at,7).Any(c=>c.GetComponentInParent<Health>()&&!c.GetComponentInParent<PlayerController>()))continue;var root=new GameObject("Easy refuge");root.transform.position=at;var lamp=new GameObject("Warm lantern");lamp.transform.SetParent(root.transform,false);var art=lamp.AddComponent<SpriteRenderer>();art.sprite=visual.sprite;art.sortingOrder=visual.sortingOrder;lamp.transform.localScale=visual.transform.lossyScale;root.AddComponent<LanternRest>();added++;}
    }
    public int TrialSpawns{get;private set;}
    IEnumerator Ambushes()
    {
        var source=FindObjectsOfType<Health>().FirstOrDefault(h=>h.GetComponent<ClockEnemy>()||h.GetComponent<AramaEnemy>()||h.GetComponent<Aterna.Batava.BatavaActor>());if(!source)yield break;var prototype=Instantiate(source.gameObject,transform);var prototypeShape=prototype.GetComponent<Collider2D>();float feetOffset=prototypeShape?prototypeShape.bounds.min.y-prototype.transform.position.y:-1.3f;prototype.SetActive(false);
        string scene=SceneManager.GetActiveScene().name;float threshold=scene=="Arama"?115:scene=="Batava"?93:scene=="CTown"?110:55;
        while(player&&!player.GetComponent<Health>().IsDead&&(player.transform.position.x<threshold||AramaSanctuaryZone.Contains(player.transform.position)||FindObjectsOfType<BossArenaSeal>().Any(a=>a.Locked)))yield return new WaitForSeconds(.25f);
        if(!player||player.GetComponent<Health>().IsDead){Destroy(prototype);yield break;}float side=player.transform.localScale.x<0?-1:1;
        for(int i=0;i<4;i++){float x=player.transform.position.x-side*(6+i*1.5f);var floorHit=Physics2D.Raycast(new Vector2(x,player.transform.position.y+3),Vector2.down,8,1<<3);if(!floorHit||floorHit.collider.isTrigger)continue;Vector2 at=floorHit.point;var warning=new GameObject("Trial flank warning");warning.transform.position=at;warning.AddComponent<AramaBossTelegraph>().Setup(1.5f,.8f,false);yield return new WaitForSeconds(.8f);if(!player||player.GetComponent<Health>().IsDead)break;var copy=Instantiate(prototype,new Vector3(at.x,at.y-feetOffset+.05f),Quaternion.identity,transform);copy.name="Trial flank "+i;if(copy.GetComponent<ClockEnemy>())copy.GetComponent<ClockEnemy>().stableId+="-trial-"+i;if(copy.GetComponent<Aterna.Batava.BatavaActor>())copy.GetComponent<Aterna.Batava.BatavaActor>().stableId+="-trial-"+i;copy.SetActive(true);TrialSpawns++;}Destroy(prototype);
    }
}
