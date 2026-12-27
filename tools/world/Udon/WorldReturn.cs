// A pickup that goes back to where it started a while after it is put down, so props don't end up all over the world.
using UdonSharp;
using UnityEngine;
using VRC.SDK3.Components;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.NoVariableSync)]
public class WorldReturn : UdonSharpBehaviour
{
    [Tooltip("Seconds after being put down.")]
    public float returnAfter = 90f;

    private VRCPickup pickup;
    private VRCObjectSync sync;
    private Vector3 home;
    private float leftAt;

    private void Start()
    {
        pickup = (VRCPickup)GetComponent(typeof(VRCPickup));
        sync = (VRCObjectSync)GetComponent(typeof(VRCObjectSync));
        home = transform.position;
    }

    public override void OnDrop() { Wait(); }

    // Whoever held it may have left: the new owner takes care of it.
    public override void OnOwnershipTransferred(VRCPlayerApi player) { if (Networking.IsOwner(gameObject)) Wait(); }

    private void Wait()
    {
        leftAt = Time.time;
        SendCustomEventDelayedSeconds(nameof(_GoHome), returnAfter + 0.5f);
    }

    public void _GoHome()
    {
        if (!Networking.IsOwner(gameObject) || Time.time < leftAt + returnAfter) return;
        if (pickup != null && pickup.IsHeld) return;
        if ((transform.position - home).sqrMagnitude < 0.0004f) return;
        if (sync != null) sync.Respawn();
    }
}
