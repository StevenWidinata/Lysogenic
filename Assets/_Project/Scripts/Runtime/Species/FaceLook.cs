using System;
using System.Collections.Generic;
using Lysogenic.Combat;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Movement;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Lysogenic.Species
{
    /// <summary>
    /// The player's face (Phase 20.3b): blinks, mood faces and eyes that look around, on whichever species you're
    /// playing. The mouths and the squeezed-shut eyes are Blender parts inside each species' model, one shown at a
    /// time; the eyelids are one half-ball model, fitted over each eye and turned by code, so a blink, a squint and a
    /// frown are the same lid. The mood follows what the body is acting out (<see cref="FaceMath.For"/>).
    /// </summary>
    public sealed class FaceLook : MonoBehaviour
    {
        private const float PleasedFor = 1.3f, LookRange = 14f, Proud = 0.012f;
        private static readonly string[] MoodParts = { "MouthGrin", "MouthGrinTongue", "MouthLine", "MouthO", "MouthWobble", "ShutL", "ShutR" };

        [Serializable]
        private sealed class Eye
        {
            public Transform ball, pupil, shine, lidHolder, lid;
            public Renderer lidSkin;
            /// <summary>1 or -1: which side of the nose.</summary>
            public float side;
            public Vector3 radii, ballScale, pupilRest, pupilScale, shineRest, lidSize;
        }

        [Serializable]
        private sealed class Face
        {
            public GameObject model;
            public Renderer shell;
            public Eye[] eyes = new Eye[0];
            public GameObject[] mouths = new GameObject[0], shut = new GameObject[0];
            public Vector3[] mouthScale = new Vector3[0];
        }

        [SerializeField] private Face[] faces = new Face[0];

        private PlayerVisual visual;
        private ImmuneTarget target;
        private DockingController docker;
        private MaterialPropertyBlock tint;
        private EyePose pose = FaceMath.Eyes(Mood.Calm);
        private Vector2 look, glance;
        private float blinkAt = -10f, nextBlink = 2f, nextGlance = 1f, pleasedAt = -100f, changedAt = -100f;
        private bool wasInside;
        private Mood? held;

        public Mood Mood { get; private set; } = Mood.Calm;
        /// <summary>Where the pupils are, -1 to 1 each way.</summary>
        public Vector2 Looking => look;
        /// <summary>0..1: how shut the lids are right now.</summary>
        public float LidsShut { get; private set; }

        /// <summary>A model part that belongs to one mood, hidden until it's pulled.</summary>
        public static bool IsMoodPart(string partName)
        {
            if (partName == null || partName.Length < 4 || partName[2] != '_') return false;
            return Array.IndexOf(MoodParts, partName.Substring(3)) >= 0;
        }

        /// <summary>
        /// Find each model's face parts and fit the eyelids. Called by the builder, so everything here is saved in the
        /// scene and a clone (the mutation screen's preview) carries its own.
        /// </summary>
        public void Configure(GameObject[] models, Renderer[] shells, Mesh lid, Mesh lidEdge, Material ink)
        {
            faces = new Face[models.Length];
            for (int i = 0; i < models.Length; i++)
            {
                var face = new Face { model = models[i], shell = shells[i] };
                var mouths = new List<GameObject>();
                var shut = new List<GameObject>();
                var parts = new Dictionary<string, Transform>();
                foreach (Transform t in models[i].GetComponentsInChildren<Transform>(true))
                {
                    if (t.name.Length < 4 || t.name[2] != '_' || t.name.StartsWith("MU_")) continue;
                    string part = t.name.Substring(3);
                    parts[part] = t;
                    // The soft bodies wobble by a centimetre or so: stand the thin lines clear of the skin.
                    if (part.StartsWith("Mouth") || part.StartsWith("Shut") || part.StartsWith("Blush")) t.localPosition += Vector3.forward * Proud;
                    if (part.StartsWith("Mouth")) mouths.Add(t.gameObject);
                    if (part.StartsWith("Shut")) shut.Add(t.gameObject);
                }
                face.mouths = mouths.ToArray();
                face.mouthScale = new Vector3[face.mouths.Length];
                for (int m = 0; m < face.mouths.Length; m++) face.mouthScale[m] = face.mouths[m].transform.localScale;
                face.shut = shut.ToArray();
                face.eyes = new[] { MakeEye(parts, "L", shells[i], lid, lidEdge, ink), MakeEye(parts, "R", shells[i], lid, lidEdge, ink) };
                faces[i] = face;
            }
            Show(Mood.Calm);
        }

        private static Eye MakeEye(Dictionary<string, Transform> parts, string side, Renderer shell, Mesh lid, Mesh lidEdge, Material ink)
        {
            Transform ball = parts["Eye" + side], pupil = parts["Pupil" + side], shine = parts["Shine" + side];
            Vector3 radii = ball.GetComponent<MeshFilter>().sharedMesh.bounds.extents;
            var holder = new GameObject("Lid " + side).transform;
            holder.SetParent(ball.parent, false);
            holder.localPosition = ball.localPosition;
            // A little proud of the eye, and deep enough to pass over the pupil and its shine.
            Vector3 size = Vector3.Scale(Vector3.Scale(radii, ball.localScale), new Vector3(1.07f, 1.07f, 1.38f));
            holder.localScale = size;
            var skin = new GameObject("Lid Skin");
            skin.transform.SetParent(holder, false);
            skin.AddComponent<MeshFilter>().sharedMesh = lid;
            var r = skin.AddComponent<MeshRenderer>();
            r.sharedMaterial = shell.sharedMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var edge = new GameObject("Lid Edge");
            edge.transform.SetParent(skin.transform, false);
            edge.AddComponent<MeshFilter>().sharedMesh = lidEdge;
            var e = edge.AddComponent<MeshRenderer>();
            e.sharedMaterial = ink;
            e.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            holder.gameObject.SetActive(false);
            return new Eye
            {
                ball = ball, pupil = pupil, shine = shine, lidHolder = holder, lid = skin.transform, lidSkin = r,
                side = ball.localPosition.x >= 0f ? 1f : -1f, radii = radii, ballScale = ball.localScale,
                pupilRest = pupil.localPosition, pupilScale = pupil.localScale, shineRest = shine.localPosition, lidSize = size,
            };
        }

        private void Awake()
        {
            visual = GetComponent<PlayerVisual>();
            target = GetComponentInParent<ImmuneTarget>();
            docker = GetComponentInParent<DockingController>();
        }

        /// <summary>Pull a face at once and settle the eyes (a still: the preview, a staged picture).</summary>
        public void Show(Mood mood)
        {
            pose = FaceMath.Eyes(mood);
            look = Vector2.zero;
            changedAt = -100f;
            Wear(mood);
            foreach (Face f in faces) Apply(f, 0f);
        }

        /// <summary>Staged pictures: keep one face whatever happens, or null to let go.</summary>
        public void Hold(Mood? mood) => held = mood;

        private void LateUpdate()
        {
            float dt = Time.deltaTime, now = Time.time;
            // Pleased with itself: just out of a cell it got into, or out of something that swallowed it.
            bool inside = docker != null && docker.IsInside;
            if (wasInside && !inside) pleasedAt = now;
            wasInside = inside;
            if (target != null) pleasedAt = Mathf.Max(pleasedAt, target.LastBrokeFreeAt);

            BodyMove move = visual != null ? visual.Move : BodyMove.None;
            Mood mood = held ?? FaceMath.For(move, now - pleasedAt < PleasedFor);
            if (mood != Mood)
            {
                changedAt = now;
                Wear(mood);
            }
            pose = EyePose.Lerp(pose, FaceMath.Eyes(mood), 1f - Mathf.Exp(-26f * dt));

            if (now >= nextBlink)
            {
                if (FaceMath.Blinks(mood) && held == null) blinkAt = now;
                // Now and then, two in a row.
                nextBlink = now + (Random.value < 0.18f ? 0.28f : Random.Range(2.2f, 5.5f));
            }
            foreach (Face f in faces)
            {
                if (f.model == null || !f.model.activeInHierarchy) continue;
                look = Vector2.Lerp(look, WhereToLook(f, move, now), 1f - Mathf.Exp(-12f * dt));
                Apply(f, FaceMath.Blink(now - blinkAt));
                if (move == BodyMove.Eat) Munch(f, now);
            }
        }

        /// <summary>At the receptor you're docking with, the way you're attacking, the nearest threat, or just about.</summary>
        private Vector2 WhereToLook(Face f, BodyMove move, float now)
        {
            Transform head = f.model.transform;
            if (move == BodyMove.Dock && docker.Cell != null) return Towards(head, docker.Cell.Receptor.position);
            if (move is BodyMove.WindUp or BodyMove.Lunge or BodyMove.Lash or BodyMove.Dash) return new Vector2(0f, 0.15f);
            if (target != null)
            {
                ImmuneAgent threat = null;
                float best = LookRange;
                foreach (ImmuneAgent a in ImmuneAgent.All)
                {
                    if (a == null || !a.CanBeHit) continue;
                    float d = Vector3.Distance(a.transform.position, target.transform.position) - a.BodyRadius;
                    if (d > LookRange) continue;
                    // One that's after you matters more than a nearer one that isn't.
                    if (!a.IsAfterYou) d += LookRange * 0.5f;
                    if (d < best) { best = d; threat = a; }
                }
                if (threat != null && !target.IsSwallowed) return Towards(head, threat.transform.position);
            }
            if (now >= nextGlance)
            {
                nextGlance = now + Random.Range(1.2f, 3.4f);
                glance = Random.value < 0.45f ? Vector2.zero : new Vector2(Random.Range(-0.7f, 0.7f), Random.Range(-0.35f, 0.4f));
            }
            return glance;
        }

        private static Vector2 Towards(Transform head, Vector3 at) => FaceMath.Look(head.InverseTransformDirection(at - head.position));

        /// <summary>Swap the mouth, and the eyes for the squeezed-shut ones.</summary>
        private void Wear(Mood mood)
        {
            Mood = mood;
            string mouth = FaceMath.Mouth(mood);
            bool hurt = mood == Mood.Hurt;
            foreach (Face f in faces)
            {
                foreach (GameObject m in f.mouths)
                {
                    string part = m.name.Substring(3);
                    m.SetActive(part == mouth || (mood == Mood.Grin && part == "MouthGrinTongue"));
                }
                foreach (GameObject s in f.shut) s.SetActive(hurt);
                foreach (Eye e in f.eyes) e.ball.gameObject.SetActive(!hurt);
                if (f.shell != null && Application.isPlaying)
                {
                    // Slick coat and Faint tint the shell: the lids are the same skin.
                    tint ??= new MaterialPropertyBlock();
                    f.shell.GetPropertyBlock(tint);
                    foreach (Eye e in f.eyes) e.lidSkin.SetPropertyBlock(tint);
                }
            }
        }

        private void Apply(Face f, float blink)
        {
            // A new mouth pops in rather than blinking on.
            float pop = Application.isPlaying ? Mathf.Lerp(0.55f, 1f, Mathf.SmoothStep(0f, 1f, (Time.time - changedAt) / 0.12f)) : 1f;
            for (int i = 0; i < f.mouths.Length; i++) f.mouths[i].transform.localScale = f.mouthScale[i] * pop;

            bool hurt = Mood == Mood.Hurt;
            LidsShut = hurt ? 1f : Mathf.Max(pose.Lid, blink);
            bool lids = !hurt && LidsShut > 0.02f;
            foreach (Eye e in f.eyes)
            {
                e.ball.localScale = e.ballScale * pose.Eye;
                e.pupil.localPosition = FaceMath.PupilAt(e.pupilRest, e.radii, look);
                e.pupil.localScale = Vector3.Scale(e.pupilScale, new Vector3(pose.Pupil, pose.Pupil, 1f));
                // The shine rides along, a little less, as a reflection does.
                Vector3 slid = e.pupil.localPosition - e.pupilRest;
                e.shine.localPosition = e.shineRest + new Vector3(slid.x * 0.8f, slid.y * 0.8f, slid.z);
                if (e.lidHolder.gameObject.activeSelf != lids) e.lidHolder.gameObject.SetActive(lids);
                if (!lids) continue;
                e.lidHolder.localRotation = Quaternion.Euler(0f, 0f, pose.Slope * e.side);
                e.lidHolder.localScale = e.lidSize * pose.Eye;
                e.lid.localRotation = Quaternion.Euler(FaceMath.LidAngle(LidsShut), 0f, 0f);
            }
        }

        private static void Munch(Face f, float now)
        {
            float open = 0.45f + 0.6f * Mathf.Abs(Mathf.Sin(now * 5.5f));
            for (int i = 0; i < f.mouths.Length; i++) f.mouths[i].transform.localScale = Vector3.Scale(f.mouthScale[i], new Vector3(1f, open, 1f));
        }
    }
}
