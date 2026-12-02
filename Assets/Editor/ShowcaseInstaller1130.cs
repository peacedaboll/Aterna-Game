#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor.Animations;
[InitializeOnLoad]
public static class ShowcaseInstaller1130
{
    static ShowcaseInstaller1130(){EditorApplication.update+=Tick;}
    [Serializable]class Backup{public string[] keys,values;public bool[] existed;public bool hadTraining,hadSecondCycle;public int training,secondCycle;}
    static void Tick(){if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        if(File.Exists("Temp/showcase.build")){File.Delete("Temp/showcase.build");string output="Builds/Showcase-2026-11-30/Aterna.exe";Directory.CreateDirectory(Path.GetDirectoryName(output));var report=BuildPipeline.BuildPlayer(EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray(),output,BuildTarget.StandaloneWindows64,BuildOptions.None);File.WriteAllText("docs/showcase-2026-11-30/build.txt",report.summary.result+"\nErrors="+report.summary.totalErrors+" Warnings="+report.summary.totalWarnings+"\nBytes="+report.summary.totalSize+"\nDuration="+report.summary.totalTime+"\nOutput="+Path.GetFullPath(output));return;}
        if(File.Exists("Temp/showcase-recover.request")){File.Delete("Temp/showcase-recover.request");var b=JsonUtility.FromJson<Backup>(File.ReadAllText("Temp/game-repair-1130-profile.json"));for(int i=0;i<b.keys.Length;i++){if(b.existed[i])PlayerPrefs.SetString(b.keys[i],b.values[i]);else PlayerPrefs.DeleteKey(b.keys[i]);}if(File.ReadAllText("Temp/game-repair-1130-profile.json").Contains("hadSecondCycle")){if(b.hadSecondCycle)PlayerPrefs.SetInt(CharacterSelection.SecondCycleKey,b.secondCycle);else PlayerPrefs.DeleteKey(CharacterSelection.SecondCycleKey);}if(b.hadTraining)PlayerPrefs.SetInt(CampaignProgress.TrainingKey,b.training);else PlayerPrefs.DeleteKey(CampaignProgress.TrainingKey);PlayerPrefs.Save();DifficultyRules.VerificationOverride=null;CampaignSaveJournal.OverridePath=null;Aterna.Arama.AramaProgress.Reload();Aterna.Batava.BatavaProgress.Reload();ClockProgress.Reload();File.WriteAllText("Temp/showcase-recovery.result","PASS exact raw profile restored="+b.keys.Select((k,i)=>b.existed[i]?PlayerPrefs.GetString(k)==b.values[i]:!PlayerPrefs.HasKey(k)).All(x=>x));}
        if(!File.Exists("Temp/showcase.install"))return;File.Delete("Temp/showcase.install");try{BatavaRevisionInstaller.ImportSheet("Assets/Resources/Showcase/FinalAtmospheres.png",2,2,false,100);Defence();AssetDatabase.SaveAssets();File.WriteAllText("Temp/showcase-install.result","PASS");}catch(Exception e){File.WriteAllText("Temp/showcase-install.result",e.ToString());}}
    static void Defence()
    {
        var props=AssetDatabase.LoadAssetAtPath<ShowcaseProps>("Assets/Resources/Showcase/Props.asset");if(!props){props=ScriptableObject.CreateInstance<ShowcaseProps>();AssetDatabase.CreateAsset(props,"Assets/Resources/Showcase/Props.asset");}props.sprites=BatavaRevisionInstaller.ImportSheet("Assets/Resources/Showcase/ShowcaseProps.png",2,2,false,100);props.bounds=props.sprites.Select(AramaLevelBuilder.OpaqueBounds).ToArray();EditorUtility.SetDirty(props);
        string path="Assets/Art/PlayerUnified/WandererDefenceV3.png";
        typeof(PlayerAnimationInstaller).GetMethod("Normalize",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic).Invoke(null,new object[]{path,4,4,"Defence_",0,Enumerable.Range(4,7).ToArray(),new Func<int,float>(i=>.5f),true});
        var sprites=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s=>s.name).ToArray();foreach(var guid in AssetDatabase.FindAssets("t:PlayerAnimationSet")){var set=AssetDatabase.LoadAssetAtPath<PlayerAnimationSet>(AssetDatabase.GUIDToAssetPath(guid));var controller=(AnimatorController)set.controller;var machine=controller.layers[0].stateMachine;string[] names={"Guard","WallSlide","WallJump","Parry"};var actions=set.actions.Where(a=>!names.Contains(a.name)).ToList();
        foreach(var t in machine.anyStateTransitions.ToArray())if(t.destinationState&&names.Contains(t.destinationState.name))machine.RemoveAnyStateTransition(t);foreach(var state in machine.states.ToArray())if(names.Contains(state.state.name))machine.RemoveState(state.state);
        for(int row=0;row<4;row++){
            var frames=row==0?new[]{sprites[0],sprites[2],sprites[0],sprites[2]}:row==2?new[]{sprites[8],sprites[9],sprites[10],sprites[10]}:sprites.Skip(row*4).Take(4).ToArray();string clipPath="Assets/Art/PlayerUnified/Clips/"+names[row]+".anim";var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);if(!clip){clip=new AnimationClip();AssetDatabase.CreateAsset(clip,clipPath);}clip.frameRate=12;var keys=new ObjectReferenceKeyframe[5];for(int f=0;f<5;f++)keys[f]=new ObjectReferenceKeyframe{time=f/12f,value=frames[Mathf.Min(f,3)]};AnimationUtility.SetObjectReferenceCurve(clip,new EditorCurveBinding{path="",type=typeof(SpriteRenderer),propertyName="m_Sprite"},keys);var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=row<2;AnimationUtility.SetAnimationClipSettings(clip,settings);var state=machine.AddState(names[row]);state.motion=clip;state.writeDefaultValues=false;var transition=machine.AddAnyStateTransition(state);transition.hasExitTime=false;transition.duration=0;transition.canTransitionToSelf=false;transition.AddCondition(AnimatorConditionMode.Equals,actions.Count,"VisualState");actions.Add(new PlayerAnimationSet.Action{name=names[row],sprites=frames,clip=clip,duration=4/12f,loop=row<2});EditorUtility.SetDirty(clip);
        }set.actions=actions.ToArray();EditorUtility.SetDirty(set);EditorUtility.SetDirty(controller);}
    }
}
#endif
