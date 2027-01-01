using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lysogenic.Game
{
    /// <summary>
    /// Everything that's saved: where you are, the body's clock and memory, your spike, the notebook, and every
    /// cell you've changed in every zone. Plain data, written as JSON.
    /// </summary>
    [Serializable]
    public sealed class GameState
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        [Tooltip("Scene name of the zone you're in.")]
        public string zone;
        [Tooltip("Arrive at this entrance, unless a position is saved.")]
        public string entrance;
        public bool hasPosition;
        public Vector3 position;
        public float day = 1f;
        public int spike = 3;
        public List<SpikeLevel> spikeMemory = new();
        public List<string> notebook = new();
        public List<CellRecord> cells = new();
        [Tooltip("Organs you've taken over (reached the control threshold in). Opens the gates that need them.")]
        public List<string> finishedOrgans = new();
        [Tooltip("Genetic material not yet spent.")]
        public int material;
        /// <summary>All the genetic material ever found, and what each germ has spent of it ("virus:12"). -1: a save from before each germ had its own tree.</summary>
        public int materialFound = -1;
        public List<string> materialSpent = new();
        [Tooltip("Exp earned in all (your level follows from it).")]
        public int exp;
        [Tooltip("The species you're playing (an id from the species catalogue). Empty: the virus.")]
        public string species;
        [Tooltip("0..1: how full your ultimate is.")]
        public float ultimateCharge;
        [Tooltip("Mutations bought (ids from the mutation tree).")]
        public List<string> mutations = new();
        [Tooltip("Tutorial hints you've already followed, so they don't come back.")]
        public List<string> hintsDone = new();
        [Tooltip("The cell F7 takes you back to: zone/name.")]
        public string respawnCell;
        [Tooltip("Resting cells you've lit (zone/name), the one you rested in most recently last: that's your checkpoint.")]
        public List<string> restingCells = new();
        [Tooltip("Chambers and vessels you've been in (zone/name): the map draws them (Phase 38).")]
        public List<string> explored = new();
        [Tooltip("Coins and sugar crystals not yet spent (Phase 36).")]
        public int coins;
        public int sugar;
        [Tooltip("Where you've found a sugar crystal (zone/place): it's gone from there.")]
        public List<string> sugarFound = new();
        [Tooltip("Accessories bought (ids), and the one you're wearing.")]
        public List<string> accessories = new();
        public string worn;
        [Tooltip("Zones whose trader you've talked to.")]
        public List<string> tradersMet = new();
        [Tooltip("Favours you've said yes to (Phase 39), and the one the goal line follows.")]
        public List<FavourRecord> favours = new();
        public string favourFollowed;
        [Tooltip("Food chests you've absorbed (zone/name): they stay empty.")]
        public List<string> emptyChests = new();
        [Tooltip("The bacterium's golden patches used (zone/name), 18.3.")]
        public List<string> goldenPatches = new();
        [Tooltip("Patches of the gut's wall the Squatters took from the Locals (zone/name), 27.2.")]
        public List<string> turnedCrowds = new();
        /// <summary>Bosses beaten, by id (Phase 17: the dust keeper). A beaten boss stays beaten.</summary>
        public List<string> bossesBeaten = new();
        [Tooltip("Immune cells you've popped, bosses aside, and ones you've slipped past unseen: half of loud or quiet (31.3).")]
        public int popped;
        public int slippedPast;
        [Tooltip("Endings reached, by id (31.3).")]
        public List<string> endings = new();
        [Tooltip("Games finished before this one: New Game+ (31.5).")]
        public int round;
        [Tooltip("How many of those left the host for another (the sneeze).")]
        public int hosts;
        [Tooltip("The bacterium's colonies, in every zone.")]
        public List<ColonyRecord> colonies = new();
        [Tooltip("Numbers the next colony's key.")]
        public int nextColony = 1;
        [Tooltip("The colony the bacterium rested in last (its key): where it comes back when popped.")]
        public string lastColony;
        [Tooltip("The whole state as you entered the current organ, for restarting it.")]
        public string organEntry;

        public static GameState NewGame(string zone, string entrance) => new() { zone = zone, entrance = entrance };

        /// <summary>
        /// New Game+ (31.5): a new body after <paramref name="old"/>'s last ending. You keep your species, spike, level,
        /// material, mutations and notebook; the organs, bosses, cells and chests start fresh, and the body already knows
        /// <paramref name="worn"/>, the shape you last wore.
        /// </summary>
        public static GameState After(GameState old, string zone, string entrance, Infection.ReceptorShape worn)
        {
            GameState kept = old.Clone();
            GameState s = NewGame(zone, entrance);
            s.spike = kept.spike;
            s.species = kept.species;
            s.exp = kept.exp;
            s.material = kept.material;
            s.materialFound = kept.materialFound;
            s.materialSpent = kept.materialSpent;
            s.mutations = kept.mutations;
            s.notebook = kept.notebook;
            s.hintsDone = kept.hintsDone;
            s.coins = kept.coins;
            s.sugar = kept.sugar;
            s.accessories = kept.accessories;
            s.worn = kept.worn;
            s.round = kept.round + 1;
            bool newHost = kept.LastEnding == SneezeRun.EndingId;
            s.hosts = kept.hosts + (newHost ? 1 : 0);
            // Someone new breathes you in; waking up in the host you hid in, you're there already.
            if (newHost) s.hintsDone.Remove(BreathedIn.DoneId);
            s.spikeMemory.Add(new SpikeLevel { shape = (int)worn, level = Core.RoundMath.Remembered });
            return s;
        }

        /// <summary>The ending you reached last in this body, or null.</summary>
        public string LastEnding => endings.Count > 0 ? endings[endings.Count - 1] : null;

        public string ToJson() => JsonUtility.ToJson(this);

        /// <summary>Null if the text isn't a save this version can read.</summary>
        public static GameState FromJson(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                var s = JsonUtility.FromJson<GameState>(json);
                if (s == null || s.version < 1 || s.version > CurrentVersion || string.IsNullOrEmpty(s.zone)) return null;
                s.spikeMemory ??= new List<SpikeLevel>();
                s.notebook ??= new List<string>();
                s.cells ??= new List<CellRecord>();
                s.finishedOrgans ??= new List<string>();
                s.hintsDone ??= new List<string>();
                s.mutations ??= new List<string>();
                s.materialSpent ??= new List<string>();
                s.restingCells ??= new List<string>();
                s.explored ??= new List<string>();
                s.emptyChests ??= new List<string>();
                s.sugarFound ??= new List<string>();
                s.accessories ??= new List<string>();
                s.tradersMet ??= new List<string>();
                s.favours ??= new List<FavourRecord>();
                s.goldenPatches ??= new List<string>();
                s.turnedCrowds ??= new List<string>();
                s.bossesBeaten ??= new List<string>();
                s.endings ??= new List<string>();
                s.colonies ??= new List<ColonyRecord>();
                if (s.nextColony < 1) s.nextColony = 1;
                return s;
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        public GameState Clone() => FromJson(ToJson());

        public bool IsFinished(string organ) => !string.IsNullOrEmpty(organ) && finishedOrgans.Contains(organ);

        public void SetFinished(string organ, bool finished)
        {
            if (string.IsNullOrEmpty(organ)) return;
            if (finished && !finishedOrgans.Contains(organ)) finishedOrgans.Add(organ);
            if (!finished) finishedOrgans.Remove(organ);
        }

        public static string CellKey(string zone, string cellName) => zone + "/" + cellName;

        /// <summary>You rested in this resting cell: it's lit, and now the most recent one.</summary>
        public void RestedIn(string key)
        {
            if (string.IsNullOrEmpty(key)) return;
            restingCells.Remove(key);
            restingCells.Add(key);
        }

        public bool IsRestingCellLit(string key) => restingCells.Contains(key);

        /// <summary>The resting cell you rested in most recently, or null.</summary>
        public string Checkpoint => restingCells.Count > 0 ? restingCells[restingCells.Count - 1] : null;

        /// <summary>The resting cell in <paramref name="zone"/> you rested in most recently, or null.</summary>
        public string LastRestingCellIn(string zone)
        {
            string prefix = zone + "/";
            for (int i = restingCells.Count - 1; i >= 0; i--)
                if (restingCells[i] != null && restingCells[i].StartsWith(prefix)) return restingCells[i];
            return null;
        }

        public bool IsChestEmpty(string key) => emptyChests.Contains(key);
        public bool IsPatchUsed(string key) => goldenPatches.Contains(key);
        public void UsePatch(string key)
        {
            if (!string.IsNullOrEmpty(key) && !goldenPatches.Contains(key)) goldenPatches.Add(key);
        }

        public bool IsCrowdTurned(string key) => turnedCrowds.Contains(key);

        public void TurnCrowd(string key)
        {
            if (!string.IsNullOrEmpty(key) && !turnedCrowds.Contains(key)) turnedCrowds.Add(key);
        }

        public bool IsBossBeaten(string id) => !string.IsNullOrEmpty(id) && bossesBeaten.Contains(id);

        public void BeatBoss(string id)
        {
            if (!string.IsNullOrEmpty(id) && !bossesBeaten.Contains(id)) bossesBeaten.Add(id);
        }

        public void EmptyChest(string key)
        {
            if (!string.IsNullOrEmpty(key) && !emptyChests.Contains(key)) emptyChests.Add(key);
        }

        /// <summary>A new colony in <paramref name="zone"/>: its record, and the key it's saved under.</summary>
        public string AddColony(string zone, Vector3 position, Vector3 normal)
        {
            string key = $"{zone}/colony-{nextColony++}";
            colonies.Add(new ColonyRecord { key = key, zone = zone, position = position, normal = normal, size = 1 });
            return key;
        }

        public ColonyRecord FindColony(string key)
        {
            foreach (ColonyRecord c in colonies) if (c.key == key) return c;
            return null;
        }

        /// <summary>A colony was scraped away or eaten: forget it (and stop coming back at it).</summary>
        public void RemoveColony(string key)
        {
            if (string.IsNullOrEmpty(key)) return;
            colonies.RemoveAll(c => c.key == key);
            if (lastColony == key) lastColony = null;
        }

        /// <summary>Loud or quiet so far (31.3), as last saved: your cells and your fights.</summary>
        public PlayStyle Style
        {
            get
            {
                int loud = popped, quiet = slippedPast;
                foreach (CellRecord c in cells)
                {
                    if (c.jackpot) continue;
                    if (c.state == (int)Infection.HostCell.CellState.Burst) loud++;
                    else if (c.state == (int)Infection.HostCell.CellState.Sleeping && !c.bySwarm) quiet++;
                }
                return new PlayStyle(loud, quiet);
            }
        }

        public CellRecord FindCell(string key)
        {
            foreach (CellRecord c in cells) if (c.key == key) return c;
            return null;
        }

        public void SetCell(string key, int state, int infectedWith, bool jackpot = false, bool bySwarm = false)
        {
            CellRecord c = FindCell(key);
            if (c == null)
            {
                c = new CellRecord { key = key };
                cells.Add(c);
            }
            c.state = state;
            c.infectedWith = infectedWith;
            c.jackpot = jackpot;
            c.bySwarm = bySwarm;
        }
    }

    [Serializable]
    public sealed class SpikeLevel
    {
        public int shape;
        public float level;
    }

    [Serializable]
    public sealed class ColonyRecord
    {
        public string key;
        public string zone;
        public Vector3 position;
        public Vector3 normal;
        [Tooltip("Seedling 1, mound 2, mat 3 (0 in saves from before Phase 16.4: a seedling).")]
        public int size;
        [Tooltip("Seconds grown towards its next size (or a mat's next bud).")]
        public float growth;
    }

    [Serializable]
    public sealed class CellRecord
    {
        public string key;
        public int state;
        public int infectedWith;
        /// <summary>A jackpot cell (18.2): it doesn't count towards taking its zone.</summary>
        public bool jackpot;
        /// <summary>Copies took it, not you (31.3).</summary>
        public bool bySwarm;
    }
}
