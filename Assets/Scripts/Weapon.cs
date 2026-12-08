using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// Zbraň: spoušť / tlačítko A (X) vystřelí paprsek z hlavně, stisk joysticku zbraň zahodí.
[RequireComponent(typeof(XRGrabInteractable))]
public class Weapon : MonoBehaviour
{
    [Tooltip("Místo, odkud se střílí. Když je prázdné, použije se střed zbraně.")]
    public Transform muzzle;
    [Tooltip("Směr střelby v lokálních souřadnicích zbraně (podle toho, kam model míří)")]
    public Vector3 localShootDirection = Vector3.forward;
    public float range = 50f;
    public float fireCooldown = 0.2f;
    public LayerMask hitMask = ~0;
    public AudioClip shotSound;

    XRGrabInteractable grab;
    float nextShotTime;
    bool prevFire, prevDrop;

    void Awake() => grab = GetComponent<XRGrabInteractable>();

    void Update()
    {
        if (!grab.isSelected) { prevFire = prevDrop = false; return; }

        var interactor = grab.firstInteractorSelecting;
        XRNode node = interactor != null && interactor.handedness == InteractorHandedness.Left
            ? XRNode.LeftHand : XRNode.RightHand;
        InputDevice device = InputDevices.GetDeviceAtXRNode(node);
        if (!device.isValid) return;

        // Střelba: spoušť (trigger) NEBO tlačítko A/X
        bool fire = Pressed(device, CommonUsages.triggerButton) || Pressed(device, CommonUsages.primaryButton);
        // Zahození: stisk joysticku
        bool drop = Pressed(device, CommonUsages.primary2DAxisClick);

        bool firePressedNow = fire && !prevFire;
        bool dropPressedNow = drop && !prevDrop;
        prevFire = fire;
        prevDrop = drop;

        if (dropPressedNow)
        {
            grab.interactionManager.SelectExit(interactor, grab);
            return;
        }

        if (!firePressedNow || Time.time < nextShotTime) return;
        nextShotTime = Time.time + fireCooldown;
        Shoot();

        if (interactor is XRBaseInputInteractor input)
            input.SendHapticImpulse(0.6f, 0.1f);
    }

    static bool Pressed(InputDevice device, InputFeatureUsage<bool> usage)
        => device.TryGetFeatureValue(usage, out bool value) && value;

    public void Shoot()
    {
        Transform origin = muzzle != null ? muzzle : transform;
        Vector3 dir = origin.TransformDirection(localShootDirection.normalized);

        ScoreManager.Instance?.RegisterShot();
        if (shotSound != null) AudioSource.PlayClipAtPoint(shotSound, origin.position);

        RaycastHit[] hits = Physics.RaycastAll(origin.position, dir, range, hitMask, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (var hit in hits)
        {
            if (hit.transform.IsChildOf(transform)) continue; // ignoruj vlastní zbraň

            Target target = hit.collider.GetComponentInParent<Target>();
            if (target != null)
            {
                int points = target.OnHit(hit.point);
                Debug.Log($"Zásah! +{points} bodů");
            }
            SpawnMark(hit);
            return;
        }
    }

    static void SpawnMark(RaycastHit hit)
    {
        GameObject mark = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(mark.GetComponent<Collider>());
        mark.transform.SetPositionAndRotation(hit.point + hit.normal * 0.005f, Quaternion.identity);
        mark.transform.localScale = Vector3.one * 0.03f;
        mark.GetComponent<Renderer>().material.color = Color.black;
        mark.transform.SetParent(hit.collider.transform, true);
        Destroy(mark, 10f);
    }
}
