using UnityEngine;

namespace TheHunted
{
    /// <summary>A failing light: it hums at a slightly unsteady brightness and now and then cuts out.</summary>
    [RequireComponent(typeof(Light))]
    public sealed class FlickerLight : MonoBehaviour
    {
        // The glowing tube; its emission goes dark with the light. Optional.
        public Renderer Tube;
        public float CutOutsPerSecond = 0.6f;
        public float LongestCutOut = 0.25f;

        // How far the steady hum dips below full brightness.
        private const float HumDepth = 0.2f;

        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        private Light lamp;
        private float fullIntensity;
        private Color fullEmission;
        private float darkUntil;
        private MaterialPropertyBlock block;

        private void Awake()
        {
            lamp = GetComponent<Light>();
            fullIntensity = lamp.intensity;
            block = new MaterialPropertyBlock();
            if (Tube != null)
            {
                fullEmission = Tube.sharedMaterial.GetColor(EmissionColor);
            }
        }

        private void Update()
        {
            if (Time.time >= darkUntil && Random.value < CutOutsPerSecond * Time.deltaTime)
            {
                darkUntil = Time.time + Random.Range(0.03f, LongestCutOut);
            }

            bool dark = Time.time < darkUntil;
            float hum = 1f - HumDepth * Mathf.PerlinNoise(Time.time * 8f, 0f);
            float level = dark ? 0f : hum;
            lamp.intensity = fullIntensity * level;

            if (Tube != null)
            {
                block.SetColor(EmissionColor, fullEmission * level);
                Tube.SetPropertyBlock(block);
            }
        }
    }
}
