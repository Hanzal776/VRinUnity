using UnityEngine;

// Okolí a hranice světa. Vytvoří se samo při startu scény (nic se nemusí přidávat ručně):
//  - kolem podlahy ("Plane") postaví neviditelné zdi, aby hráč nemohl spadnout pod mapu,
//  - načte model okolí Resources/Okoli/okoli (zem, kopce, les, mraky), aby scéna nepůsobila prázdně,
//  - když by hráč přesto propadl, vrátí ho na místo, kde začínal.
public class WorldSetup : MonoBehaviour
{
    public string groundName = "Plane";
    public string rigName = "XR Origin (VR)";
    public float wallHeight = 30f;
    public float wallThickness = 2f;
    [Tooltip("Zdi stojí o tolik metrů uvnitř okraje podlahy")]
    public float inset = 0.5f;
    public float fallY = -3f;

    Transform rig;
    Vector3 startPos;
    Quaternion startRot;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create()
    {
        if (FindFirstObjectByType<WorldSetup>() != null) return;
        new GameObject("WorldSetup").AddComponent<WorldSetup>();
    }

    void Start()
    {
        Bounds b = GroundBounds();
        BuildBorders(b);
        LoadEnvironment(b);

        var rigGo = GameObject.Find(rigName);
        if (rigGo != null)
        {
            rig = rigGo.transform;
            startPos = rig.position;
            startRot = rig.rotation;
        }
    }

    Bounds GroundBounds()
    {
        var ground = GameObject.Find(groundName);
        if (ground != null)
        {
            var r = ground.GetComponent<Renderer>();
            if (r != null) return r.bounds;
            var c = ground.GetComponent<Collider>();
            if (c != null) return c.bounds;
        }
        return new Bounds(Vector3.zero, new Vector3(40f, 0f, 40f));
    }

    void BuildBorders(Bounds b)
    {
        float hx = b.extents.x - inset, hz = b.extents.z - inset;
        float y = b.center.y + wallHeight * 0.5f - 2f;
        float t = wallThickness;
        // sever, jih, východ, západ
        Wall("Hranice_N", new Vector3(b.center.x, y, b.center.z + hz + t * 0.5f), new Vector3(hx * 2f + t * 2f, wallHeight, t));
        Wall("Hranice_S", new Vector3(b.center.x, y, b.center.z - hz - t * 0.5f), new Vector3(hx * 2f + t * 2f, wallHeight, t));
        Wall("Hranice_E", new Vector3(b.center.x + hx + t * 0.5f, y, b.center.z), new Vector3(t, wallHeight, hz * 2f));
        Wall("Hranice_W", new Vector3(b.center.x - hx - t * 0.5f, y, b.center.z), new Vector3(t, wallHeight, hz * 2f));
    }

    void Wall(string name, Vector3 center, Vector3 size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.transform.position = center;
        var box = go.AddComponent<BoxCollider>();
        box.size = size; // neviditelná zeď (bez vykreslení)
    }

    void LoadEnvironment(Bounds b)
    {
        var prefab = Resources.Load<GameObject>("Okoli/okoli");
        if (prefab == null) { Debug.LogWarning("WorldSetup: model Resources/Okoli/okoli nenalezen."); return; }

        var env = Instantiate(prefab, new Vector3(b.center.x, 0f, b.center.z), Quaternion.identity, transform);
        env.name = "Okoli";
        foreach (var c in env.GetComponentsInChildren<Collider>()) Destroy(c); // okolí je jen na koukání
        foreach (var r in env.GetComponentsInChildren<Renderer>())
        {
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; // mraky a stromy nehází stíny, šetří výkon
            r.receiveShadows = false;
        }
    }

    void Update()
    {
        if (rig == null || rig.position.y > fallY) return;

        // Propadl jsi pod mapu: vrať se na začátek
        var cc = rig.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
        rig.SetPositionAndRotation(startPos, startRot);
        if (cc != null) cc.enabled = true;
    }
}
