// Sound that is only heard inside a room: these speakers are muted for you while you are outside the box.
// If a video player looks after the speakers it may unmute them again, so test it with yours.
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class WorldQuietZone : UdonSharpBehaviour
{
    [Tooltip("The room. A box collider with Is Trigger ticked.")]
    public BoxCollider room;
    public AudioSource[] speakers;

    private float next;
    private bool known;
    private bool wasInside;

    private void Update()
    {
        if (Time.time < next) return;
        next = Time.time + 0.2f;
        VRCPlayerApi me = Networking.LocalPlayer;
        if (!Utilities.IsValid(me) || room == null || speakers == null) return;
        Vector3 p = room.transform.InverseTransformPoint(me.GetPosition() + Vector3.up * 0.5f) - room.center;
        Vector3 h = room.size * 0.5f;
        bool inside = Mathf.Abs(p.x) <= h.x && Mathf.Abs(p.y) <= h.y && Mathf.Abs(p.z) <= h.z;
        if (known && inside == wasInside) return;
        known = true;
        wasInside = inside;
        foreach (AudioSource a in speakers) if (a != null) a.mute = !inside;
    }
}
