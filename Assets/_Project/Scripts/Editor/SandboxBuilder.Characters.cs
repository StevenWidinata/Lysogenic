using System.Collections.Generic;
using Lysogenic.Infection;
using Lysogenic.Movement;
using Lysogenic.Progression;
using Lysogenic.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lysogenic.EditorTools
{
    /// <summary>
    /// Phase 19.4a: the three playable species as models made in Blender (docs/art/characters.blend), in place of the
    /// grey-box sphere. The virus is the mint mascot from the concept sheet: a faceted capsid head with a face, a
    /// striped collar, a spike stalk on top and four legs with gold feet. The shape-shifter (a faceted apricot bean in
    /// a coat of stubby nubs) and the bacterium (a blue-green rod with a gold flagellum motor and a tuft of pili) are
    /// its siblings: the same eyes, mouth and blush. Materials never come from the model files; they're set here by
    /// part name.
    /// </summary>
    public static partial class SandboxBuilder
    {
        private const string CharactersDir = "Assets/_Project/Art/Characters";

        // Where the virus's head sits and how big it is next to the old 0.9 m ball, for the mutation parts' layout.
        private static readonly Vector3 VirusHeadCentre = new(0f, 0.12f, 0f);
        private const float VirusHeadReach = 0.76f;
        // The legs' hips sit round the gold band under the collar; each leg reaches 0.38 m along its hip's +Z.
        private const float HipHeight = -0.33f, HipSide = 0.055f, HipFront = 0.045f, LegLength = 0.38f;
        // The shape-shifter's bean (its nubs are spread over this) and where the bacterium's flagellum starts.
        private static readonly Vector3 ShifterSize = new(0.8f, 0.76f, 1.1f);
        private static readonly Vector3 ShifterCentre = new(0f, 0.05f, 0f);
        private const float FlagellumStart = -0.7f;

        /// <summary>The characters' own colours (GDD 8: the mascot's mint family, gold, plum ink, the spike colours).</summary>
        private sealed class CharacterLook
        {
            public Material Mint, MintTrim, MintDark, Gold, EyeWhite, Shine, Ink, Blush;
            public Material Apricot, ApricotDark, Teal, TealDark;
            public Material Wedge, Block, Star;
            // The immune characters' extras (19.4b): the T cell's receptors and the dust keeper's dust.
            public Material Receptor, Dust;
            // The mutation parts' own colours (20.2): camouflage blotches, Slick coat's drips, Fast growth's buds.
            public Material Camo, Drop, Bud;
        }

        private static CharacterLook GetCharacterLook(Palette pal)
        {
            return new CharacterLook
            {
                Mint = pal.Player,
                MintTrim = GetMaterial("Character_Mint", ZoneLook.Hex(0x3FE0B5), 0.75f),
                MintDark = GetMaterial("Character_MintDark", ZoneLook.Hex(0x1FAE8A), 0.6f),
                Gold = GetMaterial("Character_Gold", ZoneLook.Hex(0xFFD23F), 0.7f),
                EyeWhite = GetMaterial("Character_EyeWhite", ZoneLook.Hex(0xFFFAF7), 0.85f),
                Shine = GetMaterial("Character_Shine", Color.white, 0.9f, "Universal Render Pipeline/Unlit"),
                Ink = GetMaterial("Character_Ink", Ink, 0.8f),
                Blush = GetMaterial("Character_Blush", ZoneLook.Hex(0xFF8A7A), 0.3f),
                Apricot = GetMaterial("Greybox_ShapeShifter", ZoneLook.Hex(0xFFB27A), 0.6f),
                ApricotDark = GetMaterial("Character_ApricotDark", ZoneLook.Hex(0xE8663D), 0.6f),
                Teal = GetMaterial("Greybox_Bacterium", ZoneLook.Hex(0x3D999E), 0.6f),
                TealDark = GetMaterial("Character_TealDark", ZoneLook.Hex(0x256D73), 0.6f),
                Wedge = GetMaterial("Character_SpikeWedge", ZoneLook.Hex(0xFF6B5B), 0.6f),
                Block = GetMaterial("Character_SpikeBlock", ZoneLook.Hex(0x8B6CFF), 0.6f),
                Star = GetMaterial("Character_SpikeStar", ZoneLook.Hex(0xFFD23F), 0.6f),
                Receptor = GetMaterial("Character_Receptor", ZoneLook.Hex(0x4A6FB5), 0.6f),
                Dust = GetMaterial("Character_Dust", ZoneLook.Hex(0x6B5B4E), 0.2f),
                Camo = GetMaterial("Character_Camo", ZoneLook.Hex(0xB3707F), 0.35f),
                Drop = GetMaterial("Character_Drop", ZoneLook.Hex(0xDDF3FF), 0.95f),
                Bud = GetMaterial("Character_Bud", ZoneLook.Hex(0x6CC9BA), 0.6f),
            };
        }

        /// <summary>A part's material, from its name in the model (prefix dropped: VR_, SS_, BA_, and MA_, NE_, TC_, DK_ for the immune cells).</summary>
        private static Material CharacterMaterial(string partName, CharacterLook look)
        {
            if (MutationLook.ModelPartId(partName) != null) return MutationPartMaterial(partName.Split('_')[3], look);
            string n = partName.Length > 3 && partName[2] == '_' ? partName.Substring(3) : partName;
            string species = partName.Length > 3 ? partName.Substring(0, 2) : "";
            if (n.StartsWith("Eye")) return look.EyeWhite;
            // (The mood mouths and the squeezed-shut eyes too, 20.3b.)
            if (n == "Tongue" || n == "MouthGrinTongue") return look.Blush;
            if (n.StartsWith("Pupil") || n.StartsWith("Brow") || n.StartsWith("Mouth") || n.StartsWith("Shut")) return look.Ink;
            if (n.StartsWith("Shine")) return look.Shine;
            if (n.StartsWith("Blush")) return look.Blush;
            switch (n)
            {
                case "Head": return look.Mint;
                case "Collar": return look.MintTrim;
                case "Stripes": case "Stalk": case "Leg": return look.MintDark;
                case "Band": case "Socket": case "Foot": case "Motor": return look.Gold;
                case "Body": return species == "SS" ? look.Apricot : look.Teal;
                case "Nub": return look.ApricotDark;
                case "Hoops": case "Pili": return look.TealDark;
                case "TipWedge": return look.Wedge;
                case "TipBlock": return look.Block;
                case "TipStar": return look.Star;
                case "Receptors": return look.Receptor;
                case "Dust": return look.Dust;
            }
            return look.Mint;
        }

        /// <summary>A mutation piece's material, from the colour named in it (<c>MU_VR_quick-lock_Gold_1</c> → gold).</summary>
        private static Material MutationPartMaterial(string colour, CharacterLook look)
        {
            switch (colour)
            {
                case "Gold": case "Star": return look.Gold;
                case "MintDark": return look.MintDark;
                case "Trim": return look.MintTrim;
                case "Cream": return look.EyeWhite;
                case "Ink": return look.Ink;
                case "Violet": return look.Block;
                case "TealDark": return look.TealDark;
                case "Camo": return look.Camo;
                case "Drop": return look.Drop;
                case "Bud": return look.Bud;
            }
            throw new System.InvalidOperationException($"No mutation colour {colour}");
        }

        /// <summary>A character model, unpacked so its parts can be moved about, every part given its material.</summary>
        private static GameObject CharacterModel(string file, Transform parent, CharacterLook look, string name = null)
        {
            string path = $"{CharactersDir}/{file}.fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            if (importer == null) throw new System.InvalidOperationException($"Missing model {path}");
            if (importer.materialImportMode != ModelImporterMaterialImportMode.None)
            {
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.SaveAndReimport();
            }
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = name ?? file;
            go.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            go.transform.localScale = Vector3.one;
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                r.sharedMaterial = CharacterMaterial(r.name, look);
                // Only the bodies throw shadows; little face parts would only speckle them.
                bool shell = r.name.EndsWith("_Head") || r.name.EndsWith("_Body");
                r.shadowCastingMode = shell ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                // Mutation parts (20.2) stay hidden until a MutationLook shows the ones you've grown.
                if (MutationLook.ModelPartId(r.name) != null) r.gameObject.SetActive(false);
                // So do the mood faces (20.3b): everyone starts with the small smile.
                if (Lysogenic.Species.FaceLook.IsMoodPart(r.name)) r.gameObject.SetActive(false);
            }
            return go;
        }

        private static Mesh CharacterMesh(string file, string meshName)
        {
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath($"{CharactersDir}/{file}.fbx"))
                if (o is Mesh m && m.name == meshName) return m;
            throw new System.InvalidOperationException($"No mesh {meshName} in {file}");
        }

        private static Transform Child(GameObject root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            throw new System.InvalidOperationException($"No {name} in {root.name}");
        }

        public const string StyleCharactersScene = "Assets/_Project/Scenes/StyleFrame_Characters.unity";

        /// <summary>
        /// A posed virus for the staged scenes: the model with its legs trailing as it swims (or standing on them),
        /// turned to face <paramref name="faceToward"/> and then by <paramref name="turn"/>.
        /// </summary>
        private static GameObject DisplayVirus(Transform parent, Vector3 pos, Vector3 faceToward, Quaternion turn, float scale, Palette pal,
            bool standing = false)
        {
            CharacterLook look = GetCharacterLook(pal);
            GameObject virus = CharacterModel("CH_Virus", parent, look, "Virus");
            Place(virus, pos, faceToward, turn, scale);
            DisplaySpike(virus.transform, look, "VR_TipWedge", look.Wedge, null);
            DisplayLegs(virus.transform, look, standing);
            return virus;
        }

        /// <summary>The shape-shifter as it plays: the bean in its coat of nubs, with the virus's spike and legs.</summary>
        private static GameObject DisplayShifter(Transform parent, Vector3 pos, Vector3 faceToward, Quaternion turn, float scale, Palette pal)
        {
            CharacterLook look = GetCharacterLook(pal);
            GameObject shifter = CharacterModel("CH_ShapeShifter", parent, look, "Shape-shifter");
            Place(shifter, pos, faceToward, turn, scale);
            // The same Fibonacci coat SpeciesLook grows in play.
            Mesh nub = CharacterMesh("CH_ShifterNub", "SS_Nub");
            Vector3 half = ShifterSize * 0.5f;
            float golden = Mathf.PI * (3f - Mathf.Sqrt(5f));
            for (int i = 0, made = 0; made < 22 && i < 66; i++)
            {
                float y = 1f - 2f * (i + 0.5f) / (22 * 1.6f);
                if (y < -1f) break;
                float r = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
                var dir = new Vector3(Mathf.Cos(golden * i) * r, y, Mathf.Sin(golden * i) * r);
                if (dir.z > 0.55f || dir.y > 0.8f) continue;
                Vector3 at = Vector3.Scale(dir, half);
                Vector3 normal = new Vector3(dir.x / half.x, dir.y / half.y, dir.z / half.z).normalized;
                var piece = new GameObject("Nub");
                piece.transform.SetParent(shifter.transform, false);
                piece.transform.SetLocalPositionAndRotation(ShifterCentre + at - normal * 0.012f, Quaternion.FromToRotation(Vector3.up, normal));
                piece.AddComponent<MeshFilter>().sharedMesh = nub;
                piece.AddComponent<MeshRenderer>().sharedMaterial = look.ApricotDark;
                made++;
            }
            DisplaySpike(shifter.transform, look, "VR_TipBlock", look.Block, CharacterModel("CH_Virus", null, look));
            DisplayLegs(shifter.transform, look, true);
            return shifter;
        }

        /// <summary>The bacterium: its rod and a flagellum waving out behind it.</summary>
        private static GameObject DisplayBacterium(Transform parent, Vector3 pos, Vector3 faceToward, Quaternion turn, float scale, Palette pal)
        {
            CharacterLook look = GetCharacterLook(pal);
            GameObject rod = CharacterModel("CH_Bacterium", parent, look, "Bacterium");
            Place(rod, pos, faceToward, turn, scale);
            Transform joint = rod.transform;
            const float length = 0.26f;
            for (int i = 0; i < 4; i++)
            {
                var next = new GameObject($"Joint {i + 1}").transform;
                next.SetParent(joint, false);
                next.SetLocalPositionAndRotation(i == 0 ? new Vector3(0f, 0f, FlagellumStart) : new Vector3(0f, 0f, -length),
                    Quaternion.Euler(0f, Mathf.Sin(i * 1.3f) * 24f, 0f));
                float thick = Mathf.Lerp(0.07f, 0.035f, i / 3f);
                GameObject seg = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Object.DestroyImmediate(seg.GetComponent<Collider>());
                seg.name = "Flagellum";
                seg.transform.SetParent(next, false);
                seg.transform.SetLocalPositionAndRotation(new Vector3(0f, 0f, -length * 0.5f), Quaternion.Euler(90f, 0f, 0f));
                seg.transform.localScale = new Vector3(thick, length * 0.5f, thick);
                seg.GetComponent<Renderer>().sharedMaterial = look.TealDark;
                joint = next;
            }
            return rod;
        }

        private static void Place(GameObject go, Vector3 pos, Vector3 faceToward, Quaternion turn, float scale)
        {
            go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(faceToward - pos, Vector3.up) * turn);
            go.transform.localScale = Vector3.one * scale;
        }

        /// <summary>The stalk and a tip. <paramref name="stalkSource"/> lends its stalk and socket (the virus model already has its own).</summary>
        private static void DisplaySpike(Transform body, CharacterLook look, string tipMesh, Material tipMaterial, GameObject stalkSource)
        {
            if (stalkSource != null)
            {
                foreach (string part in new[] { "VR_Stalk", "VR_Socket" })
                    Child(stalkSource, part).SetParent(body, false);
                Object.DestroyImmediate(stalkSource);
            }
            var tip = new GameObject("Spike Tip");
            tip.transform.SetParent(body, false);
            tip.transform.localPosition = new Vector3(0f, 0.69f, 0f);
            tip.AddComponent<MeshFilter>().sharedMesh = CharacterMesh("CH_SpikeTips", tipMesh);
            tip.AddComponent<MeshRenderer>().sharedMaterial = tipMaterial;
        }

        /// <summary>Four legs: trailing as it swims, or standing as it crawls (PlayerVisual's crawl stance).</summary>
        private static void DisplayLegs(Transform body, CharacterLook look, bool standing)
        {
            for (int i = 0; i < 4; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                bool front = i < 2;
                var hip = new GameObject($"Leg {i + 1}").transform;
                hip.SetParent(body, false);
                Quaternion pose = standing
                    ? Quaternion.AngleAxis(side * (front ? CrawlSplayFront : CrawlSplayBack), Vector3.forward) * Quaternion.Euler(front ? CrawlPitchFront : CrawlPitchBack, 0f, 0f)
                    : Quaternion.Euler(front ? 140f : 158f, side * (front ? 24f : 12f), 0f);
                hip.SetLocalPositionAndRotation(new Vector3(side * HipSide, HipHeight, front ? HipFront : -HipFront), pose);
                CharacterModel("CH_VirusLeg", hip, look, "Leg Model");
            }
        }

        // The crawl stance PlayerVisual uses for these legs: front pair forward and out, back pair back and down.
        private const float CrawlPitchFront = 62f, CrawlPitchBack = 112f, CrawlSplayFront = 55f, CrawlSplayBack = 32f;

        /// <summary>
        /// Phase 19.4a: the three species side by side in a pocket of air sac, lit as the lungs, so they can be judged
        /// together. Not part of the game build.
        /// </summary>
        private static void BuildCharactersFrame()
        {
            Palette pal = LoadPalette();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupAtmosphere();
            BuildBodyRhythm();
            AddZoneLook(LungsLook);

            var root = new GameObject("Style Frame: Characters").transform;
            Material sacMat = GetMaterial("Greybox_AirSacs", Color.white, 0.6f);
            Material alveoli = GetMaterial("Tissue_Alveoli", Color.white, 0.65f);
            const float radius = 7f;
            JunctionChamber chamber = Junction("Pocket", root, Vector3.zero, radius, sacMat);
            float floor = -radius + 0.45f;

            // Standing on the floor of the pocket, facing a camera in front of them.
            Vector3 eye = new Vector3(0f, floor + 1.1f, 4.4f);
            Vector3 virus = new Vector3(0f, floor + 0.62f, 0.2f);
            Vector3 shifter = new Vector3(-1.55f, floor + 0.62f, -0.2f);
            Vector3 rod = new Vector3(1.6f, floor + 0.45f, -0.2f);
            DisplayVirus(root, virus, eye, Quaternion.Euler(0f, -8f, 0f), 1f, pal, standing: true);
            DisplayShifter(root, shifter, eye, Quaternion.Euler(0f, 22f, 0f), 1f, pal);
            DisplayBacterium(root, rod, eye, Quaternion.Euler(0f, -38f, 0f), 1f, pal);

            var dressing = new GameObject("Dressing").transform;
            dressing.SetParent(root, false);
            DressChamber(chamber, dressing, alveoli, new List<Vector3> { virus, shifter, rod, eye }, new System.Random(1941), 26, null);

            ShotMarker("Line-up", root, eye, new Vector3(0f, floor + 0.55f, -0.1f));
            ShotMarker("Virus", root, virus + new Vector3(0.35f, 0.25f, 1.7f), virus + Vector3.up * 0.05f);
            ShotMarker("Shape-shifter", root, shifter + new Vector3(0.6f, 0.4f, 1.8f), shifter);
            ShotMarker("Bacterium", root, rod + new Vector3(-0.7f, 0.4f, 1.9f), rod);

            EditorSceneManager.SaveScene(scene, StyleCharactersScene);
            Debug.Log("[Lysogenic] Style frame scene rebuilt: characters.");
        }

        /// <summary>
        /// The player's visual: the three species' models (one shown at a time), the legs, the spike, and the looks
        /// that drive them. Also gives the swarm its mini-virus copy model.
        /// </summary>
        private static void BuildPlayerVisual(PlayerRig rig, Transform visual, Palette pal, Material slimeLook)
        {
            CharacterLook look = GetCharacterLook(pal);

            GameObject virus = CharacterModel("CH_Virus", visual, look, "Virus");
            GameObject shifter = CharacterModel("CH_ShapeShifter", visual, look, "Shape-shifter");
            GameObject bacterium = CharacterModel("CH_Bacterium", visual, look, "Bacterium");

            // The spike stalk is worn by both viruses: take it off the virus model so it stays when the head swaps.
            var spike = new GameObject("Spike").transform;
            spike.SetParent(visual, false);
            Child(virus, "VR_Stalk").SetParent(spike, true);
            Child(virus, "VR_Socket").SetParent(spike, true);
            // Quick lock's clamp sits on the stalk, so it goes where the spike goes (off for the bacterium).
            foreach (Transform t in virus.GetComponentsInChildren<Transform>(true))
                if (MutationLook.ModelPartId(t.name) == MutationTree.QuickLock) t.SetParent(spike, true);

            // The spike's shape sits on top of the stalk: a coral wedge, a violet block or a gold star.
            var tip = new GameObject("Spike Tip");
            tip.transform.SetParent(spike, false);
            tip.transform.localPosition = new Vector3(0f, 0.69f, 0f);
            var tipFilter = tip.AddComponent<MeshFilter>();
            tipFilter.sharedMesh = CharacterMesh("CH_SpikeTips", "VR_TipWedge");
            var tipRenderer = tip.AddComponent<MeshRenderer>();
            tipRenderer.sharedMaterial = look.Wedge;
            tipRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var spikeLook = visual.gameObject.AddComponent<SpikeLook>();
            spikeLook.Configure(rig.Docker, tipFilter, CharacterMesh("CH_SpikeTips", "VR_TipWedge"),
                CharacterMesh("CH_SpikeTips", "VR_TipBlock"), CharacterMesh("CH_SpikeTips", "VR_TipStar"));
            spikeLook.Colour(look.Wedge, look.Block, look.Star);

            // Four legs round the gold band. Each hip swings its leg (PlayerVisual); the Fiber is what Strong tail
            // grows, set half way along the leg (along its own Y, like the old capsule) so Sure grip's pads land on the feet.
            var legs = new Transform[4];
            var fibers = new Transform[4];
            Vector3[] hips =
            {
                new(HipSide, HipHeight, HipFront), new(-HipSide, HipHeight, HipFront),
                new(HipSide, HipHeight, -HipFront), new(-HipSide, HipHeight, -HipFront),
            };
            for (int i = 0; i < 4; i++)
            {
                var hip = new GameObject($"Leg {i + 1}").transform;
                hip.SetParent(visual, false);
                hip.localPosition = hips[i];
                var fiber = new GameObject("Fiber").transform;
                fiber.SetParent(hip, false);
                fiber.SetLocalPositionAndRotation(new Vector3(0f, 0f, LegLength * 0.5f), Quaternion.Euler(90f, 0f, 0f));
                GameObject leg = CharacterModel("CH_VirusLeg", fiber, look, "Leg Model");
                leg.transform.SetLocalPositionAndRotation(new Vector3(0f, -LegLength * 0.5f, 0f), Quaternion.Euler(-90f, 0f, 0f));
                legs[i] = hip;
                fibers[i] = fiber;
            }
            visual.gameObject.AddComponent<PlayerVisual>().Configure(rig.Swim, rig.Crawl, legs);

            // Every mutation you grow shows on the body (Phase 13.2), laid out on the head.
            Renderer virusShell = Child(virus, "VR_Head").GetComponent<Renderer>();
            var mutations = visual.gameObject.AddComponent<MutationLook>();
            mutations.PlaceOn(VirusHeadCentre, VirusHeadReach);
            mutations.Configure(virusShell, fibers, look.MintDark, look.Gold, GetPolygonMesh(4), GetPolygonMesh(5));

            var virusOnly = new List<GameObject> { spike.gameObject };
            foreach (Transform leg in legs) virusOnly.Add(leg.gameObject);
            var species = visual.gameObject.AddComponent<Lysogenic.Species.SpeciesLook>();
            species.Configure(virusShell, look.Mint, look.Apricot, look.Teal, new Transform[0], virusOnly.ToArray(),
                look.ApricotDark, look.Gold, slimeLook);
            species.UseModels(virus, shifter, bacterium,
                new[] { virusShell, Child(shifter, "SS_Body").GetComponent<Renderer>(), Child(bacterium, "BA_Body").GetComponent<Renderer>() },
                CharacterMesh("CH_ShifterNub", "SS_Nub"), ShifterSize, ShifterCentre, FlagellumStart, look.TealDark);
            // Phase 20.3b: blinks, mood faces and eyes that look around, on all three.
            visual.gameObject.AddComponent<Lysogenic.Species.FaceLook>().Configure(new[] { virus, shifter, bacterium },
                new[] { virusShell, Child(shifter, "SS_Body").GetComponent<Renderer>(), Child(bacterium, "BA_Body").GetComponent<Renderer>() },
                CharacterMesh("CH_FaceParts", "FA_Lid"), CharacterMesh("CH_FaceParts", "FA_LidEdge"), look.Ink);
            shifter.SetActive(false);
            bacterium.SetActive(false);

            // Swarm copies are mini viruses: a full-size model kept hidden under the player, cloned small.
            GameObject copy = CharacterModel("CH_Virus", rig.Player.transform, look, "Swarm Copy Model");
            copy.SetActive(false);
            rig.Swarm.ConfigureModel(copy, "VR_Head");
        }
    }
}
