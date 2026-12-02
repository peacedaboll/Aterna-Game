using UnityEngine;
using TMPro;
namespace Aterna.Arama
{
    public sealed class RootPassage : MonoBehaviour
    {
        public Vector2 travel = Vector2.right * 4f;
        public bool entersDepths;
        public TextMeshPro hint;
        public Collider2D seal;
        Transform player;
        void Start(){var p=GameObject.FindGameObjectWithTag("Player");if(p)player=p.transform;}
        void Update(){if(!hint||!player)return;bool near=Vector2.Distance(player.position,transform.position)<2.6f;hint.gameObject.SetActive(near&&Time.timeScale>0);hint.text=VesperPlayer.Selected?RootwaysText.Pick("SHIFT · Теневая поступь","SHIFT · Shadow passage"):AramaProgress.RootStepUnlocked?RootwaysText.Pick("SHIFT — Корневой шаг","SHIFT — Rootstep"):RootwaysText.Pick("Корни подчиняются Хранителю леса","These roots obey the forest's Regent");}
        public bool TryTraverse(AramaRootStep step)
        {return TryTraverseActor(step?step.gameObject:null);}
        public bool TryTraverseActor(GameObject step)
        {
            if(!step||Vector2.Distance(step.transform.position,transform.position)>2.6f)return false;
            Vector2 from=step.transform.position;
            // Horizontal passages can be entered from either side. Floor seals go down.
            Vector2 offset=travel;
            if(Mathf.Abs(travel.x)>.1f)offset.x=Mathf.Sign(transform.position.x-from.x)*Mathf.Abs(travel.x);
            Vector2 destination=from+offset;
            foreach(var hit in Physics2D.LinecastAll(from,destination,1<<3))
                if(hit.collider && hit.collider!=seal && !hit.collider.isTrigger && !hit.collider.usedByEffector)return false;
            var shape=step.GetComponent<Collider2D>();Vector2 center=destination+(Vector2)shape.bounds.center-from;
            foreach(var hit in Physics2D.OverlapBoxAll(center,(Vector2)shape.bounds.size*.92f,0,1<<3))
                if(hit!=seal&&!hit.isTrigger&&!hit.usedByEffector)return false;
            if(entersDepths)step.GetComponent<AramaDepths>().Enter();
            step.GetComponent<PlayerController>().ApplyBossKnockback(Vector2.zero,.15f);
            step.GetComponent<Rigidbody2D>().position=destination;step.transform.position=destination;Physics2D.SyncTransforms();
            Aterna.Audio.AternaAudio.At(Aterna.Audio.SoundCue.Grapple,destination);BriarBurst.Spawn(from,offset.normalized,7);BriarBurst.Spawn(destination,-offset.normalized,7);return true;
        }
    }
    public static class RootwaysText
    {
        public static string Pick(string ru,string en)=>(GameSettings.RuntimeLanguage==GameLanguage.Russian?ru:en).Replace(" — ",": ").Replace("—",":");
    }
}
