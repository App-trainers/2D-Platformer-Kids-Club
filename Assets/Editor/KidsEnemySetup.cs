using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Adds the Enemy script to the selected objects (or to the object named "enemy" when nothing
// is selected) and PlayerHealth + PlayerLose to the player.
// Run it from: Tools > Kids Club > Setup Enemy (safe to run again). It does not save the scene.
[InitializeOnLoad]
public static class KidsEnemySetup
{
    const string PendingFlag = "SetupEnemy.pending"; // project root, outside Assets

    static KidsEnemySetup()
    {
        if (!File.Exists(PendingFlag)) return;
        EditorApplication.delayCall += () =>
        {
            if (!File.Exists(PendingFlag) || EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.Delete(PendingFlag);
            Setup(new[] { GameObject.Find("enemy") });
        };
    }

    [MenuItem("Tools/Kids Club/Setup Enemy")]
    static void SetupSelected()
    {
        var selected = Selection.gameObjects;
        Setup(selected.Length > 0 ? selected : new[] { GameObject.Find("enemy") });
    }

    static void Setup(GameObject[] enemies)
    {
        foreach (var enemy in enemies)
        {
            if (enemy == null)
            {
                Debug.LogWarning("[KidsEnemySetup] No object named \"enemy\" in the open scene. Select the enemy, then run Tools > Kids Club > Setup Enemy.");
                continue;
            }
            if (enemy.CompareTag("Player") || EditorUtility.IsPersistent(enemy)) continue;
            Add<Enemy>(enemy);
            Debug.Log("[KidsEnemySetup] Enemy ready: " + enemy.name + ". Save the scene (Ctrl+S).", enemy);
        }

        var player = GameObject.FindWithTag("Player");
        if (player == null) return;
        Add<PlayerHealth>(player);
        Add<PlayerLose>(player);
    }

    static void Add<T>(GameObject go) where T : Component
    {
        if (go.GetComponent<T>() != null) return;
        Undo.AddComponent<T>(go);
        EditorSceneManager.MarkSceneDirty(go.scene);
    }
}
