using UnityEngine;

namespace Aterna.Arama
{
    public sealed class AramaPendulum : MonoBehaviour
    {
        public Transform weight;
        public LineRenderer chain;
        public float length = 2.8f;
        public float amplitude = 48f;
        public float period = 3.5f;
        public float phaseOffset;
        private float clock;
        private Rigidbody2D body;

        private void Awake() { if (weight) body = weight.GetComponent<Rigidbody2D>(); }

        private void FixedUpdate()
        {
            if (!weight) return;
            clock += Time.fixedDeltaTime;
            float angle = Mathf.Sin(clock * Mathf.PI * 2f / Mathf.Max(0.5f, period) + phaseOffset) * amplitude;
            Vector3 local = Quaternion.Euler(0f, 0f, angle) * (Vector3.down * length);
            Vector2 position = transform.TransformPoint(local);
            if (body) body.MovePosition(position); else weight.position = position;
            if (chain)
            {
                chain.SetPosition(0, chain.useWorldSpace ? transform.position : Vector3.zero);
                chain.SetPosition(1, chain.useWorldSpace ? (Vector3)position : transform.InverseTransformPoint(position));
            }
        }
    }
}
