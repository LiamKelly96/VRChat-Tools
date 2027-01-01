// World Tools. Put this beside your menu script and call Place() when it opens and Away() when it closes. Your script still shows and hides the panel.
// For a menu that fills the screen on a desktop, tick full, read mouse for where the cursor is, and call Immobilize while it is open.
// Keeps a menu on your screen. It comes along wherever you walk, swim or sail, and only closes when you close it.
// You point by looking, so it can't be stuck to your eyes: while you stand it holds still for you to look around it, and catches up once you look past its edge.
// While you walk you're reading, not pointing, so it stays in the middle.
// With full ticked, a desktop gets it stuck to the screen instead, and your mouse moves a cursor over it. Turning your head can't be stopped, but the menu hides the world, so you don't see it.
// In VR it goes with your play space, so leaning in to read and poking a button still work.
using UdonSharp;
using UnityEngine;
using VRC.SDK3.Rendering;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class WorldViewPanel : UdonSharpBehaviour
{
    public Transform panel;
    [Tooltip("The boat or car you are sitting in, if there is one. Set it from your vehicle script when you get in, and back to nothing when you get out.")]
    public Transform vehicle;
    [Tooltip("Half the panel's width and height, in metres, before it's scaled.")]
    public Vector2 half = new Vector2(0.81f, 0.55f);
    [Tooltip("How many degrees past its edge you can look before it follows.")]
    public float spare = 5f;
    [Tooltip("How quickly it catches up.")]
    public float speed = 7f;
    [Tooltip("How many degrees off the middle it can be while you walk.")]
    public float walking = 12f;
    [Header("Filling the screen, on a desktop only")]
    public bool full;
    [Tooltip("How far the cursor goes for how far the mouse does. 1 is as far as your view would have turned.")]
    public float mouseSpeed = 1.3f;
    [System.NonSerialized] public Vector2 mouse; // where the cursor is on the panel
    private float lastYaw, lastPitch;

    private bool up, vr, chasing, leaning, wasVr;
    private float far = 1f, low, body = 1f, yaw, pitch;
    private Vector3 anchor; // where your eyes were, in the space it goes along with
    private Transform deck, deckWas;
    private Vector3 baseAt;
    private Quaternion baseTurn = Quaternion.identity;
    private Vector3 stoodAt;
    private float pace, walked;

    private Vector3 EyeAt(VRCPlayerApi me) { return vr ? me.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position : VRCCameraSettings.ScreenCamera.Position; }
    private Quaternion EyeTurn(VRCPlayerApi me) { return vr ? me.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).rotation : VRCCameraSettings.ScreenCamera.Rotation; }

    /// Puts it in front of you. ahead and down are in metres, size is its scale, and person is how big you are, where 1 is 1.6 m to the eyes.
    public void Place(float ahead, float down, float size, float person)
    {
        VRCPlayerApi me = Networking.LocalPlayer;
        if (!Utilities.IsValid(me)) return;
        vr = me.IsUserInVR();
        wasVr = vr;
        far = ahead; low = down; body = person;
        panel.localScale = Vector3.one * size;
        Base(me);
        deckWas = deck;
        Vector3 flat = Quaternion.Inverse(baseTurn) * EyeTurn(me) * Vector3.forward;
        yaw = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
        pitch = Rest();
        anchor = Quaternion.Inverse(baseTurn) * (EyeAt(me) - baseAt);
        chasing = false;
        leaning = false;
        stoodAt = me.GetPosition();
        pace = 0f;
        walked = 0f;
        up = true;
        mouse = Vector2.zero;
        lastYaw = yaw;
        lastPitch = Down(Quaternion.Inverse(baseTurn) * EyeTurn(me) * Vector3.forward);
        if (full && !vr) Stick(me, Quaternion.Inverse(baseTurn)); else Put();
    }

    public void Away() { up = false; }

    private float Down(Vector3 look) { return -Mathf.Asin(Mathf.Clamp(look.y, -1f, 1f)) * Mathf.Rad2Deg; }

    // Stuck to the screen. Your view still turns with the mouse, so how much it turned is how far the cursor goes.
    private void Stick(VRCPlayerApi me, Quaternion back)
    {
        Quaternion eyes = EyeTurn(me);
        Vector3 look = back * eyes * Vector3.forward;
        float nowPitch = Down(look), nowYaw = Mathf.Abs(look.x) + Mathf.Abs(look.z) < 0.05f ? lastYaw : Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg;
        float right = Mathf.DeltaAngle(lastYaw, nowYaw), rise = lastPitch - nowPitch;
        lastYaw = nowYaw;
        lastPitch = nowPitch;
        if (Mathf.Abs(nowPitch) > 78f && Mathf.Abs(rise) < 0.01f) rise = Input.GetAxis("Mouse Y") * 2f; // you can't look any further up or down, but the cursor can still go
        float scale = mouseSpeed * Mathf.Deg2Rad * far / panel.localScale.x;
        mouse.x = Mathf.Clamp(mouse.x + right * scale, -half.x, half.x);
        mouse.y = Mathf.Clamp(mouse.y + rise * scale, -half.y, half.y);
        panel.SetPositionAndRotation(EyeAt(me) + eyes * Vector3.forward * far, eyes);
    }

    private float Rest() { return Mathf.Atan2(low, far) * Mathf.Rad2Deg; }

    // What it goes along with: the boat you're in, your play space in VR, or nothing but your eyes.
    private void Base(VRCPlayerApi me)
    {
        deck = vehicle;
        if (deck != null) { baseAt = deck.position; baseTurn = deck.rotation; return; }
        baseAt = Vector3.zero;
        baseTurn = Quaternion.identity;
        if (!vr) return;
        VRCPlayerApi.TrackingData floor = me.GetTrackingData(VRCPlayerApi.TrackingDataType.Origin);
        baseAt = floor.position;
        baseTurn = Quaternion.Euler(0f, floor.rotation.eulerAngles.y, 0f);
    }

    private void Put()
    {
        Quaternion turn = baseTurn * Quaternion.Euler(pitch, yaw, 0f);
        panel.SetPositionAndRotation(baseAt + baseTurn * anchor + turn * Vector3.forward * Mathf.Sqrt(far * far + low * low), turn);
    }

    public override void PostLateUpdate()
    {
        if (!up) return;
        VRCPlayerApi me = Networking.LocalPlayer;
        if (!Utilities.IsValid(me)) return;
        Base(me);
        Quaternion back = Quaternion.Inverse(baseTurn);
        if (full && !vr)
        {
            if (deck != deckWas) { deckWas = deck; Vector3 l = back * EyeTurn(me) * Vector3.forward; lastYaw = Mathf.Atan2(l.x, l.z) * Mathf.Rad2Deg; lastPitch = Down(l); }
            Stick(me, back);
            return;
        }
        Vector3 eye = back * (EyeAt(me) - baseAt);
        if (deck != deckWas || vr != wasVr) // you've just sat down in a boat or got out, so it carries on from where it was
        {
            deckWas = deck;
            wasVr = vr;
            Vector3 was = back * panel.rotation * Vector3.forward;
            yaw = Mathf.Atan2(was.x, was.z) * Mathf.Rad2Deg;
            pitch = -Mathf.Asin(Mathf.Clamp(was.y, -1f, 1f)) * Mathf.Rad2Deg;
            anchor = eye;
            chasing = true;
        }
        float k = 1f - Mathf.Exp(-speed * Time.deltaTime);

        // where you are
        if (vr)
        {
            float off = Vector3.Distance(anchor, eye);
            if (off > 1.5f * body) anchor = eye; // moved in one go, as when you sit down
            else if (off > 0.24f * body) leaning = true;
            if (leaning) { anchor = Vector3.Lerp(anchor, eye, k); if (off < 0.04f * body) leaning = false; }
        }
        else anchor = eye;

        // whether you're walking. A jump is a teleport, and in a boat you're sitting still
        Vector3 here = me.GetPosition();
        Vector3 step = here - stoodAt;
        step.y = 0f;
        stoodAt = here;
        if (step.magnitude < 2f) pace = Mathf.Lerp(pace, deck != null ? 0f : step.magnitude / Mathf.Max(0.001f, Time.deltaTime), 1f - Mathf.Exp(-8f * Time.deltaTime));
        walked = pace > 0.7f ? walked + Time.deltaTime : 0f;

        // where you're looking
        Vector3 look = back * EyeTurn(me) * Vector3.forward;
        float lookYaw = Mathf.Abs(look.x) + Mathf.Abs(look.z) < 0.05f ? yaw : Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg;
        float want = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(look.y, -1f, 1f)) * Mathf.Rad2Deg + Rest(), -60f, 65f);
        float across = Mathf.DeltaAngle(yaw, lookYaw), over = want - pitch;
        float size = panel.localScale.x, sideways = Mathf.Atan2(half.x * size, far) * Mathf.Rad2Deg + spare, upright = Mathf.Atan2(half.y * size, far) * Mathf.Rad2Deg + spare;
        if (walked > 0.3f) { sideways = Mathf.Min(sideways, walking); upright = Mathf.Min(upright, walking); }
        if (Mathf.Abs(across) > sideways || Mathf.Abs(over) > upright) chasing = true;
        if (chasing)
        {
            yaw += across * k;
            pitch += over * k;
            if (Mathf.Abs(across) < 2f && Mathf.Abs(over) < 2f) chasing = false;
        }
        Put();
    }
}
