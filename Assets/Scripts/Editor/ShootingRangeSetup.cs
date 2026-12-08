using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menu: Tools > Střelnice > Nastavit scénu
public static class ShootingRangeSetup
{
    [MenuItem("Tools/Střelnice/Nastavit scénu")]
    static void Setup()
    {
        GameObject weapon = FindByName("zbran");
        GameObject target = FindByName("terc");
        if (weapon == null || target == null)
        {
            EditorUtility.DisplayDialog("Střelnice", "Ve scéně jsem nenašel objekt 'zbran' nebo 'terc'.", "OK");
            return;
        }

        // Zbraň: VRModelAdapter si sám přidá Rigidbody, BoxCollider a XRGrabInteractable
        if (weapon.GetComponent<VRModelAdapter>() == null) Undo.AddComponent<VRModelAdapter>(weapon);
        if (weapon.GetComponent<Weapon>() == null) Undo.AddComponent<Weapon>(weapon);

        // Terč: collider + skript
        if (target.GetComponentInChildren<Collider>() == null)
        {
            Undo.AddComponent<BoxCollider>(target);
            Undo.AddComponent<AutoFitCollider>(target);
        }
        if (target.GetComponent<Target>() == null) Undo.AddComponent<Target>(target);

        // Tabule se skóre nad terčem
        ScoreManager sm = Object.FindFirstObjectByType<ScoreManager>();
        if (sm == null)
        {
            var go = new GameObject("ScoreBoard");
            Undo.RegisterCreatedObjectUndo(go, "ScoreBoard");
            go.transform.position = target.transform.position + Vector3.up * 1f;
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.fontSize = 3;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.text = "Body: 0";
            sm = go.AddComponent<ScoreManager>();
            sm.scoreText = tmp;
        }

        EditorSceneManager.MarkSceneDirty(weapon.scene);
        Debug.Log("Střelnice nastavena. Ulož scénu (Ctrl+S).");
    }

    static GameObject FindByName(string prefix)
    {
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            if (t.name.ToLower().StartsWith(prefix)) return t.gameObject;
        return null;
    }
}
