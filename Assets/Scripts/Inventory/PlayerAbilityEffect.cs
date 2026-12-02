using UnityEngine;
public sealed class PlayerAbilityEffect : MonoBehaviour
{
    LineRenderer line; Material material; float age; bool healing; Transform owner;
    public static void Spawn(Transform actor, bool heal)
    {
        var effect = new GameObject(heal ? "Moss restoration" : "Thorn cleave").AddComponent<PlayerAbilityEffect>();
        effect.owner = actor; effect.healing = heal;
        effect.material = new Material(Shader.Find("Sprites/Default"));
        effect.line = effect.gameObject.AddComponent<LineRenderer>();
        effect.line.sharedMaterial = effect.material; effect.line.sortingOrder = 14;
        effect.line.positionCount = 19; effect.line.startWidth = .09f; effect.line.endWidth = .02f;
    }
    void Update()
    {
        if (!owner) { Destroy(gameObject); return; }
        // An interrupted wind-up must not produce a slash after its hit was cancelled.
        var cast = owner.GetComponent<PlayerAbilities>();
        if (cast && !cast.IsBusy && age < (healing ? .8f : .45f)) { Destroy(gameObject); return; }
        age += Time.deltaTime;
        if(!healing&&age<.22f){line.enabled=false;return;}line.enabled=true;
        float side = owner.localScale.x < 0 ? -1 : 1;
        for (int i = 0; i < line.positionCount; i++)
        {
            float angle = healing ? i * Mathf.PI * 2 / 18 : Mathf.Lerp(-1.3f, 1.3f, i / 18f);
            Vector2 point = healing ? new Vector2(Mathf.Cos(angle) * .75f, Mathf.Sin(angle) * .25f - .7f + age) :
                new Vector2(Mathf.Cos(angle) * side * (2.4f + age), Mathf.Sin(angle) * 1.2f);
            line.SetPosition(i, owner.position + (Vector3)point);
        }
        var color = healing ? new Color(.35f, 1, .65f, 1 - age / .65f) : new Color(.9f, .8f, .35f, 1 - age / .65f);
        line.startColor = line.endColor = color;
        if (age >= .65f) Destroy(gameObject);
    }
    void OnDestroy() { if (material) Destroy(material); }
}
