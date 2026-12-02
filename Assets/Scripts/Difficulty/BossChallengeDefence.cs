using UnityEngine;
using Aterna.Audio;
public sealed class BossChallengeDefence:MonoBehaviour
{
    float nextBlock,brokenUntil,nextEvade,lastGuardHit=-100;int guardHits;static AudioClip clang;
    public static bool Hit(Health target,float damage,bool projectile,bool vesper,Vector2 from)
    {
        if(!target)return false;var guard=target.GetComponent<BossChallengeDefence>();
        if(guard&&guard.Defend(projectile,vesper,from))return false;
        return target.TryTakeDamageFrom(damage,from);
    }
    bool Defend(bool projectile,bool vesper,Vector2 from)
    {
        var health=GetComponent<Health>();var arena=GetComponent<BossArenaSeal>();if(DifficultyRules.Combat!=GameDifficulty.Trial||!arena||!arena.Locked||health.IsDead||!health.CanTakeDamage||Time.time<brokenUntil)return false;
        // Recovery is a visible opening even for a player who has not found ranged relics.
        var final=GetComponent<FinalEncounter>();var clock=GetComponent<ClockBoss>();var vesperBoss=GetComponent<VesperEncounter>();var regent=GetComponent<Aterna.Arama.AramaBoss>();var mother=GetComponent<Aterna.Arama.AramaFinalBoss>();var swamp=GetComponent<Aterna.Batava.BatavaBoss>();var sluice=GetComponent<Aterna.Batava.SluiceWarden>();
        if(!projectile&&(final&&final.State=="Recovery"||clock&&clock.State=="Recovery"||vesperBoss&&(vesperBoss.State=="Recovery"||vesperBoss.State=="Pact")||regent&&regent.CurrentAttack=="Recovery"||mother&&mother.HeartExposed||swamp&&swamp.State=="Recovery"||sluice&&sluice.State=="Recovery"))return false;
        if(projectile){if(Time.time<nextEvade)return false;nextEvade=Time.time+2.5f;float direction=transform.position.x<from.x?-1:1;transform.position=new Vector3(Mathf.Clamp(transform.position.x+direction*1.4f,arena.left+3,arena.right-3),transform.position.y);return true;}
        if(Time.time<nextBlock)return false;
        if(Time.time-lastGuardHit>.9f)guardHits=0;lastGuardHit=Time.time;
        if(vesper&&++guardHits>=3){guardHits=0;brokenUntil=Time.time+2;PlayClang(transform.position);return false;}
        nextBlock=Time.time+.22f;PlayClang(transform.position);return true;
    }
    public static void PlayClang(Vector3 at)
    {
        if(!clang){int samples=6600;var data=new float[samples];for(int i=0;i<samples;i++){float t=i/44100f;data[i]=(.22f*Mathf.Sin(t*6900)+.12f*Mathf.Sin(t*10900))*Mathf.Exp(-t*36);}clang=AudioClip.Create("Boss blade block",samples,1,44100,false);clang.SetData(data,0);}AudioSource.PlayClipAtPoint(clang,at,.65f*AudioListener.volume);
    }
}
