// Step on it and it throws you up.
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class WorldBounce : UdonSharpBehaviour
{
    public Vector3 launch = new Vector3(0f, 9f, 0f);
    [Tooltip("Off: added to the way you were already running. On: always exactly this throw, for aimed ones.")]
    public bool aimed;
    [Tooltip("Squashes when stepped on.")]
    public Transform squash;
    public AudioSource sound;

    private Vector3 size;
    private bool wobbling;
    private float t = 9f;
    private float last = -9f;

    private void Start() { if (squash != null) size = squash.localScale; }

    public override void OnPlayerTriggerEnter(VRCPlayerApi player)
    {
        if (!Utilities.IsValid(player)) return;
        t = 0f;
        if (squash != null && !wobbling)
        {
            wobbling = true;
            SendCustomEventDelayedFrames(nameof(_Wobble), 1);
        }
        if (!player.isLocal || Time.time - last < 0.25f) return;
        last = Time.time;
        Vector3 v = player.GetVelocity();
        player.SetVelocity(aimed ? launch : new Vector3(v.x + launch.x, launch.y, v.z + launch.z));
        if (sound == null) return;
        sound.pitch = Random.Range(0.9f, 1.15f);
        sound.Play();
    }

    public void _Wobble()
    {
        if (t > 1f) { squash.localScale = size; wobbling = false; return; }
        float s = Mathf.Cos(t * 22f) * Mathf.Exp(-t * 5f) * 0.3f;
        squash.localScale = new Vector3(size.x * (1f + s * 0.5f), size.y * (1f - s), size.z * (1f + s * 0.5f));
        t += Time.deltaTime;
        SendCustomEventDelayedFrames(nameof(_Wobble), 1);
    }
}
