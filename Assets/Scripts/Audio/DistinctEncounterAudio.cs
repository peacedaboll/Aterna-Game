using UnityEngine;
using System.Collections.Generic;
public static class DistinctEncounterAudio
{
    static readonly Dictionary<string,AudioClip> clips=new Dictionary<string,AudioClip>();
    static AudioClip Load(string key){if(!clips.TryGetValue(key,out var clip)){clip=Resources.Load<AudioClip>("Audio/Music/"+key);clips[key]=clip;}return clip;}
    public static AudioClip Music(FinalEncounter main,VesperEncounter secret)
    {
        if(main&&main.Engaged)return Load("NamelessHour");
        if(secret&&secret.Engaged)return Load("VesperDuel");return null;
    }
    public static bool Cue(bool final,string action)
    {
        var cue=action=="warn"?Aterna.Audio.SoundCue.BossWarning:action=="death"?Aterna.Audio.SoundCue.BossDeath:action=="hurt"?Aterna.Audio.SoundCue.EnemyHurt:action=="cast"?Aterna.Audio.SoundCue.BossWave:Aterna.Audio.SoundCue.BossStrike;
        return Aterna.Audio.AternaAudio.Play(cue);
    }
}
