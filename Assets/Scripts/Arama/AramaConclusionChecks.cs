#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Linq;
using UnityEngine;
// Compatibility entry point. Historical miniboss-only checks: Tools/QA/Legacy.
public sealed class AramaConclusionChecks : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap(){if(Environment.GetCommandLineArgs().Contains("-aramaConclusionQA"))new GameObject("Arama conclusion verification").AddComponent<AramaConclusionChecks>();}
    void Start(){new GameObject("Arama full chapter verification").AddComponent<AramaChapterChecks>();Destroy(gameObject);}
}
#endif
