using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.IO;

public static class DarkroomBuild {
    public const string PathName="Assets/Game/Darkroom/Proyavochnaya.unity";
    [MenuItem("Darkroom/Build Windows preview")]
    public static void Build(){
        if(!File.Exists(PathName)){
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            new GameObject("Проявочная — прототип").AddComponent<Darkroom>();
            EditorSceneManager.SaveScene(scene,PathName);
        }
        // BuildPipeline unloads transient materials when it restores the scene.
        // Drop the temporary preview first. Sync recreates it after the build.
        DarkroomPreview.Close();
        var level=EditorSceneManager.OpenScene(PathName);
        if(!System.Array.Exists(level.GetRootGameObjects(),root=>root.GetComponent<Darkroom>()!=null))
            throw new System.Exception("Darkroom component missing in "+PathName);
        foreach(var name in new[]{"Emulsion","Tape","Letter","ClockCover"}){
            var shader=Resources.Load<Shader>(name);
            if(!shader||ShaderUtil.ShaderHasError(shader))throw new System.Exception(name);
        }
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
            scenes=new[]{PathName},locationPathName="Builds/Darkroom/Darkroom.exe",
            target=BuildTarget.StandaloneWindows64,options=BuildOptions.None});
        if(report.summary.result!=BuildResult.Succeeded)throw new System.Exception(report.summary.result.ToString());
    }
}
