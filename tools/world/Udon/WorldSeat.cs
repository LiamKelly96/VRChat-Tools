// Click to sit down. Goes on the same object as a VRC Station and a collider.
// Set "sit" to the station's enter point, placed on the seat's surface, and people of every size are put at the right height. Leave it empty for the old behaviour.
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class WorldSeat : UdonSharpBehaviour
{
    [Tooltip("For somewhere you lie back, such as a hammock: a plain seat to use in VR instead, where lying down feels wrong.")]
    public WorldSeat upright;

    public override void Interact()
    {
        VRCPlayerApi me = Networking.LocalPlayer;
        if (!Utilities.IsValid(me)) return;
        if (upright != null && me.IsUserInVR()) upright.Sit();
        else Sit();
    }
    public void Sit() { Networking.LocalPlayer.UseAttachedStation(); }

    public override void OnStationEntered(VRCPlayerApi player) { if (Utilities.IsValid(player)) Fit(player); }
    public override void OnStationExited(VRCPlayerApi player) { Unfit(); }

    // Everybody is a different size, so once somebody has sat down their hips are moved to the seat. Everyone's own game does it, so nothing is synced.
    [Tooltip("Where they sit. Its place is the middle of the seat's surface.")]
    public Transform sit;
    private Vector3 sitAt;
    private bool found;
    private VRCPlayerApi sitter;
    private void Fit(VRCPlayerApi player)
    {
        sitter = player;
        SendCustomEventDelayedSeconds(nameof(_Settle), 0.25f);
        SendCustomEventDelayedSeconds(nameof(_Settle), 0.8f);
        SendCustomEventDelayedSeconds(nameof(_Settle), 2f);
    }
    private void Unfit() { sitter = null; if (found) sit.localPosition = sitAt; }
    public void _Settle()
    {
        if (sit == null || !Utilities.IsValid(sitter)) return;
        if (!found) { found = true; sitAt = sit.localPosition; }
        Vector3 hips = sitter.GetBonePosition(HumanBodyBones.Hips), l = sitter.GetBonePosition(HumanBodyBones.LeftUpperLeg), r = sitter.GetBonePosition(HumanBodyBones.RightUpperLeg);
        if (hips == Vector3.zero) return;
        if (l != Vector3.zero && r != Vector3.zero) hips = Vector3.Lerp(hips, (l + r) * 0.5f, 0.6f);
        float tall = Mathf.Clamp(sitter.GetAvatarEyeHeightAsMeters(), 0.2f, 5f);
        Vector3 want = sit.parent.TransformPoint(sitAt) + sit.parent.up * (tall * 0.058f);
        Vector3 by = want - hips;
        if (by.magnitude < 0.01f || by.magnitude > tall * 1.5f) return;
        sit.position += by;
    }
}
