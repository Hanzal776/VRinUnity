using UnityEngine;

// Terč: podle vzdálenosti zásahu od středu přidělí 1-10 bodů.
public class Target : MonoBehaviour
{
    [Tooltip("Poloměr terče v metrech. 0 = zjistí se automaticky z collideru.")]
    public float radius = 0f;
    public int maxPoints = 10;

    Collider[] colliders;

    void Awake() => colliders = GetComponentsInChildren<Collider>();

    float Radius()
    {
        if (radius > 0f) return radius;
        Bounds b = colliders[0].bounds;
        foreach (var c in colliders) b.Encapsulate(c.bounds);
        // terč je plochý disk, největší rozměr = průměr
        return Mathf.Max(b.extents.x, b.extents.y, b.extents.z);
    }

    public int OnHit(Vector3 point)
    {
        Bounds b = colliders[0].bounds;
        foreach (var c in colliders) b.Encapsulate(c.bounds);

        float ratio = Mathf.Clamp01(Vector3.Distance(point, b.center) / Radius());
        int points = Mathf.Clamp(maxPoints - Mathf.FloorToInt(ratio * maxPoints), 1, maxPoints);

        ScoreManager.Instance?.AddPoints(points);
        return points;
    }
}
