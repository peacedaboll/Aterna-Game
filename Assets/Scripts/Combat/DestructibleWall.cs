using UnityEngine;
public class DestructibleWall:MonoBehaviour
{
    [Min(1)]public int seedHits=1;int received;
    public void HitBySeed(){received++;if(received>=seedHits)DestroyWall();else Aterna.Arama.BriarBurst.Spawn(transform.position,Vector2.up,5);}
    public void DestroyWall(){Aterna.Audio.AternaAudio.At(Aterna.Audio.SoundCue.Break,transform.position);Destroy(gameObject);}
}
