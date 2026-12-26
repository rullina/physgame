using Meadow.Vehicle;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Opens a throwaway snowy scene with the truck and enters Play mode. Saved scenes are not touched.</summary>
public static class TruckTestDrive
{
    const string PrefabPath = "Assets/Prefabs/Vehicle/Truck.prefab";

    [MenuItem("Physgame/Test drive the truck")]
    static void Open()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        new GameObject("Truck playground").AddComponent<TruckPlayground>(); // Builds everything in Play mode.
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab) PrefabUtility.InstantiatePrefab(prefab, scene);
        else new GameObject("Truck").AddComponent<TruckController>();
        EditorApplication.EnterPlaymode();
    }
}
