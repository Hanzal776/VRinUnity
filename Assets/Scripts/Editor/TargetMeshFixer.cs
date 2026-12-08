using UnityEditor;
using UnityEngine;

// Zapne u terc.obj "Generate Colliders" – model dostane přesný MeshCollider (funguje i v buildu).
[InitializeOnLoad]
public static class TargetMeshFixer
{
    const string Path_ = "Assets/Models/terc.obj";

    static TargetMeshFixer() { EditorApplication.delayCall += Fix; }

    [MenuItem("Tools/Střelnice/Opravit collider terče")]
    static void Fix()
    {
        var importer = AssetImporter.GetAtPath(Path_) as ModelImporter;
        if (importer == null || importer.addCollider) return;
        importer.addCollider = true;
        importer.SaveAndReimport();
        Debug.Log("terc.obj: zapnuto Generate Colliders");
    }
}
