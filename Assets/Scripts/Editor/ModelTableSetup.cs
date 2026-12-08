using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menu: Tools > Stůl s modelem > Vytvořit stůl
public static class ModelTableSetup
{
    [MenuItem("Tools/Stůl s modelem/Vytvořit stůl")]
    static void Setup()
    {
        if (Object.FindFirstObjectByType<ModelTable>() != null)
        {
            EditorUtility.DisplayDialog("Stůl", "Stůl už ve scéně je.", "OK");
            return;
        }

        // Místo stolu: 1.5 m před hráčem (XR Origin), otočený čelem k němu
        Transform origin = null;
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            if (t.name.StartsWith("XR Origin")) { origin = t; break; }

        Vector3 pos = Vector3.forward * 2f;
        Vector3 playerPos = Vector3.zero;
        if (origin != null)
        {
            playerPos = origin.position;
            Vector3 fwd = origin.forward; fwd.y = 0; fwd.Normalize();
            pos = playerPos + fwd * 1.8f + origin.right * 1f;
        }
        pos.y = origin != null ? origin.position.y : 0f;

        var go = new GameObject("StulSModelem");
        Undo.RegisterCreatedObjectUndo(go, "Stůl");
        go.transform.position = pos;
        Vector3 toPlayer = playerPos - pos; toPlayer.y = 0;
        if (toPlayer.sqrMagnitude > 0.001f)
            go.transform.rotation = Quaternion.LookRotation(toPlayer.normalized); // +Z stolu = směr k hráči
        var table = go.AddComponent<ModelTable>();

        // Modely z galerie se budou objevovat na stole
        GameObject spawn = GameObject.Find("Spawnpoint");
        if (spawn != null)
        {
            Undo.RecordObject(spawn.transform, "Spawnpoint na stůl");
            spawn.transform.position = table.SurfacePoint + Vector3.up * 0.1f;
        }

        EditorSceneManager.MarkSceneDirty(go.scene);
        Debug.Log("Stůl vytvořen. Ulož scénu (Ctrl+S).");
    }
}
