#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
[InitializeOnLoad]
public static class InventoryReview
{
    static InventoryReview(){EditorApplication.update+=()=>{if(EditorApplication.isCompiling)return;if(EditorApplication.isPlaying&&Object.FindObjectOfType<InventoryAbilityChecks>())EditorApplication.QueuePlayerLoopUpdate();if(!EditorApplication.isPlayingOrWillChangePlaymode&&File.Exists("Temp/inventory-check.request")){File.Delete("Temp/inventory-check.request");SessionState.SetBool("Inventory.QA",true);EditorApplication.isPlaying=true;}};EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("Inventory.QA",false)){SessionState.SetBool("Inventory.QA",false);var check=new GameObject("Inventory and abilities verification").AddComponent<InventoryAbilityChecks>();check.Manual=File.Exists("Temp/inventory-manual.request");if(check.Manual)File.Delete("Temp/inventory-manual.request");}};}
}
#endif
