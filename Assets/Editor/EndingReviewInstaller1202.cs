#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;

[InitializeOnLoad]
public static class EndingReviewInstaller1202
{
    const string Dir="docs/endings-2026-12-02/";
    static EndingReviewInstaller1202(){EditorApplication.update+=Tick;}
    static void Tick()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists("Temp/ending1202.request"))return;
        string mode=File.ReadAllText("Temp/ending1202.request").Trim();File.Delete("Temp/ending1202.request");Directory.CreateDirectory(Dir);
        try{
            if(mode=="import")EncounterScoreComposer.Compose();
            if(mode=="build-smoke")BuildSmoke();
            File.WriteAllText(Dir+mode+".result","PASS");
        }catch(Exception e){File.WriteAllText(Dir+mode+".result",e.ToString());Debug.LogException(e);}
    }
    static void BuildSmoke()
    {
        string company=PlayerSettings.companyName,product=PlayerSettings.productName;
        File.WriteAllText(Dir+"player-identity-before-build.txt",company+"\n"+product);
        try{
            PlayerSettings.companyName="AternaQA";PlayerSettings.productName="EndingSmoke20261202";Directory.CreateDirectory("Temp/EndingSmoke1202");
            var report=BuildPipeline.BuildPlayer(EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray(),"Temp/EndingSmoke1202/AternaEndingQA.exe",BuildTarget.StandaloneWindows64,BuildOptions.Development|BuildOptions.CompressWithLz4HC);
            File.WriteAllText(Dir+"standalone-build.txt",report.summary.result+"\nErrors="+report.summary.totalErrors+" Warnings="+report.summary.totalWarnings+"\nSeconds="+report.summary.totalTime.TotalSeconds);
            if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new Exception("Standalone smoke build failed");
        }finally{PlayerSettings.companyName=company;PlayerSettings.productName=product;AssetDatabase.SaveAssets();}
        File.WriteAllText(Dir+"player-identity-restored.txt",PlayerSettings.companyName+"\n"+PlayerSettings.productName);
    }
}
#endif
