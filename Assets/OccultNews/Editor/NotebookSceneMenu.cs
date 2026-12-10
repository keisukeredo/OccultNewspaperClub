using UnityEditor;
using UnityEditor.SceneManagement;

namespace OccultNews.Editor
{
    [InitializeOnLoad]
    public static class NotebookSceneMenu
    {
        const string ScenePath = "Assets/OccultNews/Notebook.unity";

        static NotebookSceneMenu()
        {
            EditorApplication.delayCall += OpenOnce;
        }

        static void OpenOnce()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (SessionState.GetBool("OccultNewsNotebookOpened", false)) return;
            if (!System.IO.File.Exists(ScenePath)) return;
            var current = EditorSceneManager.GetActiveScene();
            if (current.path == ScenePath) return;
            if (current.isDirty) return;
            SessionState.SetBool("OccultNewsNotebookOpened", true);
            EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("Occult News/Open Notebook")]
        public static void Open()
        {
            EditorSceneManager.OpenScene(ScenePath);
        }
    }
}
