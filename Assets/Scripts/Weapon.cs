using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// Zbraň: po uchopení vystřelí spoušť (trigger) paprsek ven z hlavně.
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
    InputAction rightTrigger;
    InputAction leftTrigger;

    void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();

        // Spoušť čteme přímo z ovladače (v Activate Input interactoru nemusí být nic přiřazeno)
        rightTrigger = new InputAction("RightTrigger", InputActionType.Button);
        rightTrigger.AddBinding("<XRController>{RightHand}/{TriggerButton}");
        rightTrigger.AddBinding("<XRController>{RightHand}/triggerPressed");
        leftTrigger = new InputAction("LeftTrigger", InputActionType.Button);
        leftTrigger.AddBinding("<XRController>{LeftHand}/{TriggerButton}");
        leftTrigger.AddBinding("<XRController>{LeftHand}/triggerPressed");
    }

    void OnEnable() { rightTrigger.Enable(); leftTrigger.Enable(); }
    void OnDisable() { rightTrigger.Disable(); leftTrigger.Disable(); }

    void Update()
    {
        if (!grab.isSelected) return;

        var interactor = grab.firstInteractorSelecting;
        bool pressed = interactor != null && interactor.handedness == InteractorHandedness.Left
            ? leftTrigger.WasPressedThisFrame()
            : rightTrigger.WasPressedThisFrame();
        if (!pressed) return;

        if (Time.time < nextShotTime) return;
        nextShotTime = Time.time + fireCooldown;
        Shoot();

        if (interactor is XRBaseInputInteractor input)
            input.SendHapticImpulse(0.6f, 0.1f);
    }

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
