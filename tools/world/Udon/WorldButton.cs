// Switches objects on and off: a mirror, a light, a whole room. For everyone or only for the person who presses it.
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class WorldButton : UdonSharpBehaviour
{
    [Tooltip("What it switches.")]
    public GameObject[] targets;
    [Tooltip("Shown while the targets are off, hidden while they are on.")]
    public GameObject[] opposite;
    public bool startsOn;
    [Tooltip("Ticked: everyone sees the change. Not ticked: only the person who pressed it. Leave mirrors unticked.")]
    public bool forEveryone;
    [Tooltip("Buttons that switch off when this one switches on, so only one mirror runs at a time.")]
    public WorldButton[] others;
    [Tooltip("Switches off by itself when you are this far away, in metres. 0 = never. Only for buttons that aren't for everyone.")]
    public float autoOffDistance;

    [Header("Look (all optional)")]
    public MeshRenderer cap;
    public Material onMaterial;
    public Material offMaterial;
    public AudioSource click;
    public string textOn = "Turn off";
    public string textOff = "Turn on";

    [UdonSynced] private bool sharedOn;
    private bool on;
    private bool watching;

    private void Start()
    {
        if (forEveryone && !Networking.IsOwner(gameObject)) Set(sharedOn);
        else { sharedOn = startsOn; Set(startsOn); }
    }

    public override void Interact()
    {
        if (click != null) click.Play();
        bool next = !on;
        if (next && others != null)
            foreach (WorldButton b in others)
                if (b != null && b != this) b.Switch(false);
        Switch(next);
    }

    public void Switch(bool value)
    {
        Set(value);
        if (!forEveryone) return;
        Networking.SetOwner(Networking.LocalPlayer, gameObject);
        sharedOn = value;
        RequestSerialization();
    }

    public override void OnDeserialization() { if (forEveryone) Set(sharedOn); }

    private void Set(bool value)
    {
        on = value;
        if (targets != null) foreach (GameObject g in targets) if (g != null) g.SetActive(on);
        if (opposite != null) foreach (GameObject g in opposite) if (g != null) g.SetActive(!on);
        if (cap != null && onMaterial != null && offMaterial != null) cap.sharedMaterial = on ? onMaterial : offMaterial;
        InteractionText = on ? textOn : textOff;
        if (!on || watching || forEveryone || autoOffDistance <= 0f) return;
        watching = true;
        SendCustomEventDelayedSeconds(nameof(_Watch), 1f);
    }

    public void _Watch()
    {
        watching = false;
        if (!on) return;
        VRCPlayerApi me = Networking.LocalPlayer;
        if (Utilities.IsValid(me) && Vector3.Distance(me.GetPosition(), transform.position) > autoOffDistance) { Set(false); return; }
        watching = true;
        SendCustomEventDelayedSeconds(nameof(_Watch), 1f);
    }
}
