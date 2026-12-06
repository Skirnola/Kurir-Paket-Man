using UnityEngine;
using UnityEditor;

public static class BoxmanScenePreview
{
    private static bool saved;
    private static Vector3 pivot;
    private static Quaternion rotation;
    private static float size;
    private static bool was2D;
    private static bool wasRefreshing;
    [MenuItem("Tools/Boxman/Preview Main Menu")]
    public static void ShowMainMenu()
    {
        var canvas = GameObject.Find("Courier UI Canvas");
        if (canvas == null) return;
        var scene = SceneView.lastActiveSceneView;
        if (scene == null) scene = EditorWindow.GetWindow<SceneView>();
        if (!saved) { pivot = scene.pivot; rotation = scene.rotation; size = scene.size; was2D = scene.in2DMode; wasRefreshing = scene.sceneViewState.alwaysRefresh; saved = true; }
        var stage = UnityEditor.SceneManagement.PrefabStageUtility.OpenPrefab("Assets/UI/MainMenu.prefab");
        Selection.activeGameObject = stage.prefabContentsRoot;
        var canvasEnvironment = stage.prefabContentsRoot.GetComponentInParent<Canvas>();
        if (canvasEnvironment != null) canvasEnvironment.renderMode = RenderMode.WorldSpace;
        Canvas.ForceUpdateCanvases();
        scene.in2DMode = true;
        var corners = new Vector3[4];
        stage.prefabContentsRoot.GetComponent<RectTransform>().GetWorldCorners(corners);
        scene.LookAt((corners[0] + corners[2]) * .5f, Quaternion.identity, (corners[1] - corners[0]).magnitude * .62f, true, true);
        scene.sceneViewState.alwaysRefresh = true;
        scene.Focus();
        scene.Repaint();
    }
    [MenuItem("Tools/Boxman/Return to City View")]
    public static void ShowCity()
    {
        UnityEditor.SceneManagement.StageUtility.GoToMainStage();
        var canvas = GameObject.Find("Courier UI Canvas");
        if (canvas != null) SceneVisibilityManager.instance.Hide(canvas, true);
        var scene = SceneView.lastActiveSceneView;
        if (scene != null)
        {
            scene.sceneViewState.alwaysRefresh = saved && wasRefreshing;
            if (saved && Mathf.Abs(pivot.x) < 500f && Mathf.Abs(pivot.z) < 500f && pivot.y < 200f && size < 1500f)
            { scene.in2DMode = was2D; scene.LookAt(pivot, rotation, size, true, true); }
            else
            { scene.in2DMode = false; scene.LookAt(new Vector3(0, 20, 0), Quaternion.Euler(45, -45, 0), 520f, false, true); }
        }
        saved = false;
        Selection.activeGameObject = GameObject.Find("Courier Player");
    }
}
