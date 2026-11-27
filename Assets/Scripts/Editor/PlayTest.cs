using UnityEditor;
using UnityEditor.SceneManagement;

namespace IBOfTwo.EditorTools
{
    /// Enters play mode in a batch editor so the in-game autotest runs without a player build.
    public static class PlayTest
    {
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
            EditorApplication.EnterPlaymode();
        }
    }
}
