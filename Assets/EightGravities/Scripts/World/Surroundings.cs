using System;
using UnityEngine;

namespace EightGravities
{
    /// <summary>Colours of the air and the light of one place.</summary>
    [Serializable]
    public struct Air
    {
        public Color zenith, middle, horizon, below, sun, light, shadow;
        public Vector2 sunTurn;      // where the sun stands in the sky: compass direction and height above the horizon, in degrees
        public Vector2 lightTurn;    // where the light on the jumper comes from; a little more from the front than the sun in the picture
        public float sunSize, sunGlow, glowSize, middleHeight, stars, bands, fade, fadeMost;
        public float wind;           // loudness of the wind, 0 where there is no air
        public float exposure;
        public bool starsAround;     // also below the horizon, where there is no ground
    }

    /// <summary>Shows one of the places and hands its colours to the shaders.</summary>
    public sealed class Surroundings : MonoBehaviour
    {
        [SerializeField] internal GameObject[] worlds;
        [SerializeField] internal Air[] airs;
        [SerializeField] internal GameObject pad, map, finale;
        [SerializeField] internal Air mapAir, finaleAir;
        [SerializeField] internal Light sun;

        static readonly int Zenith = Shader.PropertyToID("_EgZenith"), Middle = Shader.PropertyToID("_EgMiddle"), Horizon = Shader.PropertyToID("_EgHorizon"), Below = Shader.PropertyToID("_EgBelow"),
            SunDir = Shader.PropertyToID("_EgSunDir"), SunColour = Shader.PropertyToID("_EgSunColour"), Shape = Shader.PropertyToID("_EgSkyShape"), LightTint = Shader.PropertyToID("_EgLight"), ShadowTint = Shader.PropertyToID("_EgShadow"), Fade = Shader.PropertyToID("_EgAir");

        public Air Now { get; private set; }

        public void ShowWorld(int index)
        {
            for (int i = 0; i < worlds.Length; i++) worlds[i].SetActive(i == index);
            pad.SetActive(true); map.SetActive(false); finale.SetActive(false);
            Apply(airs[index]);
        }

        public void ShowMap() { Clear(); map.SetActive(true); Apply(mapAir); }
        public void ShowFinale() { Clear(); finale.SetActive(true); Apply(finaleAir); }

        void Clear()
        {
            foreach (var world in worlds) world.SetActive(false);
            pad.SetActive(false); map.SetActive(false); finale.SetActive(false);
        }

        internal void Apply(Air air)
        {
            Now = air;
            sun.transform.rotation = Quaternion.Euler(air.lightTurn.y, air.lightTurn.x + 180f, 0f);
            Vector3 towards = Quaternion.Euler(-air.sunTurn.y, air.sunTurn.x, 0f) * Vector3.forward;
            Shader.SetGlobalVector(Zenith, air.zenith.linear); Shader.SetGlobalVector(Middle, air.middle.linear); Shader.SetGlobalVector(Horizon, air.horizon.linear); Shader.SetGlobalVector(Below, air.below.linear);
            Shader.SetGlobalVector(LightTint, air.light.linear * air.exposure); Shader.SetGlobalVector(ShadowTint, air.shadow.linear * air.exposure);
            Shader.SetGlobalVector(SunDir, new Vector4(towards.x, towards.y, towards.z, Mathf.Cos(air.sunSize * Mathf.Deg2Rad)));
            Color c = air.sun.linear;
            Shader.SetGlobalVector(SunColour, new Vector4(c.r, c.g, c.b, air.sunGlow));
            Shader.SetGlobalVector(Shape, new Vector4(air.middleHeight, air.stars, air.glowSize, air.bands));
            Shader.SetGlobalVector(Fade, new Vector4(air.fade, air.fadeMost, air.starsAround ? 1f : 0f, 0f));
        }
    }
}
