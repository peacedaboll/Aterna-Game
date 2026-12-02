using UnityEngine;

namespace Aterna.Arama
{
    /// <summary>Art-only attack poses. Never resizes or rotates gameplay colliders.</summary>
    public sealed class AramaBossGrabAnimation : MonoBehaviour
    {
        public SpriteRenderer idleVisual;
        public AnimationClip anticipation, hold, throwing;
        public AnimationClip livingIdle, slam, cast, roar, pursuit;
        public AnimationClip death;
        public RuntimeAnimatorController controller;
        public Sprite restraintSprite;
        public float holdSeconds = 0.85f;
        public float recoverySeconds = 0.4f;
        public bool IsShowing => actionVisual && actionVisual.enabled && actionVisual.sprite;
        public string Phase { get; private set; } = "Idle";

        private SpriteRenderer actionVisual;
        private Animator poseAnimator;
        private SpriteRenderer roots;
        private float facing = -1f;
        private bool defeated;

        private void Awake()
        {
            var art = new GameObject("MorGrath grab poses");
            art.transform.SetParent(transform, false);
            actionVisual = art.AddComponent<SpriteRenderer>();
            art.AddComponent<SpritePoseBlend>();
            actionVisual.enabled = false;
            poseAnimator = art.AddComponent<Animator>();
            poseAnimator.runtimeAnimatorController = controller;
            poseAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            poseAnimator.speed = 0f;
            if (idleVisual)
            {
                actionVisual.sortingLayerID = idleVisual.sortingLayerID;
                actionVisual.sortingOrder = idleVisual.sortingOrder;
            }
            var cuff = new GameObject("Gripping roots");
            cuff.transform.SetParent(transform, false);
            roots = cuff.AddComponent<SpriteRenderer>();
            roots.sprite = restraintSprite;
            roots.sortingOrder = 12;
            roots.enabled = false;
        }

        public void Face(float direction) { facing = direction < 0 ? -1f : 1f; }

        public void Show(string phase, float normalizedTime)
        {
            if (defeated && phase != "Death") return;
            var clip = phase == "Anticipation" ? anticipation : phase == "Hold" ? hold : phase == "Throw" ? throwing :
                phase == "Slam" ? slam : phase == "Cast" ? cast : phase == "Roar" ? roar : phase == "Pursuit" ? pursuit : phase == "Death" ? death : livingIdle;
            if (!clip || !actionVisual || !controller) return;
            Phase = phase;
            actionVisual.enabled = true;
            idleVisual.enabled = false;
            poseAnimator.Play(phase, 0, Mathf.Min(0.9999f, Mathf.Clamp01(normalizedTime)));
            poseAnimator.Update(0f);
            // Artwork faces left. Mirror the complete canvas around the trunk pivot.
            actionVisual.transform.localScale = new Vector3(facing < 0 ? 1f : -1f, 1f, 1f);
            actionVisual.transform.localPosition = Vector3.zero;
            actionVisual.transform.localRotation = Quaternion.identity;
            actionVisual.color = idleVisual.color;
            if(phase!="Death"&&phase!="Hold"&&phase!="Throw"&&phase!="LivingIdle"&&phase!="Pursuit"){
                float t=Mathf.Clamp01(normalizedTime);float pulse=Mathf.Sin(t*Mathf.PI);float side=facing;
                actionVisual.transform.localPosition=new Vector3(side*pulse*.12f,-pulse*.035f,0);
                actionVisual.transform.localRotation=Quaternion.Euler(0,0,-side*pulse*2.5f);
                actionVisual.transform.localScale=Vector3.Scale(actionVisual.transform.localScale,new Vector3(1+pulse*.02f,1-pulse*.018f,1));
            }
        }

        public void ShowLivingIdle(float time, float direction, bool enraged)
        {
            if (!livingIdle) return;
            Face(direction);
            float breath = Mathf.Sin(time * (enraged ? 3.2f : 1.9f));
            Show("LivingIdle", Mathf.Repeat(time * (enraged ? 0.85f : 0.55f), 1f));
            actionVisual.transform.localScale = Vector3.Scale(actionVisual.transform.localScale,
                new Vector3(1f - breath * 0.008f, 1f + breath * 0.012f, 1));
            actionVisual.transform.localPosition = Vector3.up * (breath * 0.035f);
            actionVisual.transform.localRotation = Quaternion.Euler(0, 0, breath * 0.65f);
        }

        public void ShowPursuit(float time, float direction, bool enraged)
        {
            if(pursuit){Face(direction);Show("Pursuit",Mathf.Repeat(time*(enraged?1.8f:1.4f),1));}
            else ShowLivingIdle(time, direction, enraged);
            if (!actionVisual || defeated) return;
            // Sample the existing native Animator poses, adding weight transfer
            // around the root pivot. Gameplay colliders remain upright.
            float stride = time * (enraged ? 8f : 6f);
            actionVisual.transform.localPosition = Vector3.up * (Mathf.Abs(Mathf.Sin(stride)) * .04f);
            actionVisual.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(stride) * 1.2f);
        }

        public void BindRoots(Collider2D playerShape)
        {
            if (!roots || !restraintSprite || !playerShape) return;
            roots.enabled = true;
            roots.transform.position = playerShape.bounds.center;
            float size = (playerShape.bounds.size.x + 0.35f) / (restraintSprite.bounds.size.x * 0.8f);
            roots.transform.localScale = Vector3.one * size;
            roots.flipX = facing > 0;
        }

        public void ReleaseRoots() { if (roots) roots.enabled = false; }

        public void ResetPose()
        {
            Phase = defeated ? "Defeated" : "Idle";
            if (actionVisual) actionVisual.enabled = false;
            ReleaseRoots();
            if (idleVisual) idleVisual.enabled = !defeated;
        }

        public void BeginDeath()
        {
            defeated = true;
            ReleaseRoots();
            if (poseAnimator) poseAnimator.enabled = true;
        }

        public void SetDeathAlpha(float alpha)
        {
            if (actionVisual) actionVisual.color = new Color(1f, 1f, 1f, alpha);
        }

        public void HideDefeated()
        {
            defeated = true;
            ResetPose();
            if (poseAnimator) poseAnimator.enabled = false;
        }

        private void OnDisable() { ResetPose(); }
    }
}
