// A light dimmer. Only the person who moves the slider sees the change.
// It turns down lights, darkens the room's materials (so baked light dims too), fades glowing ones and lowers the
// ambient light. The materials it changes are this player's own copies, never the files in the project.
using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class WorldDimmer : UdonSharpBehaviour
{
    public Slider slider;
    public Text label;
    [Tooltip("Realtime and mixed lights to turn down.")]
    public Light[] lights;
    [Tooltip("Everything in the room that should darken. Leave out screens and signs.")]
    public Renderer[] renderers;
    [Range(0f, 1f), Tooltip("How bright the room still is at the bottom of the slider.")]
    public float darkest = 0.08f;
    [Tooltip("Also dim the scene's ambient light and reflections, which is what lights avatars in a baked world.")]
    public bool dimAmbient = true;
    [Tooltip("Optional: only dim the ambient light while you are inside this box.")]
    public BoxCollider room;

    private float[] lightLevel;
    private Material[] mats;
    private Color[] baseColor;
    private Color[] baseGlow;
    private bool[] hasColor;
    private bool[] hasGlow;
    private int count;
    private Color sky, equator, ground;
    private float reflection;
    private bool ready;
    private bool outside;
    private float next;

    private void Start() { Setup(); Apply(); }

    /// The slider calls this.
    public void SliderChanged() { if (!ready) Setup(); Apply(); }

    private void Setup()
    {
        ready = true;
        sky = RenderSettings.ambientSkyColor; equator = RenderSettings.ambientEquatorColor; ground = RenderSettings.ambientGroundColor;
        reflection = RenderSettings.reflectionIntensity;
        lightLevel = new float[lights == null ? 0 : lights.Length];
        for (int i = 0; i < lightLevel.Length; i++) if (lights[i] != null) lightLevel[i] = lights[i].intensity;

        // One copy of each material, shared by everything that used the original.
        int slots = 0;
        if (renderers != null) foreach (Renderer r in renderers) if (r != null) slots += r.sharedMaterials.Length;
        Material[] from = new Material[slots];
        mats = new Material[slots]; baseColor = new Color[slots]; baseGlow = new Color[slots]; hasColor = new bool[slots]; hasGlow = new bool[slots];
        if (renderers == null) return;
        foreach (Renderer r in renderers)
        {
            if (r == null) continue;
            Material[] shared = r.sharedMaterials;
            Material[] own = r.materials;
            for (int s = 0; s < shared.Length; s++)
            {
                if (shared[s] == null) continue;
                int at = -1;
                for (int i = 0; i < count; i++) if (from[i] == shared[s]) { at = i; break; }
                if (at >= 0) { own[s] = mats[at]; continue; }
                Material m = own[s];
                from[count] = shared[s]; mats[count] = m;
                hasColor[count] = m.HasProperty("_Color");
                if (hasColor[count]) baseColor[count] = m.GetColor("_Color");
                if (m.HasProperty("_EmissionColor")) { baseGlow[count] = m.GetColor("_EmissionColor"); hasGlow[count] = baseGlow[count].maxColorComponent > 0f; }
                count++;
            }
            r.sharedMaterials = own;
        }
    }

    private void Apply()
    {
        float v = slider != null ? slider.value : 1f;
        float k = Mathf.Lerp(darkest, 1f, v);
        for (int i = 0; i < lightLevel.Length; i++) if (lights[i] != null) lights[i].intensity = lightLevel[i] * v;
        for (int i = 0; i < count; i++)
        {
            if (hasColor[i]) { Color c = baseColor[i] * k; c.a = baseColor[i].a; mats[i].SetColor("_Color", c); }
            if (hasGlow[i]) mats[i].SetColor("_EmissionColor", baseGlow[i] * v);
        }
        Ambient();
        if (label != null) label.text = "Lights  " + Mathf.RoundToInt(v * 100f) + "%";
    }

    private void Ambient()
    {
        if (!dimAmbient) return;
        float k = outside ? 1f : Mathf.Lerp(darkest, 1f, slider != null ? slider.value : 1f);
        RenderSettings.ambientSkyColor = sky * k; RenderSettings.ambientEquatorColor = equator * k; RenderSettings.ambientGroundColor = ground * k;
        RenderSettings.reflectionIntensity = reflection * k;
    }

    private void Update()
    {
        if (room == null || !dimAmbient || Time.time < next) return;
        next = Time.time + 0.2f;
        VRCPlayerApi me = Networking.LocalPlayer;
        if (!Utilities.IsValid(me)) return;
        Vector3 p = room.transform.InverseTransformPoint(me.GetPosition() + Vector3.up * 0.5f) - room.center;
        Vector3 h = room.size * 0.5f;
        bool now = Mathf.Abs(p.x) > h.x || Mathf.Abs(p.y) > h.y || Mathf.Abs(p.z) > h.z;
        if (now == outside) return;
        outside = now;
        if (ready) Ambient();
    }
}
