using System;
using UnityEngine;

namespace Aterna.Audio
{
    public enum SoundCue
    {
        Hover, Click, Adjust, Pause, Resume, Step, Jump, Land, Sword, Hit,
        PlayerHurt, PlayerDeath, EnemyHurt, EnemyDeath, WispAttack, CrawlerAttack,
        ThornFire, ThornHit, Grapple, Equip, Pickup, Upgrade, Checkpoint,
        TrapWarning, TrapRise, Crumble, Break, Gate, BossWarning, BossStrike,
        BossWave, BossDeath, Victory
    }

    [CreateAssetMenu(menuName = "Aterna/Audio bank")]
    public sealed class AternaAudioBank : ScriptableObject
    {
        public AudioClip menuMusic, explorationMusic, bossMusic;
        [Range(0, 1)] public float menuGain = .28f, explorationGain = .23f, bossGain = .21f;
        [Min(.1f)] public float crossfadeSeconds = 1.4f;
        public Cue[] cues;

        [Serializable] public sealed class Cue
        {
            public SoundCue id;
            public AudioClip[] clips;
            public float[] calibration;
            [Range(0, 1)] public float gain = .3f;
            public Vector2 pitch = new Vector2(.96f, 1.04f);
            [Min(0)] public float minimumInterval = .04f;
            public bool ui;
        }
    }
}
