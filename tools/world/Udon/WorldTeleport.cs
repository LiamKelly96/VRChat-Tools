// Sends you to another place: walk into it (its collider is a trigger) or click it.
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class WorldTeleport : UdonSharpBehaviour
{
    [Tooltip("Where people arrive, facing along its blue arrow. Keep it outside the other teleport's trigger.")]
    public Transform exit;
    [Tooltip("Plays where you arrive.")]
    public AudioSource sound;

    private float again;

    public override void OnPlayerTriggerEnter(VRCPlayerApi player)
    {
        if (Utilities.IsValid(player) && player.isLocal) Go();
    }

    public override void Interact() { Go(); }

    private void Go()
    {
        VRCPlayerApi me = Networking.LocalPlayer;
        if (!Utilities.IsValid(me) || exit == null || Time.time < again) return;
        again = Time.time + 1f;
        me.TeleportTo(exit.position, exit.rotation);
        if (sound == null) return;
        sound.transform.position = exit.position;
        sound.Play();
    }
}
