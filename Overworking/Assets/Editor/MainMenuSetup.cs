using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

internal static class MainMenuSetup
{
    [MenuItem("GameObject/Overworking/Add menu to MenuCanvas", false, 10)]
    private static void AddMenu()
    {
        var scene = SceneManager.GetActiveScene();
        foreach (var root in scene.GetRootGameObjects())
        foreach (var host in root.GetComponentsInChildren<Canvas>(true))
        {
            if (host.name != "MenuCanvas" || host.GetComponentInParent<Camera>()?.name != "MainMenuCamera") continue;
            var existing = host.GetComponentInChildren<MainMenuController>(true);
            if (existing)
            {
                Selection.activeObject = existing.gameObject;
                return;
            }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/MainMenuInterface.prefab");
            var menu = (GameObject)PrefabUtility.InstantiatePrefab(prefab, host.transform);
            Undo.RegisterCreatedObjectUndo(menu, "Add main menu");
            Selection.activeObject = menu;
            return;
        }
        Debug.LogWarning("Create a Canvas named MenuCanvas under MainMenuCamera in the active MainMenu scene.");
    }

    [MenuItem("GameObject/Overworking/Add menu to MenuCanvas", true)]
    private static bool CanAddMenu() => !Application.isPlaying && SceneManager.GetActiveScene().name == "MainMenu";
}
