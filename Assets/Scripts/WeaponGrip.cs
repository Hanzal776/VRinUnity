using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Attachment;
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

    [Header("Automatické srovnání")]
    [Tooltip("Zbraň se po uchopení sama natočí hlavní dopředu a rukojetí dolů. Zbraň musí mít nejdelší rozměr = délka hlavně.")]
    public bool autoAlign = true;
    [Tooltip("Otočí zbraň o 180° (hlaveň na druhou stranu). Vypni, pokud míří špatně.")]
    public bool reverseDirection = true;
    [Tooltip("Zaškrtni, pokud je zbraň vzhůru nohama")]
    public bool flipUp = false;
    [Tooltip("Zbraň se drží za střed. Vypni, pokud chceš držet za počátek modelu (Grip Position).")]
    public bool holdAtCenter = true;

    [Header("Přenesení před ovladač")]
    [Tooltip("Po uchopení se zbraň okamžitě přenese a drží před ovladačem o tento posun (v prostoru ovladače: Z = dopředu, Y = nahoru).")]
    public Vector3 offsetFromController = new Vector3(0f, 0f, 0.15f);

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
        Quaternion alignRot = Quaternion.identity;
        Vector3 center = Vector3.zero;
        Vector3 muzzleLocal = Vector3.zero;
        if (autoAlign || holdAtCenter)
            ComputeAlignment(out alignRot, out center, out muzzleLocal);

        gripPoint.localPosition = (holdAtCenter ? center : Vector3.zero) + gripPosition;
        gripPoint.localRotation = (autoAlign ? alignRot : Quaternion.identity) * Quaternion.Euler(gripRotation);

        // Hlaveň: střílí se z ní ve směru "dopředu" (ven z ruky)
        var weapon = GetComponent<Weapon>();
        if (weapon != null)
        {
            if (weapon.muzzle == null)
            {
                var m = new GameObject("Muzzle").transform;
                m.SetParent(transform, false);
                weapon.muzzle = m;
            }
            weapon.muzzle.localPosition = muzzleLocal;
            weapon.muzzle.localRotation = gripPoint.localRotation;
            weapon.localShootDirection = Vector3.forward;
        }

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
        // Vždy se chytá do ruky, ne na dálku paprskem (jinak zbraň zůstane na místě)
        grab.farAttachMode = InteractableFarAttachMode.Near;
        grab.attachEaseInTime = 0f; // zbraň se přenese okamžitě, bez plynulého dojezdu
    }

    Transform movedAttach;
    Vector3 originalAttachPos;

    void OnSelectEntered(UnityEngine.XR.Interaction.Toolkit.SelectEnterEventArgs args)
    {
        RestoreAttach();
        Transform attach = args.interactorObject.GetAttachTransform(grab);
        if (attach == null) return;
        movedAttach = attach;
        originalAttachPos = attach.localPosition;
        attach.localPosition = originalAttachPos + offsetFromController;
    }

    void RestoreAttach()
    {
        if (movedAttach != null) movedAttach.localPosition = originalAttachPos;
        movedAttach = null;
    }

    XRBaseInputInteractor.InputTriggerType originalTrigger;
    bool triggerChanged;

    void OnEnable()
    {
        grab.hoverEntered.AddListener(OnHoverEntered);
        grab.hoverExited.AddListener(OnHoverExited);
        grab.selectEntered.AddListener(OnSelectEntered);
        grab.selectExited.AddListener(OnSelectExited);
    }

    void OnDisable()
    {
        grab.hoverEntered.RemoveListener(OnHoverEntered);
        grab.hoverExited.RemoveListener(OnHoverExited);
        grab.selectEntered.RemoveListener(OnSelectEntered);
        grab.selectExited.RemoveListener(OnSelectExited);
        RestoreAttach();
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
        RestoreAttach();
        Restore(args.interactorObject);
    }

    void Restore(UnityEngine.XR.Interaction.Toolkit.Interactors.IXRInteractor interactor)
    {
        if (!triggerChanged) return;
        if (interactor is XRBaseInputInteractor input)
            input.selectActionTrigger = originalTrigger;
        triggerChanged = false;
    }

    // Z rozměrů modelu určí: nejdelší osa = hlaveň (dopředu), prostřední osa = nahoru
    void ComputeAlignment(out Quaternion rot, out Vector3 center, out Vector3 muzzle)
    {
        rot = Quaternion.identity; center = Vector3.zero; muzzle = Vector3.zero;
        var renderers = GetComponentsInChildren<MeshRenderer>();
        if (renderers.Length == 0) return;

        Vector3 min = Vector3.positiveInfinity, max = Vector3.negativeInfinity;
        foreach (var r in renderers)
        {
            Bounds b = r.bounds;
            for (int i = 0; i < 8; i++)
            {
                Vector3 c = b.center + Vector3.Scale(b.extents, new Vector3(
                    (i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                Vector3 l = transform.InverseTransformPoint(c);
                min = Vector3.Min(min, l); max = Vector3.Max(max, l);
            }
        }
        center = (min + max) * 0.5f;
        Vector3 size = max - min;

        int longest = 0, shortest = 0;
        for (int i = 1; i < 3; i++)
        {
            if (size[i] > size[longest]) longest = i;
            if (size[i] < size[shortest]) shortest = i;
        }
        if (longest == shortest) return;
        int middle = 3 - longest - shortest;

        Vector3 fwd = Vector3.zero; fwd[longest] = reverseDirection ? -1f : 1f;
        Vector3 up = Vector3.zero; up[middle] = flipUp ? -1f : 1f;
        rot = Quaternion.LookRotation(fwd, up);
        muzzle = center + fwd * (size[longest] * 0.5f);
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
