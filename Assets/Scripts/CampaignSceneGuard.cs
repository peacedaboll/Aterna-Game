using UnityEngine;
using UnityEngine.SceneManagement;

// Unfinished chapters remain accessible as previews with a working return.
public static class CampaignSceneGuard
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Install(){SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded;}
    static void Loaded(Scene scene,LoadSceneMode mode){if(scene.name=="CTown"&&!Object.FindObjectOfType<ClockWorld>()){Time.timeScale=1;new GameObject("CTown preview").AddComponent<ChapterPreview>();}}
}
