using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// Úchop zbraně jako ve VR střílečkách: po chycení se zbraň pevně "přilepí" do ruky
// ve správné poloze a natočení, nehoupe se za rukou a nedá se hodit.
// Určeno jen pro zbraň (modely z galerie používají VRModelAdapter).
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(XRGrabInteractable))]
public class WeaponGrip : MonoBehaviour
{
    [Header("Poloha zbraně v ruce")]
    [Tooltip("Bod na zbrani (rukojeť), který se drží v ruce. Když je prázdný, vytvoří se 'GripPoint'.")]
    public Transform gripPoint;
    [Tooltip("Posun rukojeti vůči středu zbraně (lokálně)")]
    public Vector3 gripPosition = Vector3.zero;
    [Tooltip("Natočení zbraně v ruce (Euler, lokálně). Laď, aby hlaveň mířila dopředu.")]
    public Vector3 gripRotation = Vector3.zero;

    [Header("Velikost")]
    [Tooltip("Délka zbraně v metrech (0 = nechat původní velikost)")]
    public float weaponLength = 0.3f;

    [Header("Chování")]
    [Tooltip("Zbraň se po puštění nehází (zůstane padat dolů)")]
    public bool disableThrow = true;
    [Tooltip("Zbraň zůstane v ruce i po puštění gripu. Pustí se až dalším stisknutím gripu.")]
    public bool stayInHand = true;

    XRGrabInteractable grab;
    Rigidbody rb;

    void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        rb = GetComponent<Rigidbody>();

        ScaleToLength();

        if (gripPoint == null)
        {
            var go = new GameObject("GripPoint");
            gripPoint = go.transform;
            gripPoint.SetParent(transform, false);
        }
        gripPoint.localPosition = gripPosition;
        gripPoint.localRotation = Quaternion.Euler(gripRotation);

        // Pevné držení v ruce
        grab.attachTransform = gripPoint;
        grab.useDynamicAttach = false;
        grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
        grab.trackPosition = true;
        grab.trackRotation = true;
        grab.smoothPosition = false;
        grab.smoothRotation = false;
        grab.throwOnDetach = !disableThrow;
        grab.selectMode = InteractableSelectMode.Single; // jen jedna ruka
    }

    XRBaseInputInteractor.InputTriggerType originalTrigger;
    bool triggerChanged;

    void OnEnable()
    {
        grab.hoverEntered.AddListener(OnHoverEntered);
        grab.hoverExited.AddListener(OnHoverExited);
        grab.selectExited.AddListener(OnSelectExited);
    }

    void OnDisable()
    {
        grab.hoverEntered.RemoveListener(OnHoverEntered);
        grab.hoverExited.RemoveListener(OnHoverExited);
        grab.selectExited.RemoveListener(OnSelectExited);
    }

    // Když ruka přijde ke zbrani, grip přepneme na "toggle" (stisk = vzít, další stisk = pustit)
    void OnHoverEntered(UnityEngine.XR.Interaction.Toolkit.HoverEnterEventArgs args)
    {
        if (!stayInHand || grab.isSelected || triggerChanged) return;
        if (args.interactorObject is XRBaseInputInteractor input)
        {
            originalTrigger = input.selectActionTrigger;
            input.selectActionTrigger = XRBaseInputInteractor.InputTriggerType.Toggle;
            triggerChanged = true;
        }
    }

    void OnHoverExited(UnityEngine.XR.Interaction.Toolkit.HoverExitEventArgs args)
    {
        if (grab.isSelected) return;
        Restore(args.interactorObject);
    }

    void OnSelectExited(UnityEngine.XR.Interaction.Toolkit.SelectExitEventArgs args)
    {
        Restore(args.interactorObject);
    }

    void Restore(UnityEngine.XR.Interaction.Toolkit.Interactors.IXRInteractor interactor)
    {
        if (!triggerChanged) return;
        if (interactor is XRBaseInputInteractor input)
            input.selectActionTrigger = originalTrigger;
        triggerChanged = false;
    }

    void ScaleToLength()
    {
        if (weaponLength <= 0f) return;
        var renderers = GetComponentsInChildren<MeshRenderer>();
        if (renderers.Length == 0) return;

        Bounds b = renderers[0].bounds;
        foreach (var r in renderers) b.Encapsulate(r.bounds);
        float max = Mathf.Max(b.size.x, b.size.y, b.size.z);
        if (max > 0f) transform.localScale *= weaponLength / max;
    }
}
