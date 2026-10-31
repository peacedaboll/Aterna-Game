using UnityEngine;

public class UIFollower : MonoBehaviour
{
    public Transform target; // —юда перетащишь Player в инспекторе
    public Vector3 offset;   // —мещение над головой (например, X: 0, Y: 1.5, Z: 0)

    void LateUpdate() // LateUpdate лучше, чтобы UI двигалс€ после движени€ игрока и не дергалс€
    {
        if (target != null)
        {
            transform.position = target.position + offset;
        }
    }
}