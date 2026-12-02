using UnityEngine;
namespace Aterna.Arama
{
    public sealed class AramaChapterGate:MonoBehaviour
    {
        public bool afterFinalBoss;
        void OnEnable(){AramaProgress.Changed+=Refresh;Refresh();}
        void OnDisable(){AramaProgress.Changed-=Refresh;}
        void Refresh(){bool open=afterFinalBoss?AramaProgress.FinalBossDefeated:AramaProgress.BossDefeated&&AramaProgress.CleansedNodes==3;foreach(var c in GetComponentsInChildren<Collider2D>(true))c.enabled=!open;foreach(var s in GetComponentsInChildren<SpriteRenderer>(true))s.enabled=!open;}
    }
}
