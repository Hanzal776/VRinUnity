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

    [Header("Zvuk (když je prázdné, vygeneruje se jednoduchý zvuk)")]
    public AudioClip shotSound;
    public AudioClip hitSound;
    [Range(0f, 1f)] public float volume = 0.8f;

    [Header("Vibrace ovladače")]
    [Range(0f, 1f)] public float hapticAmplitude = 0.7f;
    public float hapticDuration = 0.12f;

    XRGrabInteractable grab;
    float nextShotTime;
    bool prevFire, prevDrop;
    AudioSource audioSource;

    void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f; // 2D zvuk – vždy slyšet, bez útlumu vzdáleností
        if (GetComponent<RedDotSight>() == null) gameObject.AddComponent<RedDotSight>(); // červená tečka pro míření
        if (shotSound == null) shotSound = Resources.Load<AudioClip>("Sounds/shot");
        if (hitSound == null) hitSound = Resources.Load<AudioClip>("Sounds/hit");
        if (shotSound == null) shotSound = SynthSound(0.25f, 0f, 1f, 18f);   // šum = výstřel
        if (hitSound == null) hitSound = SynthSound(0.35f, 1400f, 0.25f, 9f); // zvonivý tón = zásah
    }

    // Jednoduchý syntetický zvuk: šum + tón s klesající hlasitostí
    static AudioClip SynthSound(float length, float freq, float noise, float decay)
    {
        int rate = 44100;
        var data = new float[(int)(rate * length)];
        var rnd = new System.Random(42);
        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / rate;
            float env = Mathf.Exp(-decay * t);
            float n = (float)(rnd.NextDouble() * 2.0 - 1.0) * noise;
            float tone = freq > 0f ? Mathf.Sin(2f * Mathf.PI * freq * t) * (1f - noise) : 0f;
            data[i] = (n + tone) * env;
        }
        var clip = AudioClip.Create("synth", data.Length, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }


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

        // Vibrace ovladače
        if (device.TryGetHapticCapabilities(out HapticCapabilities caps) && caps.supportsImpulse)
            device.SendHapticImpulse(0, hapticAmplitude, hapticDuration);
    }

    static bool Pressed(InputDevice device, InputFeatureUsage<bool> usage)
        => device.TryGetFeatureValue(usage, out bool value) && value;

    public void Shoot()
    {
        Transform origin = muzzle != null ? muzzle : transform;
        Vector3 dir = origin.TransformDirection(localShootDirection.normalized);

        ScoreManager.Instance?.RegisterShot();
        if (shotSound != null) audioSource.PlayOneShot(shotSound, volume);

        RaycastHit[] hits = Physics.RaycastAll(origin.position, dir, range, hitMask, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (var hit in hits)
        {
            if (hit.transform.IsChildOf(transform)) continue; // ignoruj vlastní zbraň

            Target target = hit.collider.GetComponentInParent<Target>();
            if (target != null)
            {
                int points = target.OnHit(hit);
                if (hitSound != null) audioSource.PlayOneShot(hitSound, volume);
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
        // plochá tečka těsně na povrchu (jako díra po kulce)
        mark.transform.SetPositionAndRotation(hit.point + hit.normal * 0.001f, Quaternion.LookRotation(hit.normal));
        mark.transform.localScale = new Vector3(0.03f, 0.03f, 0.004f);
        mark.GetComponent<Renderer>().sharedMaterial = RuntimeMaterials.Create(Color.black);
        Destroy(mark, 10f);
    }
}
