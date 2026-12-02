using UnityEngine;

namespace Aterna.Arama
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class AramaShockwave : MonoBehaviour
    {
        public float speed = -5f;
        public float lifetime = 5f;
        private Rigidbody2D body;
        private void Awake() { body = GetComponent<Rigidbody2D>(); }
        private void FixedUpdate()
        {
            lifetime -= Time.fixedDeltaTime;
            if (lifetime <= 0f) { Destroy(gameObject); return; }
            body.MovePosition(body.position + Vector2.right * speed * Time.fixedDeltaTime);
        }
    }
}
