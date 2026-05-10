// Auto-setup scene for Darkness Survival
// One-click: Darkness Survival > Setup Scene
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public class SetupScene
{
    [MenuItem("Darkness Survival/Setup Scene")]
    static void Create()
    {
        // Create new scene
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // Game Manager object
        var gmObj = new GameObject("GameManager");
        gmObj.AddComponent<GameManager>();

        // Game UI object
        var uiObj = new GameObject("GameUI");
        uiObj.AddComponent<GameUI>();

        // Save
        var path = "Assets/Scenes/Game.unity";
        System.IO.Directory.CreateDirectory(Application.dataPath + "/Scenes");
        EditorSceneManager.SaveScene(scene, path);

        Debug.Log("Darkness Survival scene created! Press Play to start.");
        EditorUtility.DisplayDialog("Setup Complete",
            "Scene created at: " + path + "\n\n" +
            "1. Select 'GameManager' in Hierarchy\n" +
            "2. Press Play ▶\n\n" +
            "Controls:\n" +
            "WASD / Arrow keys - Move\n" +
            "I - Inventory  C - Crafting\n" +
            "T - Stats  ESC - Close panels",
            "OK");
    }
}
