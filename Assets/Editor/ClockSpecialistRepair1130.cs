#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class ClockSpecialistRepair1130
{
    static ClockSpecialistRepair1130(){EditorApplication.update+=Tick;}
    static void Tick()
    {
        const string request="Temp/clock-specialists.request";if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists(request))return;File.Delete(request);
        try{Install();File.WriteAllText("Temp/clock-specialists.result","PASS");}catch(Exception e){File.WriteAllText("Temp/clock-specialists.result",e.ToString());Debug.LogException(e);}
    }
    static void Install()
    {
        if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)throw new Exception("Save active scene before authoring");string previous=UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
        var set=ClockArt.Current;set.specialists=BatavaRevisionInstaller.ImportSheet("Assets/Art/ClockCity/SpecialistsV2.png",4,4,false,100);set.specialistBounds=set.specialists.Select(AramaLevelBuilder.OpaqueBounds).ToArray();EditorUtility.SetDirty(set);AssetDatabase.SaveAssets();
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/CTown.unity");if(!GameObject.Find("Clock specialists 1130"))
        {
            var root=new GameObject("Clock specialists 1130").transform;root.SetParent(UnityEngine.Object.FindObjectOfType<ClockWorld>().transform);var actors=UnityEngine.Object.FindObjectsOfType<ClockEnemy>();
            var guard=UnityEngine.Object.Instantiate(actors.First(e=>!e.moth).gameObject);guard.name="Shield sentinel";guard.transform.SetParent(root);guard.transform.position=new Vector3(25,1.35f);guard.GetComponent<ClockEnemy>().shield=true;guard.GetComponent<ClockEnemy>().stableId="shield-market";
            var source=actors.First(e=>e.moth);foreach(var at in new[]{new Vector2(102,13),new Vector2(122,16)}){var g=UnityEngine.Object.Instantiate(source.gameObject);g.name="Clock hunter";g.transform.SetParent(root);g.transform.position=at;var actor=g.GetComponent<ClockEnemy>();actor.hunter=true;actor.stableId="hunter-"+at.x;}
            var replaced=actors.FirstOrDefault(a=>a.stableId=="market-2");if(replaced)UnityEngine.Object.DestroyImmediate(replaced.gameObject);
        }
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);EditorSceneManager.OpenScene(previous);
    }
}
#endif
