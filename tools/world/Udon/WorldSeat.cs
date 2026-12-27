// Click to sit down. Goes on the same object as a VRC Station and a collider.
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class WorldSeat : UdonSharpBehaviour
{
    public override void Interact()
    {
        VRCPlayerApi me = Networking.LocalPlayer;
        if (Utilities.IsValid(me)) me.UseAttachedStation();
    }
}
