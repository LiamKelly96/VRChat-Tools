// The World Art water, spray and sculpted shaders take their light from these colours. Without this in the scene, water is black in game.
// Put one in the world. Change the colours while it runs for a sunset or night, then call Apply().
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

namespace WorldArt
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class ArtDaylight : UdonSharpBehaviour
    {
        public Color skyTop = new Color(0.18f, 0.50f, 0.84f), skyMiddle = new Color(0.50f, 0.74f, 0.94f), skyLow = new Color(0.81f, 0.91f, 0.95f);
        public Color waterDeep = new Color(0.12f, 0.44f, 0.66f), waterShallow = new Color(0.31f, 0.75f, 0.82f), sunlight = new Color(1f, 0.94f, 0.82f);
        [Tooltip("The sun or moon, for glints on water.")] public Transform sun;
        [Range(0f, 1f), Tooltip("0 is day, 1 is night. Lanterns only show at night.")] public float night;
        [Tooltip("Lanterns that light painted models without real lights: x, y, z and how far each one reaches. Up to 24.")] public Vector4[] lanterns = new Vector4[0];

        private void Start() { Apply(); }

        public void Apply()
        {
            Put("_UdonSkyTop", skyTop, 1f); Put("_UdonSkyMiddle", skyMiddle, 1f); Put("_UdonSkyLow", skyLow, 1f);
            Put("_UdonWaterDeep", waterDeep, 1f); Put("_UdonWaterLit", waterShallow, 1f); Put("_UdonGlitter", sunlight, 1.1f);
            Vector3 d = sun != null ? -sun.forward : Vector3.up;
            VRCShader.SetGlobalVector(VRCShader.PropertyToID("_UdonSunDir"), new Vector4(d.x, d.y, d.z, night > 0.5f ? 1f : 0f));
            VRCShader.SetGlobalVector(VRCShader.PropertyToID("_UdonWeather"), new Vector4(0.4f, 0f, 0f, 0f));
            VRCShader.SetGlobalFloat(VRCShader.PropertyToID("_UdonNight"), night);
            // the shaders always read 24, so fill the rest with lanterns far away
            Vector4[] all = new Vector4[24];
            for (int i = 0; i < 24; i++) all[i] = i < lanterns.Length ? lanterns[i] : new Vector4(0f, -9999f, 0f, 0.01f);
            VRCShader.SetGlobalVectorArray(VRCShader.PropertyToID("_UdonLanterns"), all);
        }

        private void Put(string name, Color c, float strength) { VRCShader.SetGlobalVector(VRCShader.PropertyToID(name), (Vector4)(c.linear * strength)); }
    }
}
