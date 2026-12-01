#if UNITY_EDITOR
using UnityEditor;
using UnityEngine.Rendering;

[InitializeOnLoad]
internal static class HideRenderingDebuggerInPlayMode
{
    static HideRenderingDebuggerInPlayMode()
    {
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        EditorApplication.update += OnEditorUpdate;
    }

    private static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingEditMode || state == PlayModeStateChange.EnteredPlayMode)
            DisableRuntimeUI();
    }

    private static void OnEditorUpdate()
    {
        if (EditorApplication.isPlaying)
            DisableRuntimeUI();
    }

    private static void DisableRuntimeUI()
    {
        DebugManager manager = DebugManager.instance;
        manager.enableRuntimeUI = false;
        manager.displayRuntimeUI = false;
        manager.displayPersistentRuntimeUI = false;
    }
}
#endif