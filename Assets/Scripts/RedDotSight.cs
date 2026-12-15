using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// Zaměřovač zbraně: červená tečka se promítá tam, kam zbraň opravdu střílí
// (stejný paprsek jako ve Weapon.Shoot). Zobrazuje se jen, když zbraň držíš v ruce.
// Přidá se automaticky z Weapon.Awake, do scény nic přidávat nemusíš.
[RequireComponent(typeof(Weapon))]
public class RedDotSight : MonoBehaviour
{
    public Color color = new Color(1f, 0.05f, 0.05f);
    [Tooltip("Velikost tečky jako úhel (stejně velká při pohledu z jakékoli vzdálenosti)")]
    public float angularSize = 0.012f;
    public float minSize = 0.01f;
    public bool showBeam = true;
    public float beamWidth = 0.0025f;

    Weapon weapon;
    XRGrabInteractable grab;
    Transform dot;
    LineRenderer beam;

    void Awake()
    {
        weapon = GetComponent<Weapon>();
        grab = GetComponent<XRGrabInteractable>();

        FixSightMaterials();

        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "RedDot";
        Destroy(go.GetComponent<Collider>());
        go.GetComponent<Renderer>().sharedMaterial = RuntimeMaterials.Create(color);
        dot = go.transform;
        dot.gameObject.SetActive(false);

        if (showBeam)
        {
            var b = new GameObject("RedDotBeam");
            beam = b.AddComponent<LineRenderer>();
            beam.positionCount = 2;
            beam.useWorldSpace = true;
            beam.widthMultiplier = beamWidth;
            beam.sharedMaterial = RuntimeMaterials.Create(new Color(color.r, color.g, color.b, 1f));
            beam.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            beam.enabled = false;
        }
    }

    // Sklo kolimátoru má být průhledné a bod na něm svítit (import z .obj průhlednost nespolehlivě přenáší)
    void FixSightMaterials()
    {
        foreach (var r in GetComponentsInChildren<MeshRenderer>())
        {
            var mats = r.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null) continue;
                string n = mats[i].name;
                if (n.Contains("Glass"))
                {
                    mats[i] = MakeGlass(new Color(0.35f, 0.6f, 0.9f, 0.25f)); changed = true;
                }
                else if (n.Contains("RedDot"))
                {
                    var m = RuntimeMaterials.Create(color);
                    if (m.HasProperty("_EmissionColor")) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", color * 4f); }
                    mats[i] = m; changed = true;
                }
            }
            if (changed) r.sharedMaterials = mats;
        }
    }

    static Material MakeGlass(Color c)
    {
        Material m = RuntimeMaterials.Create(c);
        if (m.HasProperty("_Surface"))
        {
            m.SetFloat("_Surface", 1f);            // Transparent
            m.SetFloat("_Blend", 0f);              // Alpha
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }
        return m;
    }

    void LateUpdate()
    {
        if (!grab.isSelected) { Hide(); return; }

        Transform origin = weapon.muzzle != null ? weapon.muzzle : transform;
        Vector3 dir = origin.TransformDirection(weapon.localShootDirection.normalized);

        Vector3 end = origin.position + dir * weapon.range;
        float dist = weapon.range;
        bool hitSomething = false;

        RaycastHit[] hits = Physics.RaycastAll(origin.position, dir, weapon.range, weapon.hitMask, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (var hit in hits)
        {
            if (hit.transform.IsChildOf(transform)) continue; // vlastní zbraň
            end = hit.point; dist = hit.distance; hitSomething = true;
            dot.position = hit.point + hit.normal * 0.002f;
            break;
        }

        if (hitSomething)
        {
            dot.gameObject.SetActive(true);
            float size = Mathf.Max(minSize, dist * angularSize);
            dot.localScale = Vector3.one * size;
        }
        else dot.gameObject.SetActive(false);

        if (beam != null)
        {
            beam.enabled = true;
            beam.SetPosition(0, origin.position);
            beam.SetPosition(1, end);
        }
    }

    void Hide()
    {
        if (dot != null) dot.gameObject.SetActive(false);
        if (beam != null) beam.enabled = false;
    }

    void OnDisable() => Hide();

    void OnDestroy()
    {
        if (dot != null) Destroy(dot.gameObject);
        if (beam != null) Destroy(beam.gameObject);
    }
}
