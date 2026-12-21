using Lysogenic.Core;
using Lysogenic.Body;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lysogenic.World
{
    /// <summary>
    /// A zone's light and colour (Phase 19.2): the tissue colours the toon shader reads, the warm glow behind the walls,
    /// the cool fluid on rims, fog, ambient light, the key light and the camera's background. Zones load on top of the
    /// Game scene, so the look is applied when the zone's scene loads rather than baked into it. The glow behind the
    /// tissue breathes with the lungs or beats with the heart. Post-processing comes from the zone's own Volume.
    /// </summary>
    [ExecuteAlways]
    public sealed class ZoneLook : MonoBehaviour
    {
        private static readonly int TissueLitId = Shader.PropertyToID("_LysoTissueLit");
        private static readonly int TissueShadowId = Shader.PropertyToID("_LysoTissueShadow");
        private static readonly int BacklightId = Shader.PropertyToID("_LysoBacklight");
        private static readonly int GlowThroughId = Shader.PropertyToID("_LysoGlowThrough");
        private static readonly int FluidId = Shader.PropertyToID("_LysoFluid");
        private static readonly int GlowPulseId = Shader.PropertyToID("_LysoGlowPulse");

        public enum Pulse { None, Breath, Heart }

        /// <summary>The look in charge now (the zone most recently loaded).</summary>
        public static ZoneLook Active { get; private set; }

        [Header("Tissue")]
        [SerializeField] private Color tissueLit = Hex(0xF7C4C9);
        [SerializeField] private Color tissueShadow = Hex(0xB86A82);
        [SerializeField] private Color backlight = Hex(0xFFE0CC);
        [Tooltip("The colour tissue turns where light shines through it.")]
        [SerializeField] private Color glowThrough = Hex(0xFF8A7A);
        [Header("Fluid and fog")]
        [SerializeField] private Color fluid = Hex(0xA8DBFF);
        [SerializeField] private Color fog = Hex(0x8FB4E6);
        [SerializeField, Range(0f, 0.2f)] private float fogDensity = 0.03f;
        [Header("Ambient (trilight)")]
        [SerializeField] private Color ambientSky = Hex(0x9FC8F0);
        [SerializeField] private Color ambientEquator = Hex(0xC98C9E);
        [SerializeField] private Color ambientGround = Hex(0x6A3550);
        [Header("Key light")]
        [SerializeField] private Color keyColor = Hex(0xFFF1E6);
        [SerializeField] private float keyIntensity = 1.05f;
        [SerializeField] private Vector3 keyAngles = new(50f, -30f, 0f);
        [Header("Glow pulse")]
        [Tooltip("How much of the tissue glows through (1 = the lungs).")]
        [SerializeField, Range(0f, 2f)] private float glowAmount = 1f;
        [SerializeField] private Pulse pulse = Pulse.Breath;
        [SerializeField, Range(0f, 1f)] private float pulseDepth = 0.25f;

        public Color Fog => fog;
        public float FogDensity => fogDensity;

        public static Color Hex(int rgb) =>
            new(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);

        /// <summary>Set every value at once (the scene builder's zone palettes).</summary>
        public void Configure(Color tissueLitColor, Color tissueShadowColor, Color backlightColor, Color glowThroughColor, Color fluidColor,
            Color fogColor, float density, Color sky, Color equator, Color ground,
            Color key, float keyStrength, Vector3 keyRotation, float glow, Pulse glowPulse, float glowPulseDepth)
        {
            tissueLit = tissueLitColor;
            tissueShadow = tissueShadowColor;
            backlight = backlightColor;
            glowThrough = glowThroughColor;
            fluid = fluidColor;
            fog = fogColor;
            fogDensity = density;
            ambientSky = sky;
            ambientEquator = equator;
            ambientGround = ground;
            keyColor = key;
            keyIntensity = keyStrength;
            keyAngles = keyRotation;
            glowAmount = glow;
            pulse = glowPulse;
            pulseDepth = glowPulseDepth;
        }

        /// <summary>The lungs' colours, used until a zone says otherwise (the title screen, tests, new scenes).</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void PushDefaults()
        {
            Shader.SetGlobalColor(TissueLitId, Hex(0xF7C4C9));
            Shader.SetGlobalColor(TissueShadowId, Hex(0xB86A82));
            Shader.SetGlobalColor(BacklightId, Hex(0xFFE0CC));
            Shader.SetGlobalColor(GlowThroughId, Hex(0xFF8A7A));
            Shader.SetGlobalColor(FluidId, Hex(0xA8DBFF));
            Shader.SetGlobalFloat(GlowPulseId, 1f);
        }

        private void OnEnable()
        {
            Active = this;
            Apply();
        }

        private void OnDisable()
        {
            if (Active == this) Active = null;
        }

        private void OnValidate()
        {
            if (isActiveAndEnabled && Active == this) Apply();
        }

        /// <summary>Push this look to the shaders, and while playing to the fog, ambient, key light and camera.</summary>
        public void Apply()
        {
            Shader.SetGlobalColor(TissueLitId, tissueLit);
            Shader.SetGlobalColor(TissueShadowId, tissueShadow);
            Shader.SetGlobalColor(BacklightId, backlight);
            Shader.SetGlobalColor(GlowThroughId, glowThrough);
            Shader.SetGlobalColor(FluidId, fluid);
            Shader.SetGlobalFloat(GlowPulseId, glowAmount);
            // In the editor the scene builder writes these into the zone's own scene; at runtime the zone sits on
            // top of the Game scene, whose settings are the ones that count.
            if (!Application.isPlaying) return;
            ApplySceneSettings();
        }

        /// <summary>Fog, ambient, key light and the camera's clear colour, for whichever scene is active.</summary>
        public void ApplySceneSettings()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = fog;
            RenderSettings.fogDensity = fogDensity;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = ambientSky;
            RenderSettings.ambientEquatorColor = ambientEquator;
            RenderSettings.ambientGroundColor = ambientGround;

            Light key = RenderSettings.sun;
            if (key == null)
            {
                foreach (Light l in FindObjectsByType<Light>(FindObjectsInactive.Exclude))
                    if (l.type == LightType.Directional) { key = l; break; }
            }
            if (key != null)
            {
                key.color = keyColor;
                key.intensity = keyIntensity;
                key.transform.rotation = Quaternion.Euler(keyAngles);
            }

            Camera cam = Camera.main;
            if (cam != null)
            {
                // The fog's own colour, so open tube ends melt into the distance instead of showing as a hole.
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = fog;
            }
        }

        private void Update()
        {
            if (Active != this || pulse == Pulse.None) return;
            float beat = pulse == Pulse.Heart
                ? BodyRhythm.SampleCurrent(RhythmChannel.HeartPulse)
                : BodyRhythm.SampleCurrent(RhythmChannel.BreathFullness);
            // Reduce motion: the glow barely moves with the breath or the beat.
            float depth = GameSettings.ReduceMotion ? pulseDepth * 0.15f : pulseDepth;
            Shader.SetGlobalFloat(GlowPulseId, glowAmount * (1f - depth * 0.5f + depth * beat));
        }
    }
}
