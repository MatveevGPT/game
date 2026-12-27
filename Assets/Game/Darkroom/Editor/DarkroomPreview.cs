using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Keep generated geometry outside the user's scene and out of builds.
[InitializeOnLoad]
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
public static class DarkroomPreview {
    const string Key="Darkroom.LivePreview";
    const string TogglePath="Darkroom/Live Preview";
    static Scene preview;
    static Darkroom room;
    internal static Darkroom Interior => room;
    static bool enabled => SessionState.GetBool(Key,false);
    static bool Available => !EditorApplication.isPlayingOrWillChangePlaymode &&
        !BuildPipeline.isBuildingPlayer && SceneManager.GetActiveScene().path==DarkroomBuild.PathName;

    static DarkroomPreview(){
        if(Application.isBatchMode)return;
        EditorApplication.update+=Sync;
        EditorApplication.playModeStateChanged+=state=>{
            if(state==PlayModeStateChange.ExitingEditMode)Close();
            if(state==PlayModeStateChange.EnteredEditMode)SessionState.EraseBool(DarkroomRuntime.ReviewKey);
        };
        AssemblyReloadEvents.beforeAssemblyReload+=Close;
        EditorApplication.quitting+=Close;
        SceneView.duringSceneGui+=Draw;
    }

    // A domain reload can finish before the editor has restored the active scene.
    static void Sync(){
        if(EditorApplication.isCompiling || EditorApplication.isUpdating)return;
        if(enabled && Available){
            if(!room)Refresh();
        }else if(room)Close();
    }

    [MenuItem(TogglePath)]
    static void Toggle(){
        SessionState.SetBool(Key,!enabled);
        Refresh();
        if(room)Hall();
    }
    [MenuItem(TogglePath,true)]
    static bool CanToggle(){
        Menu.SetChecked(TogglePath,enabled);
        return enabled || Available;
    }

    [MenuItem("Darkroom/Refresh Preview")]
    public static void Refresh(){
        Close();
        if(!Available || !enabled)return;
        try {
            preview=EditorSceneManager.NewPreviewScene();
            EditorSceneManager.SetSceneCullingMask(preview,SceneCullingMasks.MainStageSceneViewObjects);
            var root=new GameObject("Проявочная • предпросмотр"){hideFlags=HideFlags.HideAndDontSave};
            SceneManager.MoveGameObjectToScene(root,preview);
            room=root.AddComponent<Darkroom>();
            room.BuildEditorInterior();
            SceneView.RepaintAll();
        } catch {
            SessionState.SetBool(Key,false);
            Close();
            throw;
        }
    }
    internal static void Close(){
        if(room)room.ReleaseEditorInterior();
        room=null;
        if(preview.IsValid())EditorSceneManager.ClosePreviewScene(preview);
        preview=default;
        SceneView.RepaintAll();
    }

    [MenuItem("Darkroom/Watch walkthrough (5 scares)")]
    static void Watch(){
        if(!Available)return;
        SessionState.SetBool(DarkroomRuntime.ReviewKey,true);
        EditorApplication.EnterPlaymode();
    }
    [MenuItem("Darkroom/Watch walkthrough (5 scares)",true)]
    static bool CanWatch()=>Available;

    [MenuItem("Darkroom/View/Hall")]
    static void Hall()=>Look(new(-1.86f,1.65f,-2.36f),2.2f,19);
    [MenuItem("Darkroom/View/Desk")]
    static void Desk()=>Look(new(-1.63f,1.58f,-1.52f),12,-17);
    [MenuItem("Darkroom/View/Waiting room")]
    static void Waiting()=>Look(new(-.74f,1.61f,-1.38f),4,68);
    [MenuItem("Darkroom/View/Joinery")]
    static void Casework()=>Look(new(.66f,1.18f,-1.85f),15,-44);
    [MenuItem("Darkroom/View/Settee")]
    static void Upholstery()=>Look(new(1.31f,1.22f,-.48f),14,84);
    [MenuItem("Darkroom/View/Lab")]
    static void Lab()=>Look(new(2.12f,1.61f,3.8f),6,1);
    [MenuItem("Darkroom/View/Archive")]
    static void Archive()=>Look(new(-2.01f,1.59f,3.23f),5,0);
    [MenuItem("Darkroom/View/Basin")]
    static void Basin()=>Look(new(.82f,1.64f,5.46f),32,-2);
    static void Look(Vector3 position,float pitch,float yaw){
        if(!Available)return;
        if(!room){SessionState.SetBool(Key,true);Refresh();}
        var view=SceneView.lastActiveSceneView ?? EditorWindow.GetWindow<SceneView>();
        view.Focus();
        view.in2DMode=false;
        var rot=Quaternion.Euler(pitch,yaw,0);
        view.orthographic=false;
        view.LookAtDirect(position,rot,1.6f);
        view.pivot=position+rot*Vector3.forward*view.cameraDistance;
        view.Repaint();
    }
    static void Draw(SceneView view){
        if(!room || !Available || PrefabStageUtility.GetCurrentPrefabStage()!=null)return;
        if(Event.current.type==EventType.Repaint)room.PreviewEye(view.camera.transform.position);
        Handles.BeginGUI();
        GUILayout.BeginArea(new Rect(55,10,790,32));
        GUILayout.BeginHorizontal(EditorStyles.toolbar);
        if(GUILayout.Button("Зал",EditorStyles.toolbarButton))Hall();
        if(GUILayout.Button("Стойка",EditorStyles.toolbarButton))Desk();
        if(GUILayout.Button("Ожидание",EditorStyles.toolbarButton))Waiting();
        if(GUILayout.Button("Фасад",EditorStyles.toolbarButton))Casework();
        if(GUILayout.Button("Диван",EditorStyles.toolbarButton))Upholstery();
        if(GUILayout.Button("Лаборатория",EditorStyles.toolbarButton))Lab();
        if(GUILayout.Button("Мойка",EditorStyles.toolbarButton))Basin();
        if(GUILayout.Button("Архив",EditorStyles.toolbarButton))Archive();
        if(GUILayout.Button("Обновить",EditorStyles.toolbarButton))EditorApplication.delayCall+=Refresh;
        if(GUILayout.Button("Показ · 5 скримеров",EditorStyles.toolbarButton))EditorApplication.delayCall+=Watch;
        if(GUILayout.Button("×",EditorStyles.toolbarButton))EditorApplication.delayCall+=Toggle;
        GUILayout.EndHorizontal();
        GUILayout.EndArea();
        Handles.EndGUI();
    }
}
