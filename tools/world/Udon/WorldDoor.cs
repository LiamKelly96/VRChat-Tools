// A door that opens and closes when someone clicks it. Everyone sees the same state, including people who join later.
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class WorldDoor : UdonSharpBehaviour
{
    [Tooltip("The hinge the door turns around. The door panel is its child.")]
    public Transform hinge;
    [Tooltip("How far it swings, in degrees. Negative opens the other way.")]
    public float openAngle = 100f;
    [Tooltip("Degrees per second.")]
    public float speed = 160f;
    public AudioSource sound;

    [UdonSynced] private bool open;
    private float angle;

    private void Start() { Words(); }

    public override void Interact()
    {
        Networking.SetOwner(Networking.LocalPlayer, gameObject);
        open = !open;
        RequestSerialization();
        Words();
        if (sound != null) sound.Play();
    }

    public override void OnDeserialization() { Words(); }

    private void Words() { InteractionText = open ? "Close door" : "Open door"; }

    private void Update()
    {
        if (hinge == null) return;
        float target = open ? openAngle : 0f;
        if (Mathf.Approximately(angle, target)) return;
        angle = Mathf.MoveTowards(angle, target, speed * Time.deltaTime);
        hinge.localRotation = Quaternion.Euler(0f, angle, 0f);
    }
}
