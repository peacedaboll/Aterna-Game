using UnityEngine;
public class AramaMap : MonoBehaviour
{
    public GameObject completedPanel;
    public void AramaPress()
    {
        SceneDelayLoader.LoadSelectedScene("Arama");
    }
}
