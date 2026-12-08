using UnityEngine;

// Terč: podle vzdálenosti zásahu od středu kruhu přidělí 1-10 bodů.
// Model 'terc.obj' je stojan s kruhem nahoře: střed kruhu je v (0, 1.2, 0), poloměr 0.3
// (v souřadnicích modelu). Počítá se jen v rovině kruhu, nezáleží na velikosti/otočení terče.
public class Target : MonoBehaviour
{
    [Tooltip("Střed kruhu terče v souřadnicích modelu (mesh)")]
    public Vector3 discCenter = new Vector3(0f, 1.2f, 0f);
    [Tooltip("Poloměr kruhu terče v souřadnicích modelu")]
    public float discRadius = 0.3f;
    public int maxPoints = 10;

    void Awake()
    {
        // Přesný collider podle tvaru terče (ne obdélník kolem celého stojanu)
        var meshColliders = GetComponentsInChildren<MeshCollider>();
        if (meshColliders.Length == 0)
        {
            foreach (var mf in GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh != null && mf.sharedMesh.isReadable)
                    mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            }
            meshColliders = GetComponentsInChildren<MeshCollider>();
        }

        if (meshColliders.Length > 0)
        {
            foreach (var box in GetComponentsInChildren<BoxCollider>())
                box.enabled = false; // starý hrubý collider vypnout
        }
        else
        {
            Debug.LogWarning("Target: terč nemá MeshCollider, střely se budou zastavovat na obdélníku.");
        }
    }

    public int OnHit(RaycastHit hit)
    {
        Vector3 local = hit.collider.transform.InverseTransformPoint(hit.point);
        float dx = local.x - discCenter.x;
        float dy = local.y - discCenter.y;
        float ratio = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy) / discRadius);

        int points = Mathf.Clamp(maxPoints - Mathf.FloorToInt(ratio * maxPoints), 1, maxPoints);
        ScoreManager.Instance?.AddPoints(points);
        return points;
    }
}
