using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.UI;

// Stůl pro model z galerie: model na něm stojí, sám se otáčí a velikost se mění sliderem.
// Stůl, slider i popisek se vytvoří automaticky při startu.
public class ModelTable : MonoBehaviour
{
    [Header("Stůl")]
    public bool buildTable = true;
    public Vector2 tableSize = new Vector2(1.2f, 0.8f);
    public float tableHeight = 0.8f;

    [Header("Model na stole")]
    [Tooltip("Model blíž než tato vzdálenost (vodorovně) od středu stolu se bere jako model na stole")]
    public float captureRadius = 0.5f;
    [Tooltip("Rychlost otáčení modelu (stupně za sekundu)")]
    public float rotationSpeed = 30f;
    [Tooltip("Velikost, na kterou se model při položení na stůl nastaví (v metrech, největší rozměr)")]
    public float baseSize = 0.4f;

    [Header("Slider")]
    public float minScale = 0.25f;
    public float maxScale = 3f;

    Slider slider;
    TMP_Text label;
    GameObject model;
    float baseScaleFactor = 1f;   // velikost modelu při hodnotě slideru 1.0
    Vector3 modelBaseScale;
    float sliderValue = 1f;

    public Vector3 SurfacePoint => transform.position + Vector3.up * tableHeight;

    void Awake()
    {
        if (buildTable) BuildTable();
        BuildSlider();
    }

    // ---------- stavba stolu ----------
    void BuildTable()
    {
        Color wood = new Color(0.45f, 0.3f, 0.18f);
        MakeBox("Deska", new Vector3(0, tableHeight - 0.03f, 0), new Vector3(tableSize.x, 0.06f, tableSize.y), wood);
        float lx = tableSize.x * 0.5f - 0.06f, lz = tableSize.y * 0.5f - 0.06f;
        foreach (var sx in new[] { -1f, 1f })
            foreach (var sz in new[] { -1f, 1f })
                MakeBox("Noha", new Vector3(sx * lx, (tableHeight - 0.06f) * 0.5f, sz * lz),
                        new Vector3(0.06f, tableHeight - 0.06f, 0.06f), wood * 0.8f);
    }

    void MakeBox(string n, Vector3 localPos, Vector3 size, Color c)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = n;
        go.transform.SetParent(transform, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = size;
        var r = go.GetComponent<Renderer>();
        r.sharedMaterial = RuntimeMaterials.Create(c);
    }

    // ---------- slider ----------
    void BuildSlider()
    {
        // Panel na straně stolu u hráče (+Z), otočený směrem k hráči
        var canvasGo = new GameObject("SizeCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
                                      typeof(GraphicRaycaster), typeof(TrackedDeviceGraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);
        canvasGo.transform.localPosition = new Vector3(0f, tableHeight + 0.25f, tableSize.y * 0.5f + 0.1f);
        canvasGo.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        canvasGo.transform.localScale = Vector3.one * 0.001f;

        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvasGo.GetComponent<RectTransform>().sizeDelta = new Vector2(600f, 200f);

        MakeImage("Panel", canvasGo.transform, new Color(0.1f, 0.1f, 0.12f, 0.85f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        // popisek
        var labelGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        labelGo.transform.SetParent(canvasGo.transform, false);
        var lrt = (RectTransform)labelGo.transform;
        lrt.anchorMin = new Vector2(0, 0.55f); lrt.anchorMax = Vector2.one;
        lrt.offsetMin = lrt.offsetMax = Vector2.zero;
        label = labelGo.GetComponent<TextMeshProUGUI>();
        label.alignment = TextAlignmentOptions.Center;
        label.fontSize = 48;
        label.color = Color.white;

        // slider
        var sliderGo = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
        sliderGo.transform.SetParent(canvasGo.transform, false);
        var srt = (RectTransform)sliderGo.transform;
        srt.anchorMin = new Vector2(0.08f, 0.15f); srt.anchorMax = new Vector2(0.92f, 0.45f);
        srt.offsetMin = srt.offsetMax = Vector2.zero;

        var bg = MakeImage("Background", sliderGo.transform, new Color(0.3f, 0.3f, 0.35f), new Vector2(0, 0.35f), new Vector2(1, 0.65f), Vector2.zero, Vector2.zero);

        var fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(sliderGo.transform, false);
        var fart = (RectTransform)fillArea.transform;
        fart.anchorMin = new Vector2(0, 0.35f); fart.anchorMax = new Vector2(1, 0.65f);
        fart.offsetMin = fart.offsetMax = Vector2.zero;
        var fill = MakeImage("Fill", fillArea.transform, new Color(0.2f, 0.6f, 1f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
        handleArea.transform.SetParent(sliderGo.transform, false);
        var hart = (RectTransform)handleArea.transform;
        hart.anchorMin = Vector2.zero; hart.anchorMax = Vector2.one;
        hart.offsetMin = new Vector2(20, 0); hart.offsetMax = new Vector2(-20, 0);
        var handle = MakeImage("Handle", handleArea.transform, Color.white, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var hrt = (RectTransform)handle.transform;
        hrt.anchorMin = new Vector2(0, 0); hrt.anchorMax = new Vector2(0, 1);
        hrt.sizeDelta = new Vector2(40, 0);

        slider = sliderGo.GetComponent<Slider>();
        slider.fillRect = (RectTransform)fill.transform;
        slider.handleRect = hrt;
        slider.targetGraphic = handle;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = minScale;
        slider.maxValue = maxScale;
        slider.value = 1f;
        slider.onValueChanged.AddListener(OnSliderChanged);
        OnSliderChanged(slider.value);
    }

    static Image MakeImage(string n, Transform parent, Color c, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
    {
        var go = new GameObject(n, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = aMin; rt.anchorMax = aMax; rt.offsetMin = oMin; rt.offsetMax = oMax;
        var img = go.GetComponent<Image>();
        img.color = c;
        return img;
    }

    void OnSliderChanged(float v)
    {
        sliderValue = v;
        if (label != null) label.text = $"Velikost: {Mathf.RoundToInt(v * 100f)} %";
        ApplyScale();
    }

    // ---------- model na stole ----------
    void Update()
    {
        FindModel();
        if (model == null) return;

        var grab = model.GetComponent<XRGrabInteractable>();
        if (grab != null && grab.isSelected) return; // hráč ho drží – nechat ho být

        // Stojí na stole a sám se otáčí. Fyzika zůstává zapnutá (gravitace, ne-kinematic),
        // aby šel model po zvednutí normálně házet.
        var rb = model.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = false;
            rb.useGravity = true;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        model.transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime, Space.World);
        PlaceOnTable();
    }

    void FindModel()
    {
        if (model != null && Horizontal(model.transform.position) > captureRadius * 1.5f)
            model = null; // hráč model odnesl pryč

        if (model != null) return;

        foreach (var adapter in FindObjectsByType<VRModelAdapter>(FindObjectsSortMode.None))
        {
            // Bere se jen model, který hráč nedrží, je poblíž stolu a nelítá rychle (ne hozený)
            var g = adapter.GetComponent<XRGrabInteractable>();
            if (g != null && g.isSelected) continue;
            var arb = adapter.GetComponent<Rigidbody>();
            if (arb != null && arb.linearVelocity.magnitude > 0.5f) continue;
            if (Mathf.Abs(adapter.transform.position.y - SurfacePoint.y) > 0.8f) continue;

            if (Horizontal(adapter.transform.position) <= captureRadius)
            {
                SetModel(adapter.gameObject);
                return;
            }
        }
    }

    float Horizontal(Vector3 p)
    {
        Vector3 d = p - SurfacePoint; d.y = 0;
        return d.magnitude;
    }

    void SetModel(GameObject m)
    {
        model = m;
        // Základní velikost: největší rozměr = baseSize
        var rs = m.GetComponentsInChildren<MeshRenderer>();
        if (rs.Length > 0)
        {
            Bounds b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            float max = Mathf.Max(b.size.x, b.size.y, b.size.z);
            if (max > 0f) m.transform.localScale *= baseSize / max;
        }
        modelBaseScale = m.transform.localScale;
        if (slider != null) slider.SetValueWithoutNotify(1f);
        sliderValue = 1f;
        if (label != null) label.text = "Velikost: 100 %";
        ApplyScale();
    }

    void ApplyScale()
    {
        if (model == null) return;
        model.transform.localScale = modelBaseScale * sliderValue;
    }

    // Dolní okraj modelu položí na desku stolu a vystředí ho nad stolem
    void PlaceOnTable()
    {
        var rs = model.GetComponentsInChildren<MeshRenderer>();
        if (rs.Length == 0) return;
        Bounds b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);

        Vector3 delta = new Vector3(SurfacePoint.x - b.center.x, SurfacePoint.y - b.min.y, SurfacePoint.z - b.center.z);
        model.transform.position += delta;
    }
}
