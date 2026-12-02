using UnityEngine;
using Aterna.Arama;

public sealed class TechniqueBramble : MonoBehaviour
{
    public string persistentId;
    public bool Broken {get;private set;}
    void Start(){if(!string.IsNullOrEmpty(persistentId)&&AramaProgress.Has(persistentId))Open();}
    public void Break(){if(Broken)return;if(!string.IsNullOrEmpty(persistentId))AramaProgress.Collect(persistentId);Open();BriarBurst.Spawn(transform.position,Vector2.up,14);Aterna.Audio.AternaAudio.At(Aterna.Audio.SoundCue.Break,transform.position);}
    void Open(){Broken=true;foreach(var c in GetComponents<Collider2D>())c.enabled=false;foreach(var r in GetComponentsInChildren<SpriteRenderer>())r.enabled=false;}
}
