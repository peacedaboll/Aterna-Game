using UnityEngine;
using TMPro;
namespace Aterna.Arama
{
    public sealed class AramaRootNode : MonoBehaviour
    {
        public string nodeId;
        public Health guardian;
        public SpriteRenderer visual;
        public TextMeshPro hint;
        PlayerController player;Health hp;
        public bool CanCleanse=>player&&hp&&!hp.IsDead&&!player.IsControlLocked&&Time.timeScale>0&&AramaProgress.BossDefeated&&(!guardian||guardian.IsDead)&&!AramaProgress.HasNode(nodeId)&&Vector2.Distance(player.transform.position,transform.position+Vector3.up)<2.8f;
        void Start(){player=FindObjectOfType<PlayerController>();if(player)hp=player.GetComponent<Health>();if(AramaProgress.HasNode(nodeId)&&guardian)guardian.gameObject.SetActive(false);}
        void Update(){bool done=AramaProgress.HasNode(nodeId);if(visual)visual.color=done?new Color(.4f,1,.85f):new Color(.9f,.55f,1);if(hint){bool near=player&&Vector2.Distance(player.transform.position,transform.position+Vector3.up)<3.3f;hint.gameObject.SetActive(near&&Time.timeScale>0&&!hp.IsDead);hint.text=done?RootwaysText.Pick("Узел очищен","Node cleansed"):guardian&&!guardian.IsDead?RootwaysText.Pick("Сначала одолей защитника","Defeat the guardian first"):RootwaysText.Pick("E · очистить узел","E · cleanse node");}if(Input.GetKeyDown(KeyCode.E))TryCleanse();}
        public bool TryCleanse(){if(!CanCleanse||!AramaProgress.CleanseNode(nodeId))return false;BriarBurst.Spawn(transform.position+Vector3.up,Vector2.up,12);Aterna.Audio.AternaAudio.Play(Aterna.Audio.SoundCue.Upgrade);var hud=FindObjectOfType<PlayerHUD>();if(hud)hud.ShowNotification(AramaProgress.CleansedNodes==3?RootwaysText.Pick("Узлы очищены · 3 / 3","Roots cleansed · 3 / 3"):RootwaysText.Pick("Узел очищен · ","Node cleansed · ")+AramaProgress.CleansedNodes+" / 3");return true;}
    }
}
