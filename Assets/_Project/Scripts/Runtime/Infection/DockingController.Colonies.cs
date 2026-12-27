using Lysogenic.Audio;
using Lysogenic.Progression;
using Lysogenic.World;
using UnityEngine;

namespace Lysogenic.Infection
{
    /// <summary>
    /// The bacterium's side of E (GDD 3.3, decided 2026-12-10): it never docks with cells. Crawling on a wall, it holds
    /// E for <see cref="Colony.PlantSeconds"/> seconds to plant a colony there (held still, and a hit, a swallow or letting
    /// go loses the progress), at least <see cref="Colony.MinSpacing"/> m from another. Near a colony, E slips into it:
    /// hidden, plates regrowing slowly, mutations open (G), and it becomes the place you come back when popped.
    /// <para>
    /// The lungs (18.3, decided 2026-12-10): planting fills 1.5 times as fast while the walls' rings are open (the
    /// breath in). On a golden patch it works like a jackpot cell's lock: it only takes on breaths in, a ring a held
    /// breath in, three in a row, and nothing notices you meanwhile; the colony starts full-grown and pays a jackpot.
    /// </para>
    /// </summary>
    public sealed partial class DockingController
    {
        [Header("Colonies (the bacterium)")]
        [SerializeField] private Material colonyMaterial;
        [Tooltip("Seconds to slip into a colony.")]
        [SerializeField] private float colonyEntryTime = 0.35f;

        private Movement.CrawlController crawler;
        private Colony colony;
        private float colonyT;
        private bool planting;
        private float plantT, plantStartedAt;
        private Vector3 plantPoint, plantNormal;
        /// <summary>The colony's way out and outward direction, kept in case it's scraped away with you inside.</summary>
        private Vector3 colonyExit, colonyOut;
        private GoldenPatch patch;
        private JackpotLock patchLock;

        /// <summary>The colony you're slipping into or resting in, or null.</summary>
        public Colony InColony => colony;
        public bool IsInColony => !ReferenceEquals(colony, null);
        /// <summary>All the way inside a colony (not still slipping in).</summary>
        public bool IsInColonyInside => colony != null && colonyT >= 1f;
        /// <summary>The nearest colony in reach while you're free, for prompts.</summary>
        public Colony ColonyCandidate { get; private set; }
        /// <summary>Crawling on a wall where a colony can go (nothing else nearer to use E on).</summary>
        public bool CanPlantHere { get; private set; }
        public bool IsPlanting => planting;
        /// <summary>0..1 through planting.</summary>
        public float PlantProgress => patchLock != null ? patchLock.Progress : plantT;
        /// <summary>Planting on a golden patch (18.3): rings, not a bar.</summary>
        public bool IsGoldenPlanting => planting && patchLock != null;
        public GoldenPatch PlantingPatch => planting ? patch : null;
        public int PlantRingsLit => patchLock?.Lit ?? 0;
        public bool PlantRingsWentOut => patchLock != null && patchLock.JustReset;
        /// <summary>Planting while the lungs' walls are open (the breath in): faster.</summary>
        public bool PlantOpenWide { get; private set; }
        /// <summary>Tests and dev tools: planting carries on as if Dock were held.</summary>
        public bool KeepPlanting { get; set; }
        /// <summary>You slipped all the way into a colony.</summary>
        public event System.Action<Colony> EnteredColony;

        public void ConfigureColonies(Material look) => colonyMaterial = look;
        /// <summary>What colonies are made of (the game session grows saved ones back with it).</summary>
        public Material ColonyMaterial => colonyMaterial;

        /// <summary>E while in a colony (leave once inside) or planting (nothing). False if neither, to carry on.</summary>
        private bool HandleColonyPress(out bool used)
        {
            used = true;
            if (planting) return true;
            if (colony != null)
            {
                if (colonyT >= 1f) LeaveColony();
                return true;
            }
            used = false;
            return false;
        }

        /// <summary>E as the bacterium, with no chest or resting cell nearer: a colony to rest in, or a wall to plant on.</summary>
        private bool PressAsBacterium()
        {
            if (ColonyCandidate != null)
            {
                BeginColonyRest(ColonyCandidate);
                return true;
            }
            if (!CanPlantHere) return false;
            BeginPlant(plantPoint, plantNormal);
            return true;
        }

        /// <summary>What E does near here as the bacterium, and its prompt (replacing any cell's).</summary>
        private void BacteriumCandidates()
        {
            // Cells don't count for it, so look again without them: the nearest of a chest, a resting cell or a colony.
            Candidate = null;
            CanPlantHere = false;
            RestingCandidate = RestingCell.Nearest(transform.position, reach, out float restDistance);
            ChestCandidate = FoodChest.Nearest(transform.position, reach, out float chestDistance);
            ColonyCandidate = Colony.Nearest(transform.position, reach, out float colonyDistance);
            float nearest = Mathf.Min(restDistance, Mathf.Min(chestDistance, colonyDistance));
            if (ChestCandidate != null && chestDistance > nearest) ChestCandidate = null;
            if (RestingCandidate != null && (restDistance > nearest || ChestCandidate != null)) RestingCandidate = null;
            if (ColonyCandidate != null && (ChestCandidate != null || RestingCandidate != null)) ColonyCandidate = null;
            if (ChestCandidate != null)
            {
                Prompt = $"Hold {{Dock}}: absorb the {ChestCandidate.DisplayName.ToLowerInvariant()}: {ChestCandidate.Effect}. You can't move while you do.";
                return;
            }
            if (RestingCandidate != null)
            {
                Prompt = RestPrompt(RestingCandidate);
                return;
            }
            if (ColonyCandidate != null)
            {
                Prompt = "{Dock} slip into your colony: hide, regrow plates and mutate ({Mutate})";
                return;
            }

            HostCell near = HostCell.Nearest(transform.position, reach);
            if (crawler == null || !crawler.IsCrawling)
            {
                Prompt = near != null ? "Bacteria don't get inside cells. Crawl onto a wall and hold {Dock} to plant a colony." : "";
                return;
            }
            plantNormal = crawler.SurfaceNormal;
            float radius = target != null ? target.Radius : 0.45f;
            plantPoint = transform.position - plantNormal * radius;
            // A golden patch here (18.3): plant on it.
            GoldenPatch gold = GoldenPatch.At(plantPoint);
            if (gold != null && Colony.RoomFor(gold.Point, out _))
            {
                plantPoint = gold.Point;
                plantNormal = gold.Normal;
                CanPlantHere = true;
                Prompt = "Hold {Dock} on the <b>golden patch</b>: it only takes on breaths in. Hold on through three breaths in a row.";
                return;
            }
            if (!Colony.RoomFor(plantPoint, out Colony tooClose))
            {
                float d = Vector3.Distance(tooClose.transform.position, plantPoint);
                Prompt = $"Too close to your colony ({d:0} m). Colonies need {Colony.MinSpacing:0} m between them.";
                return;
            }
            if (GutCrowd.At(plantPoint, GutCrowd.Side.Locals) != null)
            {
                Prompt = "The Locals leave no room here. Bring a phage to clear them, then plant.";
                return;
            }
            CanPlantHere = true;
            Prompt = "Hold {Dock}: plant a colony here: a safe room to hide, heal and mutate in. You can't move while you do.";
        }

        /// <summary>Runs the colony states. True if one is going (the rest of Update is skipped).</summary>
        private bool ColonyUpdate(float dt)
        {
            if (!ReferenceEquals(colony, null) && (colony == null || !colony.isActiveAndEnabled)) { LoseColony(); return false; }
            if (colony != null)
            {
                ClearCandidates();
                colonyExit = colony.ExitPoint;
                colonyOut = colony.Normal;
                if (colonyT < 1f)
                {
                    colonyT = Mathf.Min(1f, colonyT + dt / colonyEntryTime);
                    carrier.position = Vector3.Lerp(colony.Door, colony.Inside, Mathf.SmoothStep(0f, 1f, colonyT));
                    if (colonyT >= 1f)
                    {
                        Colony.Last = colony;
                        EnteredColony?.Invoke(colony);
                    }
                    return true;
                }
                carrier.position = colony.Inside;
                return true;
            }
            if (planting)
            {
                ClearCandidates();
                Plant(dt);
                return true;
            }
            ColonyCandidate = null;
            CanPlantHere = false;
            return false;
        }

        private void ClearCandidates()
        {
            Candidate = null;
            RestingCandidate = null;
            ChestCandidate = null;
            ColonyCandidate = null;
            CanPlantHere = false;
            Prompt = "";
            AimedSleeping = null;
            WakeAllProgress = 0f;
        }

        private void BeginPlant(Vector3 point, Vector3 normal)
        {
            planting = true;
            plantT = 0f;
            plantStartedAt = Time.time;
            plantPoint = point;
            plantNormal = normal;
            carrier.position = transform.position;
            Facing = -normal;
            swimmer.HoldAt(carrier);
            patch = GoldenPatch.At(point);
            patchLock = patch != null ? new JackpotLock() : null;
            if (patch != null)
            {
                plantPoint = patch.Point;
                plantNormal = patch.Normal;
                if (target != null) target.Unnoticed = true;
            }
            Sound.Play(Sfx.Fit, 0.4f);
        }

        /// <summary>The walls here breathe (the lungs) and are open now (the breath in).</summary>
        private bool WallsOpen()
        {
            Zone z = Zone.At(plantPoint);
            return z != null && z.Breathes && InhaleMath.IsOpen(InhaleMath.CurrentOpenness());
        }

        /// <summary>Held to the wall while the colony grows: a hit, a swallow or letting go of E loses it.</summary>
        private void Plant(float dt)
        {
            bool held = swimmer.HeldBy == carrier;
            if (!held || (target != null && (target.LastStruckAt >= plantStartedAt || target.IsSwallowed)) || !PlayerSpecies.BuildsColonies)
            {
                StopPlanting(Vector3.zero, release: held);
                return;
            }
            if (!KeepPlanting && !dockKey.IsPressed())
            {
                StopPlanting(plantNormal * 1f);
                return;
            }
            PlantOpenWide = WallsOpen();
            if (patchLock != null)
            {
                // A golden patch: a ring a held breath in, three in a row.
                DockOutcome o = patchLock.Step(dt, PlantOpenWide, true);
                patch.RingsLit = patchLock.Lit;
                patch.RingProgress = patchLock.RingProgress;
                if (o != DockOutcome.Entered) return;
            }
            else
            {
                plantT = Mathf.Min(1f, plantT + dt / Colony.PlantSeconds * InhaleMath.LockRate(PlantOpenWide));
                if (plantT < 1f) return;
            }

            GoldenPatch gold = patch;
            ClearPatch();
            planting = false;
            plantT = 0f;
            Colony c = gold != null
                ? Colony.Create(plantPoint, plantNormal, colonyMaterial, Colony.Origin.Planted, null, ColonyMath.Mat, 0f, golden: true)
                : Colony.Create(plantPoint, plantNormal, colonyMaterial, Colony.Origin.Planted, null, GutCrowd.HasGene ? ColonyMath.Mound : ColonyMath.Seedling);
            if (gold == null) GutCrowd.UseGene();
            if (gold != null) gold.Use();
            swimmer.ReleaseHold(plantNormal * 1.2f);
            Sound.Play(Sfx.Enter, 0.6f);
            PlantedColony?.Invoke(c);
        }

        /// <summary>You planted a colony.</summary>
        public event System.Action<Colony> PlantedColony;

        private void StopPlanting(Vector3 push, bool release = true)
        {
            ClearPatch();
            planting = false;
            plantT = 0f;
            if (release) swimmer.ReleaseHold(push);
        }


        private void ClearPatch()
        {
            if (patch != null)
            {
                patch.RingsLit = 0;
                patch.RingProgress = 0f;
            }
            patch = null;
            patchLock = null;
            PlantOpenWide = false;
            if (target != null) target.Unnoticed = false;
        }

        /// <summary>Tests and dev tools: start holding E on a wall here (needs <see cref="KeepPlanting"/> to finish).</summary>
        public bool StartPlanting(Vector3 point, Vector3 normal)
        {
            if (IsBusy || !PlayerSpecies.BuildsColonies || !Colony.RoomFor(point, out _)) return false;
            BeginPlant(point, normal);
            return true;
        }

        /// <summary>Tests and dev tools: slip into <paramref name="c"/> as if E were pressed beside it.</summary>
        public bool EnterColony(Colony c)
        {
            if (c == null || IsBusy) return false;
            BeginColonyRest(c);
            return true;
        }

        private void BeginColonyRest(Colony c)
        {
            colony = c;
            colonyT = 0f;
            ClearCandidates();
            carrier.position = c.Door;
            Facing = -c.Normal;
            swimmer.HoldAt(carrier);
            Sound.Play(Sfx.Enter, 0.5f);
        }

        /// <summary>Back out of the colony onto open water.</summary>
        public void LeaveColony()
        {
            if (colony == null) return;
            Vector3 exit = colony.ExitPoint;
            Vector3 push = colony.Normal * 1.5f;
            colony = null;
            colonyT = 0f;
            swimmer.ReleaseHold(push, exit);
        }

        /// <summary>The colony you were in was scraped away or eaten: you're out on the open water at its door.</summary>
        private void LoseColony()
        {
            colony = null;
            colonyT = 0f;
            swimmer.ReleaseHold(colonyOut * 1.5f, colonyExit);
        }

        /// <summary>Drop out of a colony or planting at once (teleports, unloading).</summary>
        private void EndColony()
        {
            if (planting) StopPlanting(Vector3.zero);
            if (ReferenceEquals(colony, null)) return;
            colony = null;
            colonyT = 0f;
            swimmer.ReleaseHold(Vector3.zero);
        }
    }
}
