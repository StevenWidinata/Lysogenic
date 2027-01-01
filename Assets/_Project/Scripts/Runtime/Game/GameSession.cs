using System;
using System.Collections;
using Lysogenic.Core;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Movement;
using Lysogenic.Progression;
using Lysogenic.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lysogenic.Game
{
    /// <summary>
    /// Holds the game together between zones. Lives in the persistent Game scene with the player, camera and HUD;
    /// zones are separate scenes loaded on top, one at a time. Starts a new game or continues the save, takes you
    /// through gates (fade out, swap zones, fade in), autosaves on leaving a zone and on slipping into a cell,
    /// and restarts an organ with the body clock rolled back to when you entered it.
    /// </summary>
    public sealed class GameSession : MonoBehaviour
    {
        public enum Mode { Title, Loading, Playing }

        public static GameSession Current { get; private set; }

        [SerializeField] private string firstZone = "Zone_Bloodstream";
        [SerializeField] private string firstEntrance = "start";
        [SerializeField] private float fadeTime = 0.35f;
        [Header("Player")]
        [SerializeField] private GameObject player;
        [SerializeField] private SwimController swimmer;
        [SerializeField] private DockingController docker;
        [SerializeField] private SwarmController swarm;
        [SerializeField] private ImmuneTarget target;
        [SerializeField] private BodyClock clock;

        private GameState state;
        private string loadedZone;

        /// <summary>The title's backdrop scene (Phase 22.3), loaded behind the title and dropped when play starts.</summary>
        public const string TitleScene = "Title";
        private AsyncOperation titleLoad;
        private bool titleLoaded;

        public Mode State { get; private set; } = Mode.Title;
        /// <summary>0 clear, 1 black.</summary>
        public float Fade { get; private set; } = 1f;
        public bool HasSave => SaveStore.Exists;
        public string ZoneName => loadedZone;
        /// <summary>The zone you're in is an organ you can restart.</summary>
        public bool CanRestartOrgan => State == Mode.Playing && state != null && !string.IsNullOrEmpty(state.organEntry);
        public float LastSavedAt { get; private set; } = -100f;
        /// <summary>The save couldn't be read and a new game was started instead.</summary>
        public bool SaveWasUnreadable { get; private set; }

        public event Action<string> ZoneLoaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        public void Configure(GameObject playerObject, SwimController swim, DockingController dock, SwarmController copies,
            ImmuneTarget immuneTarget, BodyClock bodyClock, string zone, string entrance)
        {
            player = playerObject;
            swimmer = swim;
            docker = dock;
            swarm = copies;
            target = immuneTarget;
            clock = bodyClock;
            firstZone = zone;
            firstEntrance = entrance;
        }

        private void Awake()
        {
            Current = this;
            if (player != null) player.SetActive(false);
            if (clock != null) clock.enabled = false;
        }

        private void Start()
        {
            if (State == Mode.Title) StartCoroutine(ShowTitle());
        }

        /// <summary>The title, with the airway alive behind it: load the backdrop, then lift the fade.</summary>
        private IEnumerator ShowTitle()
        {
            yield return LoadTitleBackdrop();
            if (State == Mode.Title) yield return FadeTo(0f);
            // In the browser the page's loading drawing stays up until now.
            WebPage.Ready();
        }

        private IEnumerator LoadTitleBackdrop()
        {
            if (titleLoaded || titleLoad != null || !Application.CanStreamedLevelBeLoaded(TitleScene)) yield break;
            titleLoad = SceneManager.LoadSceneAsync(TitleScene, LoadSceneMode.Additive);
            yield return titleLoad;
            titleLoad = null;
            titleLoaded = true;
            // Play began while it loaded: it isn't wanted any more.
            if (State != Mode.Title) yield return UnloadTitleBackdrop();
        }

        private IEnumerator UnloadTitleBackdrop()
        {
            while (titleLoad != null) yield return null;
            if (!titleLoaded) yield break;
            titleLoaded = false;
            Scene s = SceneManager.GetSceneByName(TitleScene);
            if (s.isLoaded) yield return SceneManager.UnloadSceneAsync(s);
        }

        /// <summary>The title's backdrop is loaded. For tests.</summary>
        public bool TitleBackdropShowing => titleLoaded && State == Mode.Title;

        private void OnEnable()
        {
            if (GetComponent<Ambushes>() == null) gameObject.AddComponent<Ambushes>();
            if (GetComponent<FavourRunner>() == null) gameObject.AddComponent<FavourRunner>();
            ZoneGate.Entered += OnGate;
            ZoneGate.OrganFinished = IsOrganFinished;
            if (docker != null) docker.EnteredCell += OnEnteredCell;
            if (docker != null) docker.EnteredRestingCell += OnRested;
            if (docker != null) docker.EnteredColony += OnEnteredColony;
            Colony.Planted += OnColonyPlanted;
            Colony.Spread += OnColonySpread;
            Colony.Lost += OnColonyLost;
            HostCell.Taken += OnCellTaken;
            HostCell.BurstOpen += OnCellBurst;
            Encyclopedia.Learned += OnLearned;
            FoodChest.Absorbed += OnChestAbsorbed;
            SugarCrystal.Taken += OnSugarTaken;
            Wardrobe.Changed += OnWardrobeChanged;
            Favours.Kept += OnWardrobeChanged;
            GoldenPatch.Used += OnPatchUsed;
            GutCrowd.Turned += OnCrowdTurned;
            Experience.LevelledUp += OnLevelledUp;
            ImmuneAgent.AnyPopped += OnAgentPopped;
            SneakExp.SlippedPast += OnSlippedPast;
        }

        private void OnDisable()
        {
            ZoneGate.Entered -= OnGate;
            ZoneGate.OrganFinished = null;
            Zone.AlertGain = 1f;
            FoodChest.Worth = 1;
            if (docker != null) docker.EnteredCell -= OnEnteredCell;
            if (docker != null) docker.EnteredRestingCell -= OnRested;
            if (docker != null) docker.EnteredColony -= OnEnteredColony;
            Colony.Planted -= OnColonyPlanted;
            Colony.Spread -= OnColonySpread;
            Colony.Lost -= OnColonyLost;
            HostCell.Taken -= OnCellTaken;
            HostCell.BurstOpen -= OnCellBurst;
            Encyclopedia.Learned -= OnLearned;
            FoodChest.Absorbed -= OnChestAbsorbed;
            SugarCrystal.Taken -= OnSugarTaken;
            Wardrobe.Changed -= OnWardrobeChanged;
            Favours.Kept -= OnWardrobeChanged;
            GoldenPatch.Used -= OnPatchUsed;
            GutCrowd.Turned -= OnCrowdTurned;
            Experience.LevelledUp -= OnLevelledUp;
            ImmuneAgent.AnyPopped -= OnAgentPopped;
            SneakExp.SlippedPast -= OnSlippedPast;
            if (Current == this) Current = null;
        }

        // ---- Starting ----

        public void NewGame() => Begin(GameState.NewGame(firstZone, firstEntrance));

        public void Continue()
        {
            GameState saved = GameState.FromJson(SaveStore.Read());
            SaveWasUnreadable = saved == null;
            Begin(saved ?? GameState.NewGame(firstZone, firstEntrance));
        }

        /// <summary>
        /// New Game+ (31.5), from an ending's page or from the title: on from the ending you reached last. False if the game
        /// (the one you're in, or the saved one) hasn't got to an ending.
        /// </summary>
        public bool NextGame()
        {
            if (State == Mode.Loading) return false;
            if (State == Mode.Playing) SaveNow();
            GameState done = State == Mode.Playing ? state : GameState.FromJson(SaveStore.Read());
            if (done == null || done.LastEnding == null) return false;
            var worn = done.species == "bacterium" ? ReceptorShape.Coat : (ReceptorShape)done.spike;
            // From scratch, even when it's the zone you're in: its cells are the old body's.
            Begin(GameState.After(done, firstZone, firstEntrance, worn), reload: true);
            return true;
        }

        /// <summary>The ending the saved game reached last, or null. Reads the save: ask once, not every frame.</summary>
        public static string SavedEnding() => SaveStore.Exists ? GameState.FromJson(SaveStore.Read())?.LastEnding : null;

        /// <summary>Games finished before this one.</summary>
        public int Round => state != null ? state.round : 0;

        private void Begin(GameState s, bool reload = false)
        {
            if (State == Mode.Loading) return;
            state = s;
            // Before the zone loads: its immune cells take their strength from it as they wake.
            Core.RoundMath.Round = state.round;
            Audio.HostLines.MovedOn(state.hosts);
            StartCoroutine(EnterZone(state.zone, state.entrance, state.hasPosition, applyGlobal: true, reload: reload));
        }

        // ---- Moving between zones ----

        private void OnGate(ZoneGate gate)
        {
            if (State != Mode.Playing || !gate.IsOpen || !gate.LeadsSomewhere) return;
            Travel(gate.TargetZone, gate.TargetEntrance);
        }

        // ---- Genetic material (and a little exp for infecting) ----
        // Loud play pays more: a burst is worth twice a quiet infection. Loading a save fires none of these.

        private void OnCellTaken(HostCell cell, ReceptorShape spike)
        {
            if (State != Mode.Playing) return;
            if (cell != null && cell.IsJackpot)
            {
                // A jackpot (18.2): about five cells' worth, and its notebook page.
                Genome.Earn(JackpotMath.Material, "jackpot");
                Experience.Gain(JackpotMath.Exp, "jackpot");
                Encyclopedia.Learn(NotebookCatalog.JackpotPage);
                return;
            }
            Genome.Earn(Genome.ForInfection, "infection");
            Experience.Gain(LevelMath.ExpForInfection, "infection");
        }

        /// <summary>A colony planted pays like a cell taken (decided 2026-12-10), and is saved at once.</summary>
        private void OnColonyPlanted(Colony c)
        {
            if (State != Mode.Playing || state == null) return;
            c.Key = state.AddColony(c.gameObject.scene.name, c.transform.position, c.Normal);
            if (c.Golden)
            {
                // A golden patch (18.3): a jackpot's pay and its notebook page.
                Genome.Earn(JackpotMath.Material, "golden patch");
                Experience.Gain(JackpotMath.Exp, "golden patch");
                Encyclopedia.Learn(NotebookCatalog.JackpotPage);
            }
            else
            {
                Genome.Earn(Genome.ForInfection, "colony");
                Experience.Gain(LevelMath.ExpForInfection, "colony");
            }
            SaveNow();
        }

        /// <summary>
        /// A boss beaten (Phase 17): it stays beaten. It pays genetic material (the dust keeper 8, the
        /// Pacekeeper 10) and its notebook page on top of the exp every popped cell pays (60 for a boss). Saves.
        /// </summary>
        private void OnAgentPopped(ImmuneAgent agent)
        {
            if (state == null || State != Mode.Playing) return;
            if (agent is not Boss boss)
            {
                state.popped++;
                return;
            }
            if (state.IsBossBeaten(boss.SaveId)) return;
            state.BeatBoss(boss.SaveId);
            Genome.Earn(boss.RewardMaterial, boss.Name);
            Encyclopedia.Learn(boss.NotebookPage);
            SaveNow();
        }

        /// <summary>Slipped past one unseen: that's playing quiet (31.3). Saved with the next save.</summary>
        private void OnSlippedPast(ImmuneAgent agent, int exp)
        {
            if (state != null && State == Mode.Playing && agent is not Boss) state.slippedPast++;
        }

        /// <summary>Loud or quiet so far (31.3). Counts the zone you're in as it is now.</summary>
        public PlayStyle Style
        {
            get
            {
                if (state == null) return default;
                if (State == Mode.Playing) CaptureCells();
                return state.Style;
            }
        }

        public bool IsBossBeaten(string id) => state != null && state.IsBossBeaten(id);

        /// <summary>A new species to play: its notebook page fills in (with its card).</summary>
        private void OnLevelledUp(int level)
        {
            if (State != Mode.Playing) return;
            foreach (string page in NotebookCatalog.UnlockedBy(level)) Encyclopedia.Learn(page);
        }

        /// <summary>A colony grew from a bud or a Bloom spore: saved, but it pays nothing (it would pay for waiting).</summary>
        private void OnColonySpread(Colony c)
        {
            if (State != Mode.Playing || state == null) return;
            c.Key = state.AddColony(c.gameObject.scene.name, c.transform.position, c.Normal);
            SaveNow();
        }

        /// <summary>A colony was scraped away or eaten: gone from the save too.</summary>
        private void OnColonyLost(Colony c, string by)
        {
            if (State != Mode.Playing || state == null) return;
            state.RemoveColony(c.Key);
            SaveNow();
        }

        /// <summary>Rested in a colony: it's where the bacterium comes back now. Saves.</summary>
        private void OnEnteredColony(Colony c)
        {
            if (state == null || State != Mode.Playing) return;
            if (!string.IsNullOrEmpty(c.Key)) state.lastColony = c.Key;
            SaveNow();
        }

        private void OnCellBurst(HostCell cell, int copies)
        {
            if (State == Mode.Playing) Genome.Earn(Genome.ForBurst, "burst");
        }

        private void OnLearned(EncyclopediaEntry entry)
        {
            // Cells and immune cells pay; structures and things that happen to you only fill the notebook.
            if (State == Mode.Playing && NotebookCatalog.PaysMaterial(entry.id)) Genome.Earn(Genome.ForScan, "scan");
        }

        // ---- Organs ----

        public bool IsOrganFinished(string organ) => state != null && state.IsFinished(organ);

        /// <summary>Every organ on the body map is yours: an ending can open (31.3).</summary>
        public bool AllOrgansFinished
        {
            get
            {
                foreach (BodyPart p in BodyAtlas.All) if (p.Kind == BodyPartKind.Organ && !IsOrganFinished(p.Id)) return false;
                return state != null;
            }
        }

        /// <summary>How many organs are yours: what the body answers to (32.1).</summary>
        public int OrgansTaken
        {
            get
            {
                int n = 0;
                foreach (BodyPart p in BodyAtlas.All) if (p.Kind == BodyPartKind.Organ && IsOrganFinished(p.Id)) n++;
                return n;
            }
        }

        public bool HasEnding(string id) => state != null && state.endings.Contains(id);

        /// <summary>The body's day, from 1.</summary>
        public int Day => clock != null ? Mathf.FloorToInt(clock.Day) : 1;

        /// <summary>You got to an ending. Saves; you can keep playing after it.</summary>
        public void ReachEnding(string id)
        {
            if (state == null || State != Mode.Playing) return;
            if (!state.endings.Contains(id)) state.endings.Add(id);
            SaveNow();
        }

        /// <summary>For playtests (Shift+F10): every organ taken, played loud, and into the lungs for the sneeze.</summary>
        public void SkipToSneeze()
        {
            if (State != Mode.Playing) return;
            foreach (BodyPart p in BodyAtlas.All) if (p.Kind == BodyPartKind.Organ) state.SetFinished(p.Id, true);
            SetOrganRewards();
            PlayStyle now = Style;
            state.popped += Mathf.Max(0, Mathf.Max(PlayStyle.Enough, now.Quiet + 1) - now.Loud);
            if (loadedZone != GoalLine.LungsZone) Travel(GoalLine.LungsZone, "from-bloodstream");
        }

        /// <summary>For playtests (Shift+F12): every organ taken, played quiet, and into the brain for the last search.</summary>
        public void SkipToHiding()
        {
            if (State != Mode.Playing) return;
            foreach (BodyPart p in BodyAtlas.All) if (p.Kind == BodyPartKind.Organ) state.SetFinished(p.Id, true);
            SetOrganRewards();
            PlayStyle now = Style;
            state.slippedPast += Mathf.Max(0, Mathf.Max(PlayStyle.Enough, now.Loud + 1) - now.Quiet);
            if (loadedZone != GoalLine.BrainZone) Travel(GoalLine.BrainZone, "from-bloodstream");
        }

        /// <summary>Cells taken in a zone: counted live if you're in it, else from what was saved.</summary>
        public int TakenCells(string zone)
        {
            if (string.IsNullOrEmpty(zone)) return 0;
            int n = 0;
            if (zone == loadedZone)
            {
                foreach (HostCell c in HostCell.Cells)
                    if (c.gameObject.scene.name == zone && c.IsTaken && !c.IsJackpot) n++;
                return n;
            }
            if (state == null) return 0;
            string prefix = zone + "/";
            foreach (CellRecord r in state.cells)
            {
                if (r.key == null || !r.key.StartsWith(prefix) || r.jackpot) continue;
                var s = (HostCell.CellState)r.state;
                if (s == HostCell.CellState.Occupied || s == HostCell.CellState.Sleeping || s == HostCell.CellState.Burst) n++;
            }
            return n;
        }

        /// <summary>What the bacterium's colonies in a zone count for towards its control: live if you're in it, else saved.</summary>
        public int ColonyPoints(string zone)
        {
            if (string.IsNullOrEmpty(zone)) return 0;
            int n = 0;
            if (zone == loadedZone)
            {
                foreach (Colony c in Colony.All)
                    if (c.gameObject.scene.name == zone) n += c.Points;
                return n;
            }
            if (state == null) return 0;
            foreach (ColonyRecord r in state.colonies)
                if (r.zone == zone) n += ColonyMath.Points(ColonyMath.Clamp(r.size));
            return n;
        }

        /// <summary>Cells in a zone: counted live if you're in it, else <paramref name="fallback"/>.</summary>
        public int TotalCells(string zone, int fallback)
        {
            if (string.IsNullOrEmpty(zone) || zone != loadedZone) return fallback;
            int n = 0;
            // Jackpot cells are a bonus: not counted (18.2).
            foreach (HostCell c in HostCell.Cells)
                if (c.gameObject.scene.name == zone && !c.IsJackpot) n++;
            return n > 0 ? n : fallback;
        }

        /// <summary>Mark an organ taken over (or not), which opens (or shuts) the gates that need it. Saves.</summary>
        public void SetOrganFinished(string organ, bool finished)
        {
            if (state == null || State != Mode.Playing) return;
            state.SetFinished(organ, finished);
            SetOrganRewards();
            SaveNow();
        }

        /// <summary>
        /// What taking an organ changes in every zone: with the heart, alarms build slower (25.4); with the stomach, sugar
        /// and fat pay double (26.4); with the intestines, you're harder to notice (27.5);
        /// with the liver, your skill is ready again sooner (28.4); with the kidneys, you can change size anywhere (29.4);
        /// with the brain, alarms calm down faster (30.4). And the body answers: the more you take, the harder it fights (32.1).
        /// </summary>
        private void SetOrganRewards()
        {
            Zone.AlertGain = IsOrganFinished(BodyAtlas.Heart) ? HeartRunMath.AlertGainAfter : 1f;
            FoodChest.Worth = IsOrganFinished(BodyAtlas.Stomach) ? StomachRunMath.FoodAfter : 1;
            Lysogenic.Immune.ImmuneTarget.Quiet = IsOrganFinished(BodyAtlas.Intestines) ? GutRunMath.VisibilityAfter : 1f;
            Lysogenic.Species.SpeciesAbilities.SkillWait = IsOrganFinished(BodyAtlas.Liver) ? LiverRunMath.SkillWaitAfter : 1f;
            BodySize.Everywhere = IsOrganFinished(BodyAtlas.Kidneys);
            Zone.Calming = IsOrganFinished(BodyAtlas.Brain) ? BrainRunMath.CalmAfter : 1f;
            if (clock != null) clock.SetOrgansTaken(OrgansTaken);
        }

        // ---- Tutorial ----

        public bool HintDone(string id) => state != null && state.hintsDone.Contains(id);

        /// <summary>Remember a followed hint. Saved with the next save, not on its own.</summary>
        public void MarkHintDone(string id)
        {
            if (state != null && !state.hintsDone.Contains(id)) state.hintsDone.Add(id);
        }

        public void Travel(string zone, string entrance)
        {
            if (State != Mode.Playing) return;
            Capture();
            state.zone = zone;
            state.entrance = entrance;
            state.hasPosition = false;
            // Leaving an organ forgets its restart point; entering one sets a new one (in EnterZone).
            state.organEntry = null;
            StartCoroutine(EnterZone(zone, entrance, false, applyGlobal: false));
        }

        // ---- Statues (Phase 37) ----

        /// <summary>How an entrance that's a statue is written: this, then the resting cell's name.</summary>
        public const string StatueEntrance = "statue:";
        private Material statueStone, statueAwake;

        /// <summary>The names of the resting cells you've woken in <paramref name="zone"/>.</summary>
        public System.Collections.Generic.List<string> StatuesAwake(string zone)
        {
            var names = new System.Collections.Generic.List<string>();
            if (state == null) return names;
            string prefix = zone + "/";
            foreach (string key in state.restingCells)
                if (key != null && key.StartsWith(prefix)) names.Add(key.Substring(prefix.Length));
            names.Sort(StringComparer.Ordinal);
            return names;
        }

        /// <summary>Whether the map can take you anywhere now, and if not, why.</summary>
        public bool CanTravel(out string why)
        {
            why = null;
            if (State != Mode.Playing || swimmer == null || (BreathedIn.Current != null && BreathedIn.Current.Riding)) why = "Not right now.";
            else if (Finale.Running) why = "Not while the organ is throwing you out.";
            else if (target != null && target.IsSwallowed) why = "Get free first.";
            else
                foreach (ImmuneAgent a in ImmuneAgent.All)
                    if (a.CanBeHit && a.IsAfterYou && (a.transform.position - swimmer.transform.position).sqrMagnitude < 30f * 30f)
                        why = "Something is after you. Lose it first.";
            return why == null;
        }

        /// <summary>To a statue you've woken, in this organ or another. False if you can't go now.</summary>
        public bool TravelTo(string zone, string restingCell)
        {
            if (!CanTravel(out _) || !state.IsRestingCellLit(GameState.CellKey(zone, restingCell))) return false;
            if (zone != loadedZone)
            {
                Travel(zone, StatueEntrance + restingCell);
                return true;
            }
            RestingCell to = FindStatue(StatueEntrance + restingCell);
            if (to == null) return false;
            StartCoroutine(Hop(to));
            return true;
        }

        private IEnumerator Hop(RestingCell to)
        {
            State = Mode.Loading;
            yield return FadeTo(1f);
            swimmer.Teleport(Beside(to));
            ArriveAt(to);
            State = Mode.Playing;
            SaveNow();
            yield return FadeTo(0f);
        }

        /// <summary>A little further out than the door, so there's room for the camera, and not in a blob of mucus.</summary>
        private static Vector3 Beside(RestingCell r)
        {
            Transform door = r.Door;
            foreach (Vector3 step in new[] { door.forward, door.forward + door.right * 2f, door.forward - door.right * 2f, door.forward * 2.5f })
                if (Lysogenic.World.MucusPatch.ClearAt(r.ExitPoint + step, 0.8f) && !Physics.CheckSphere(r.ExitPoint + step, 0.6f, ~0, QueryTriggerInteraction.Ignore))
                    return r.ExitPoint + step;
            return r.ExitPoint;
        }

        /// <summary>Beside a statue: it's your checkpoint now, your shell is whole and your copies are with you.</summary>
        private void ArriveAt(RestingCell at)
        {
            RestingCell.Last = at;
            state.RestedIn(GameState.CellKey(at.gameObject.scene.name, at.name));
            Lysogenic.World.MucusPatch.LetBe(4f);
            if (player.TryGetComponent(out Lysogenic.Combat.ShellPlates plates)) plates.RefillAll();
            if (target != null)
            {
                target.Shed();
                target.Shelter();
            }
            if (swarm != null) swarm.Bring(Beside(at));
            // Look along the wall: the statue to one side, the way on ahead.
            Statue s = at.GetComponentInChildren<Statue>();
            if (s != null && Camera.main != null && Camera.main.TryGetComponent(out Lysogenic.Cameras.ThirdPersonCamera view)) view.RequestLook(s.transform.right);
            Lysogenic.Audio.Sound.Play(Lysogenic.Audio.Sfx.Checkpoint, 0.5f);
        }

        private RestingCell FindStatue(string entrance)
        {
            if (string.IsNullOrEmpty(entrance) || !entrance.StartsWith(StatueEntrance)) return null;
            string wanted = entrance.Substring(StatueEntrance.Length);
            foreach (RestingCell r in RestingCell.All)
                if (r.gameObject.scene.name == loadedZone && r.name == wanted) return r;
            return null;
        }

        /// <summary>A statue at every resting cell of the zone just loaded, carved like the germ you are.</summary>
        private void RaiseStatues()
        {
            var model = player != null ? player.GetComponentInChildren<MutationLook>(true) : null;
            foreach (RestingCell r in RestingCell.All)
            {
                if (r.gameObject.scene.name != loadedZone) continue;
                if (statueStone == null && r.UnlitMaterial != null)
                {
                    statueStone = new Material(r.UnlitMaterial) { name = "Statue Stone", hideFlags = HideFlags.DontSave };
                    statueStone.SetColor("_BaseColor", new Color(0.72f, 0.68f, 0.78f));
                    // Pale jade: awake, and still stone, so it's never taken for a second you.
                    statueAwake = new Material(r.LitMaterial) { name = "Statue Awake", hideFlags = HideFlags.DontSave };
                    statueAwake.SetColor("_BaseColor", new Color(0.62f, 0.78f, 0.71f));
                    statueAwake.SetColor("_EmissionColor", new Color(0.2f, 0.75f, 0.55f) * 0.12f);
                }
                // For checks in the browser: ?statues=1 has them all awake.
                if ((Application.absoluteURL ?? "").Contains("statues=1"))
                {
                    state.RestedIn(GameState.CellKey(loadedZone, r.name));
                    r.SetLit(true);
                }
                Statue.Create(r, model, statueStone, statueAwake, r.GlowMaterial);
            }
        }

        /// <summary>For playtests (Shift+F8): the lungs taken, the heart gate's level reached, and into the heart.</summary>
        public void SkipToHeart()
        {
            if (State != Mode.Playing || loadedZone == GoalLine.HeartZone) return;
            state.SetFinished(BodyAtlas.Lungs, true);
            int missing = LevelMath.TotalFor(LevelMath.HeartGateLevel) - Experience.Exp;
            if (missing > 0) Experience.Gain(missing, "dev");
            Travel(GoalLine.HeartZone, "from-bloodstream");
        }

        /// <summary>For playtests (Shift+F7): the lungs and the heart taken, the stomach gate's level reached, and into the stomach.</summary>
        public void SkipToStomach()
        {
            if (State != Mode.Playing || loadedZone == GoalLine.StomachZone) return;
            state.SetFinished(BodyAtlas.Lungs, true);
            state.SetFinished(BodyAtlas.Heart, true);
            SetOrganRewards();
            int missing = LevelMath.TotalFor(LevelMath.StomachGateLevel) - Experience.Exp;
            if (missing > 0) Experience.Gain(missing, "dev");
            Travel(GoalLine.StomachZone, "from-bloodstream");
        }

        /// <summary>For playtests (Shift+F6): everything up to the stomach taken, the intestines' level reached, and into them.</summary>
        public void SkipToIntestines()
        {
            if (State != Mode.Playing || loadedZone == GoalLine.IntestinesZone) return;
            state.SetFinished(BodyAtlas.Lungs, true);
            state.SetFinished(BodyAtlas.Heart, true);
            state.SetFinished(BodyAtlas.Stomach, true);
            SetOrganRewards();
            int missing = LevelMath.TotalFor(LevelMath.IntestinesGateLevel) - Experience.Exp;
            if (missing > 0) Experience.Gain(missing, "dev");
            Travel(GoalLine.IntestinesZone, "from-bloodstream");
        }

        /// <summary>For playtests (Shift+F4): everything up to the intestines taken, the liver's level reached, and into it.</summary>
        public void SkipToLiver()
        {
            if (State != Mode.Playing || loadedZone == GoalLine.LiverZone) return;
            foreach (string organ in new[] { BodyAtlas.Lungs, BodyAtlas.Heart, BodyAtlas.Stomach, BodyAtlas.Intestines }) state.SetFinished(organ, true);
            SetOrganRewards();
            int missing = LevelMath.TotalFor(LevelMath.LiverGateLevel) - Experience.Exp;
            if (missing > 0) Experience.Gain(missing, "dev");
            Travel(GoalLine.LiverZone, "from-bloodstream");
        }

        /// <summary>For playtests (Shift+F3): everything up to the liver taken, the kidneys' level reached, and into them.</summary>
        public void SkipToKidneys()
        {
            if (State != Mode.Playing || loadedZone == GoalLine.KidneysZone) return;
            foreach (string organ in new[] { BodyAtlas.Lungs, BodyAtlas.Heart, BodyAtlas.Stomach, BodyAtlas.Intestines, BodyAtlas.Liver }) state.SetFinished(organ, true);
            SetOrganRewards();
            int missing = LevelMath.TotalFor(LevelMath.KidneysGateLevel) - Experience.Exp;
            if (missing > 0) Experience.Gain(missing, "dev");
            Travel(GoalLine.KidneysZone, "from-bloodstream");
        }

        /// <summary>For playtests (Shift+F2): everything up to the kidneys taken, the brain's level reached, and into it.</summary>
        public void SkipToBrain()
        {
            if (State != Mode.Playing || loadedZone == GoalLine.BrainZone) return;
            foreach (string organ in new[] { BodyAtlas.Lungs, BodyAtlas.Heart, BodyAtlas.Stomach, BodyAtlas.Intestines, BodyAtlas.Liver, BodyAtlas.Kidneys }) state.SetFinished(organ, true);
            SetOrganRewards();
            int missing = LevelMath.TotalFor(LevelMath.BrainGateLevel) - Experience.Exp;
            if (missing > 0) Experience.Gain(missing, "dev");
            Travel(GoalLine.BrainZone, "from-bloodstream");
        }

        /// <summary>Back to how things were as you entered this organ: the clock, the cells, your spike, all of it.</summary>
        public void RestartOrgan()
        {
            if (!CanRestartOrgan) return;
            string entry = state.organEntry;
            GameState back = GameState.FromJson(entry);
            if (back == null) return;
            state = back;
            state.organEntry = entry;
            StartCoroutine(EnterZone(state.zone, state.entrance, false, applyGlobal: true, reload: true));
        }

        public void QuitToTitle()
        {
            if (State != Mode.Playing) return;
            SaveNow();
            StartCoroutine(LeaveToTitle());
        }

        private IEnumerator LeaveToTitle()
        {
            State = Mode.Loading;
            yield return FadeTo(1f);
            player.SetActive(false);
            if (swarm != null) swarm.Clear();
            yield return UnloadZone();
            if (clock != null) clock.enabled = false;
            State = Mode.Title;
            yield return ShowTitle();
        }

        private IEnumerator EnterZone(string zone, string entrance, bool usePosition, bool applyGlobal, bool reload = false)
        {
            State = Mode.Loading;
            yield return FadeTo(1f);
            if (swarm != null) swarm.Clear();
            if (target != null) target.Shed();
            yield return UnloadTitleBackdrop();

            if (reload || loadedZone != zone)
            {
                yield return UnloadZone();
                AsyncOperation load = SceneManager.LoadSceneAsync(zone, LoadSceneMode.Additive);
                if (load == null)
                {
                    Debug.LogError($"[Lysogenic] Zone scene '{zone}' isn't in the build.");
                    zone = firstZone;
                    entrance = firstEntrance;
                    usePosition = false;
                    load = SceneManager.LoadSceneAsync(zone, LoadSceneMode.Additive);
                }
                yield return load;
                loadedZone = zone;
                state.zone = zone;
            }
            // Wait a frame so the zone's cells and entrances have registered themselves.
            yield return null;

            if (applyGlobal) ApplyGlobal();
            ApplyZone();

            player.SetActive(true);
            RaiseStatues();
            RaiseTradeAndSugar();
            Vector3 at = usePosition ? state.position : ArrivalPoint(entrance);
            swimmer.Teleport(at);
            RestingCell statue = usePosition ? null : FindStatue(entrance);
            if (statue != null) ArriveAt(statue);
            // For checks in the browser: ?trader=1 starts you beside the trader with something to spend.
            if (Trader.All.Count > 0 && (Application.absoluteURL ?? "").Contains("trader=1"))
            {
                Trader t = Trader.All[0];
                swimmer.Teleport(t.transform.position + t.Facing * 2.4f);
                if (Camera.main != null && Camera.main.TryGetComponent(out Lysogenic.Cameras.ThirdPersonCamera view)) view.RequestLook(-t.Facing);
                Wallet.Restore(Mathf.Max(Wallet.Coins, 260), Mathf.Max(Wallet.Sugar, 9));
            }
            // ?favour=1 starts you beside whoever has a favour to ask.
            if (Neighbour.All.Count > 0 && (Application.absoluteURL ?? "").Contains("favour=1"))
            {
                Neighbour n = Neighbour.All[0];
                swimmer.Teleport(n.transform.position + n.Facing * 2.6f);
                if (Camera.main != null && Camera.main.TryGetComponent(out Lysogenic.Cameras.ThirdPersonCamera look)) look.RequestLook(-n.Facing);
            }
            // And ?grown=1 gives you all three germs, their first mutations and material for more.
            if ((Application.absoluteURL ?? "").Contains("grown=1") && Genome.OwnedCount == 0)
            {
                Experience.Restore(Mathf.Max(Experience.Exp, LevelMath.TotalFor(5)));
                Genome.Earn(17, "check");
                foreach (string germ in new[] { SpeciesCatalog.Virus, SpeciesCatalog.ShapeShifter, SpeciesCatalog.Bacterium })
                    foreach (TreeNode n in MutationTree.For(germ).Nodes)
                        if (n.Needs.Length == 0 || Genome.OwnedCount % 3 == 0) Genome.Grant(n.Id);
                foreach (string germ in new[] { SpeciesCatalog.ShapeShifter, SpeciesCatalog.Bacterium })
                    if (Application.absoluteURL.Contains("germ=" + germ)) PlayerSpecies.Switch(germ);
            }

            Zone z = Zone.At(at);
            if (z != null && z.IsOrgan && string.IsNullOrEmpty(state.organEntry))
            {
                Capture();
                state.hasPosition = false;
                state.entrance = entrance;
                state.organEntry = null;
                state.organEntry = state.ToJson();
            }
            // Still black: draw every material and effect once so their shaders compile now, not on first sight.
            yield return ShaderWarmup.Run(Camera.main);
            if (Effects.Current != null) yield return Effects.Current.WarmUp(Camera.main);
            if (clock != null) clock.enabled = true;
            State = Mode.Playing;
            SaveNow();
            ZoneLoaded?.Invoke(zone);
            yield return FadeTo(0f);
        }

        private IEnumerator UnloadZone()
        {
            if (string.IsNullOrEmpty(loadedZone)) yield break;
            Scene s = SceneManager.GetSceneByName(loadedZone);
            if (s.isLoaded) yield return SceneManager.UnloadSceneAsync(s);
            loadedZone = null;
        }

        private Vector3 ArrivalPoint(string entrance)
        {
            RestingCell statue = FindStatue(entrance);
            if (statue != null) return Beside(statue);
            ZoneEntrance e = ZoneEntrance.Find(entrance) ?? ZoneEntrance.Find(firstEntrance);
            if (e != null) return e.transform.position;
            foreach (Zone z in FindObjectsByType<Zone>(FindObjectsSortMode.None))
                if (z.SpawnPoint != null) return z.SpawnPoint.position;
            return Vector3.zero;
        }

        private IEnumerator FadeTo(float to)
        {
            float from = Fade;
            for (float t = 0f; t < fadeTime; t += Time.unscaledDeltaTime)
            {
                Fade = Mathf.Lerp(from, to, t / fadeTime);
                yield return null;
            }
            Fade = to;
        }

        // ---- Saving ----

        private void OnEnteredCell(HostCell cell)
        {
            if (State == Mode.Playing) SaveNow();
        }

        /// <summary>Rested in a resting cell: it's lit and your checkpoint now. Saves.</summary>
        private void OnRested(RestingCell cell)
        {
            if (state == null || State != Mode.Playing) return;
            state.RestedIn(GameState.CellKey(cell.gameObject.scene.name, cell.name));
            SaveNow();
        }

        private void OnCrowdTurned(GutCrowd crowd)
        {
            if (state != null && crowd.gameObject.scene.name == loadedZone) state.TurnCrowd(GameState.CellKey(loadedZone, crowd.name));
        }

        /// <summary>Whether the save has <paramref name="patch"/> as used (18.3).</summary>
        public bool IsPatchUsed(GoldenPatch patch) =>
            state != null && patch != null && state.IsPatchUsed(GameState.CellKey(patch.gameObject.scene.name, patch.name));

        /// <summary>A golden patch used (18.3): it stays plain. Saves.</summary>
        private void OnPatchUsed(GoldenPatch patch)
        {
            if (state == null || State != Mode.Playing) return;
            state.UsePatch(GameState.CellKey(patch.gameObject.scene.name, patch.name));
            SaveNow();
        }

        /// <summary>A sugar crystal found: it's gone for good. Saves.</summary>
        private void OnSugarTaken(SugarCrystal c)
        {
            if (state == null || State != Mode.Playing) return;
            string key = GameState.CellKey(c.gameObject.scene.name, c.Place);
            if (!state.sugarFound.Contains(key)) state.sugarFound.Add(key);
            SaveNow();
        }

        /// <summary>Bought or changed what you wear, or got further with a favour. Saves.</summary>
        private void OnWardrobeChanged()
        {
            if (state != null && State == Mode.Playing) SaveNow();
        }

        /// <summary>Whether you've talked to <paramref name="zone"/>'s trader before.</summary>
        public bool HasMet(string zone) => state != null && state.tradersMet.Contains(zone);

        public void Meet(string zone)
        {
            if (state != null && !string.IsNullOrEmpty(zone) && !HasMet(zone)) state.tradersMet.Add(zone);
        }

        /// <summary>How many of the zone's crystals you've found, of how many it has.</summary>
        public (int Found, int All) SugarHere => (sugarSpots - SugarCrystal.All.Count, sugarSpots);

        /// <summary>The zone's trader and its sugar (Phase 36): made when it loads, so old saves have them too.</summary>
        private void RaiseTradeAndSugar()
        {
            var model = player != null ? player.GetComponentInChildren<Lysogenic.Species.SpeciesLook>(true) : null;
            // Coming into a zone that's still loaded: clear the last ones first, so there are never two.
            foreach (Trader t in System.Linq.Enumerable.ToArray(Trader.All)) { t.gameObject.SetActive(false); Destroy(t.gameObject); }
            foreach (SugarCrystal c in System.Linq.Enumerable.ToArray(SugarCrystal.All)) { c.gameObject.SetActive(false); Destroy(c.gameObject); }
            foreach (Neighbour n in System.Linq.Enumerable.ToArray(Neighbour.All)) { n.gameObject.SetActive(false); Destroy(n.gameObject); }
            foreach (LostThing l in System.Linq.Enumerable.ToArray(LostThing.All)) { l.gameObject.SetActive(false); Destroy(l.gameObject); }
            Trader.Create(loadedZone, model);
            Neighbour.Create(loadedZone);
            sugarSpots = 0;
            foreach ((Transform place, Vector3 at) in SugarHunt.Spots(loadedZone))
            {
                sugarSpots++;
                if (!state.sugarFound.Contains(GameState.CellKey(loadedZone, place.name))) SugarCrystal.Create(place, at);
            }
        }

        private int sugarSpots;

        /// <summary>A food chest absorbed: it stays empty. Saves.</summary>
        private void OnChestAbsorbed(FoodChest chest)
        {
            if (state == null || State != Mode.Playing) return;
            state.EmptyChest(GameState.CellKey(chest.gameObject.scene.name, chest.name));
            SaveNow();
        }

        public void SaveNow()
        {
            if (state == null || State != Mode.Playing) return;
            Capture();
            try
            {
                SaveStore.Write(state.ToJson());
                LastSavedAt = Time.unscaledTime;
            }
            catch (Exception e)
            {
                Debug.LogError($"[Lysogenic] Couldn't save: {e.Message}");
            }
        }

        /// <summary>Copy the live game into the state.</summary>
        private void Capture()
        {
            if (state == null) return;
            if (player != null && player.activeSelf)
            {
                HostCell back = docker != null ? docker.RespawnCell : null;
                // Saved inside or beside a cell (or a resting cell): come back at its door.
                state.position = docker != null && docker.Cell != null ? docker.Cell.ExitPoint
                    : docker != null && docker.RestingIn != null ? docker.RestingIn.ExitPoint
                    : docker != null && docker.InColony != null ? docker.InColony.ExitPoint
                    : player.transform.position;
                state.hasPosition = true;
                state.respawnCell = back != null ? GameState.CellKey(back.gameObject.scene.name, back.name) : state.respawnCell;
            }
            if (docker != null) state.spike = (int)docker.Spike;
            if (clock != null)
            {
                state.day = clock.Day;
                state.spikeMemory.Clear();
                foreach (ReceptorShape s in (ReceptorShape[])Enum.GetValues(typeof(ReceptorShape)))
                    state.spikeMemory.Add(new SpikeLevel { shape = (int)s, level = clock.Memory[s] });
            }
            state.explored.Clear();
            state.explored.AddRange(Explored.All);
            state.notebook.Clear();
            state.notebook.AddRange(Encyclopedia.KnownIdList);
            state.material = Genome.Material;
            state.materialFound = Genome.Found;
            state.materialSpent = Genome.SpentLines();
            state.exp = Experience.Exp;
            state.coins = Wallet.Coins;
            state.sugar = Wallet.Sugar;
            state.accessories.Clear();
            state.accessories.AddRange(Wardrobe.Owned);
            state.worn = Wardrobe.Worn;
            state.favours = Favours.Save();
            state.favourFollowed = Favours.Followed;
            state.species = PlayerSpecies.CurrentId;
            state.ultimateCharge = PlayerSpecies.Charge;
            state.mutations.Clear();
            state.mutations.AddRange(Genome.OwnedIds);
            // How far each colony here has grown.
            foreach (Colony c in Colony.All)
            {
                if (c.gameObject.scene.name != loadedZone || string.IsNullOrEmpty(c.Key)) continue;
                ColonyRecord r = state.FindColony(c.Key);
                if (r == null) continue;
                r.size = c.Size;
                r.growth = c.Growth;
            }
            CaptureCells();
        }

        private void CaptureCells()
        {
            foreach (HostCell c in HostCell.Cells)
            {
                string zone = c.gameObject.scene.name;
                if (zone != loadedZone) continue;
                if (c.State == HostCell.CellState.Healthy || c.State == HostCell.CellState.Shielded)
                {
                    // Untouched cells aren't stored (a shield wears off anyway), but one that was stored stays healthy.
                    CellRecord r = state.FindCell(GameState.CellKey(zone, c.name));
                    if (r != null) r.state = (int)HostCell.CellState.Healthy;
                    continue;
                }
                state.SetCell(GameState.CellKey(zone, c.name), (int)c.State, (int)c.InfectedWith, c.IsJackpot, c.TakenBySwarm);
            }
        }

        /// <summary>The body clock, its memory, your spike and the notebook.</summary>
        private void ApplyGlobal()
        {
            if (clock != null)
            {
                clock.RestoreDay(state.day, OrgansTaken);
                clock.Memory.Clear();
                foreach (SpikeLevel l in state.spikeMemory) clock.Memory.Set((ReceptorShape)l.shape, l.level);
            }
            Genome.Restore(state.material, state.mutations, state.materialFound, state.materialSpent);
            Experience.Restore(state.exp);
            Wallet.Restore(state.coins, state.sugar);
            Wardrobe.Restore(state.accessories, state.worn);
            Favours.Restore(state.favours, state.favourFollowed);
            Explored.Restore(state.explored);
            PlayerSpecies.Restore(state.species, state.ultimateCharge);
            // The shape-shifter's disguises are short and never saved.
            Lysogenic.Immune.Disguise.Clear();
            if (docker != null)
            {
                docker.ForceEnd();
                var spike = Enum.IsDefined(typeof(ReceptorShape), state.spike) ? (ReceptorShape)state.spike : ReceptorShape.Wedge;
                docker.SetSpike(Genome.HasSpike(spike) ? spike : ReceptorShape.Wedge);
                docker.SetRespawn(null);
            }
            // Species pages you've reached the level for (a save from before Phase 16.5 may not have them).
            var notebook = new System.Collections.Generic.List<string>(state.notebook);
            notebook.AddRange(NotebookCatalog.UnlockedBy(Experience.Level));
            Encyclopedia.Restore(notebook);
        }

        /// <summary>
        /// The cells of the zone just loaded, your respawn cell if it's here, which resting cells are lit and which
        /// food chests are empty.
        /// </summary>
        private void ApplyZone()
        {
            SetOrganRewards();
            // A boss you've beaten isn't there any more.
            foreach (Boss a in FindObjectsByType<Boss>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (a.gameObject.scene.name == loadedZone && state.IsBossBeaten(a.SaveId)) a.gameObject.SetActive(false);
            foreach (FoodChest f in FoodChest.All)
                if (f.gameObject.scene.name == loadedZone) f.SetEmpty(state.IsChestEmpty(GameState.CellKey(loadedZone, f.name)));
            foreach (GutCrowd c in GutCrowd.All)
                if (c.gameObject.scene.name == loadedZone && state.IsCrowdTurned(GameState.CellKey(loadedZone, c.name))) c.SetTurned();
            foreach (GoldenPatch p in GoldenPatch.All)
                if (p.gameObject.scene.name == loadedZone) p.SetUsed(state.IsPatchUsed(GameState.CellKey(loadedZone, p.name)));
            // Popped here, you come back at the resting cell you rested in last in this zone (else its start).
            string checkpoint = state.LastRestingCellIn(loadedZone);
            RestingCell.Last = null;
            foreach (RestingCell r in RestingCell.All)
            {
                if (r.gameObject.scene.name != loadedZone) continue;
                string key = GameState.CellKey(loadedZone, r.name);
                r.SetLit(state.IsRestingCellLit(key));
                if (key == checkpoint) RestingCell.Last = r;
            }
            // The bacterium's colonies here grow back where they were (once, if the zone wasn't reloaded).
            Colony.Last = null;
            foreach (ColonyRecord rec in state.colonies)
            {
                if (rec.zone != loadedZone) continue;
                Colony c = null;
                foreach (Colony live in Colony.All) if (live.Key == rec.key) { c = live; break; }
                if (c == null)
                    c = Colony.Create(rec.position, rec.normal, docker != null ? docker.ColonyMaterial : null, Colony.Origin.Loaded, rec.key,
                        ColonyMath.Clamp(rec.size), rec.growth);
                if (rec.key == state.lastColony) Colony.Last = c;
            }
            foreach (HostCell c in HostCell.Cells)
            {
                if (c.gameObject.scene.name != loadedZone) continue;
                string key = GameState.CellKey(loadedZone, c.name);
                CellRecord r = state.FindCell(key);
                if (r != null && r.state != (int)HostCell.CellState.Healthy)
                    c.Restore((HostCell.CellState)r.state, (ReceptorShape)r.infectedWith, r.bySwarm);
                if (docker != null && key == state.respawnCell && !c.IsGone) docker.SetRespawn(c);
            }
        }
    }
}
