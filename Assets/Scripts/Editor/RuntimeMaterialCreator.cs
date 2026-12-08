using System.IO;
using UnityEditor;
using UnityEngine;

// Automaticky vytvoří Assets/Resources/BaseLit.mat (URP Lit), pokud ještě neexistuje.
[InitializeOnLoad]
public static class RuntimeMaterialCreator
{
    const string Path_ = "Assets/Resources/BaseLit.mat";

    static RuntimeMaterialCreator()
    {
        EditorApplication.delayCall += Ensure;
    }

    [MenuItem("Tools/Stůl s modelem/Vytvořit materiál pro build")]
    static void Ensure()
    {
        if (File.Exists(Path_)) return;

        Shader sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) sh = Shader.Find("Universal Render Pipeline/Simple Lit");
        if (sh == null) { Debug.LogWarning("BaseLit: URP shader nenalezen."); return; }

        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");

        var mat = new Material(sh) { name = "BaseLit" };
        AssetDatabase.CreateAsset(mat, Path_);
        AssetDatabase.SaveAssets();
        Debug.Log("Vytvořen materiál " + Path_);
    }
}
