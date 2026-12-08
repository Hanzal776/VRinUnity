using UnityEngine;

// Materiály pro objekty vytvářené kódem (stůl, značky zásahů).
// Výchozí materiál primitiv se v buildu pro brýle nemusí zobrazit (shader se odstraní),
// proto se používá materiál 'BaseLit' z Assets/Resources, který zaručeně skončí v buildu.
public static class RuntimeMaterials
{
    static Material baseMaterial;

    public static Material Create(Color color)
    {
        if (baseMaterial == null) baseMaterial = Resources.Load<Material>("BaseLit");

        Material m;
        if (baseMaterial != null)
        {
            m = new Material(baseMaterial);
        }
        else
        {
            // záloha: shader najdeme podle názvu
            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Universal Render Pipeline/Simple Lit");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            m = new Material(sh);
        }

        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        if (m.HasProperty("_Color")) m.SetColor("_Color", color);
        m.color = color;
        return m;
    }
}
