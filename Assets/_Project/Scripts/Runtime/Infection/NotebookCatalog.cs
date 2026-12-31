using System.Collections.Generic;

namespace Lysogenic.Infection
{
    /// <summary>The notebook's sections, in the order the notebook shows them.</summary>
    public enum NotebookSection { Cells, Immune, Body, You }

    /// <summary>How an entry gets into the notebook. Unlock: when you reach a level (a species' page).</summary>
    public enum NotebookFind { Scan, Happens, Start, Unlock }

    /// <summary>One page of the notebook, found or not.</summary>
    public sealed class NotebookSlot
    {
        public string Id;
        public NotebookSection Section;
        public NotebookFind Find;
        /// <summary>Scanning it for the first time pays genetic material (cells and immune cells only).</summary>
        public bool PaysMaterial;
        /// <summary>The text, for entries that don't come from a cell type or an immune cell in the world.</summary>
        public EncyclopediaEntry Entry;
        /// <summary>For <see cref="NotebookFind.Unlock"/>: the level that fills it.</summary>
        public int UnlockLevel;
    }

    /// <summary>
    /// Every page the slice's notebook can hold, so it can show the ones you haven't found as blank slots. Cells and
    /// immune cells carry their own text (cell type assets, the immune cells in the zone); structures, things that
    /// happen to you and your own page are written here. Each entry has the same three parts, the last a gameplay hint.
    /// </summary>
    public static class NotebookCatalog
    {
        public const string Trachea = "trachea", Bronchi = "bronchi", AirSacs = "air-sacs", Mucus = "mucus", Cilia = "cilia",
            RedBloodCell = "red-blood-cell", Cough = "cough";
        public const string Antibodies = "antibodies", Interferon = "interferon-alarm", Fever = "fever";
        public const string You = "your-virus";
        /// <summary>The species' pages (Phase 16.5): how each plays. Real-life facts come with the learning layer (Phase 49).</summary>
        public const string ShapeShifterPage = "the-shape-shifter", BacteriumPage = "the-bacterium";
        /// <summary>The lungs boss (Phase 17): fills in when you beat it.</summary>
        public const string DustKeeperPage = "the-dust-keeper";
        /// <summary>The heart boss (25.3).</summary>
        public const string PacekeeperPage = "the-pacekeeper";
        /// <summary>The stomach boss (26.3).</summary>
        public const string GrumblerPage = "the-grumbler";
        /// <summary>The gut boss (27.4).</summary>
        public const string GardenerPage = "the-gardener";
        /// <summary>The liver boss (28.3).</summary>
        public const string InspectorPage = "the-inspector";
        /// <summary>The kidneys' boss (29.3).</summary>
        public const string SifterPage = "the-sifter";
        /// <summary>The brain's boss (30.3).</summary>
        public const string PrunerPage = "the-pruner";
        public const string JackpotPage = "jackpot-cells";

        private static readonly List<NotebookSlot> Slots = new()
        {
            Scanned("lining-cell", NotebookSection.Cells),
            Scanned("ciliated-cell", NotebookSection.Cells),
            Scanned("goblet-cell", NotebookSection.Cells),
            Scanned("basal-cell", NotebookSection.Cells),
            Scanned("club-cell", NotebookSection.Cells),
            Scanned("heart-muscle-cell", NotebookSection.Cells),
            Scanned("heart-lining-cell", NotebookSection.Cells),
            Scanned("fibroblast", NotebookSection.Cells),
            Scanned("purkinje-cell", NotebookSection.Cells),
            Scanned("stomach-mucous-cell", NotebookSection.Cells),
            Scanned("chief-cell", NotebookSection.Cells),
            Scanned("parietal-cell", NotebookSection.Cells),
            Scanned("g-cell", NotebookSection.Cells),
            Scanned("enterocyte", NotebookSection.Cells),
            Scanned("gut-goblet-cell", NotebookSection.Cells),
            Scanned("tuft-cell", NotebookSection.Cells),
            Scanned("m-cell", NotebookSection.Cells),
            Scanned("hepatocyte", NotebookSection.Cells),
            Scanned("stellate-cell", NotebookSection.Cells),
            Scanned("sinusoid-lining-cell", NotebookSection.Cells),
            Scanned("podocyte", NotebookSection.Cells),
            Scanned("proximal-tubule-cell", NotebookSection.Cells),
            Scanned("principal-cell", NotebookSection.Cells),
            Scanned("relay-neuron", NotebookSection.Cells),
            Scanned("interneuron", NotebookSection.Cells),
            Scanned("pyramidal-neuron", NotebookSection.Cells),

            Scanned("macrophage", NotebookSection.Immune),
            Scanned("neutrophil", NotebookSection.Immune),
            Scanned("killer-t-cell", NotebookSection.Immune),
            Scanned("mast-cell", NotebookSection.Immune),
            Scanned("kupffer-cell", NotebookSection.Immune),
            Scanned("mesangial-cell", NotebookSection.Immune),
            Scanned("microglia", NotebookSection.Immune),
            Written(PrunerPage, NotebookSection.Immune, NotebookFind.Happens, "The Pruner",
                "The brain's boss: a microglia grown huge, with a room of its own over the cortex. The giant size and the listening game are made up.",
                "Real microglia live in the brain and feel about with thin branches. They clear up germs and dead cells, and prune connections between neurons that stay quiet.",
                "It fires a pattern, shown by the beads over its head. Tap it back and it stalls. Stay quiet or miss twice and you lose a plate. Hit its glowing nucleus while it stalls."),
            Written(SifterPage, NotebookSection.Immune, NotebookFind.Happens, "The Sifter",
                "The kidneys' boss: a mesangial cell grown huge, with a room of its own under the glomerulus. The giant size and the waves are made up for the game.",
                "Real mesangial cells hold the kidney's tiny filtering blood vessels together. They squeeze to change how much gets filtered, and eat what gets stuck.",
                "Rings over its head show its order: tight for small, wide for big. Be that size as each wave reaches you, or lose a plate. Hit its glowing nucleus while it stalls."),
            Written(InspectorPage, NotebookSection.Immune, NotebookFind.Happens, "The Inspector",
                "The liver boss: a Kupffer cell grown huge, with a room of its own off the lobule. The giant size is made up for the game, and so are the inspections.",
                "Real Kupffer cells wait in the liver's blood channels and grab germs and waste as the blood goes slowly past. Blood from the gut passes them before it reaches the rest of the body.",
                "A food appears over its head: swim into some of the same before it looks, and it lets you by and stalls. Anything else costs a plate. Hit its glowing nucleus while it stalls."),
            Scanned("paneth-cell", NotebookSection.Immune),
            Written(Antibodies, NotebookSection.Immune, NotebookFind.Happens, "Antibodies",
                "Y-shaped proteins made by the immune system. Each one is built to fit one shape, like a key cut for one lock.",
                "They stick to any germ with the shape they were made for. That slows it down and marks it for other immune cells to eat.",
                "They learn the shape of your spike. Every one stuck to you slows you and makes you easier to see. Swap your spike inside a cell (T) and they fall off, and lose track of you for a while."),
            Written(Interferon, NotebookSection.Immune, NotebookFind.Happens, "Interferon alarm",
                "Interferons are warning signals. An infected cell sends them out before it's taken over.",
                "Cells nearby that pick up the warning raise their defences, and viruses find them much harder to get into.",
                "A cell you infect warns its neighbours after a short while, and they put up shields. Burst it before the warning goes out, or move on to cells further away."),
            Written(Fever, NotebookSection.Immune, NotebookFind.Happens, "Fever",
                "A rise in body temperature. The brain turns the heat up when the immune system asks it to.",
                "Many germs multiply more slowly in the heat, and the immune system works faster.",
                "During a fever every immune cell moves faster. Stay hidden more and pick your moments."),

            Written(Trachea, NotebookSection.Body, NotebookFind.Scan, "Trachea",
                "The windpipe: a tube held open by C-shaped rings of cartilage, running from the throat down into the chest.",
                "It carries air down to the lungs and back out. At the bottom it splits in two, one branch for each lung.",
                "This is where you came in. Air rushes down on every breath in and back up on every breath out: ride the inhale to go deeper."),
            Written(Bronchi, NotebookSection.Body, NotebookFind.Scan, "Bronchi",
                "The two branches the windpipe splits into. Inside the lungs they keep splitting into smaller and smaller tubes.",
                "They carry air in and out of each lung. Their walls are lined with mucus and cilia that keep them clean.",
                "Stripes of cilia along the walls sweep you back towards the throat. The middle of the tube is clear: swim down the centre."),
            Written(AirSacs, NotebookSection.Body, NotebookFind.Scan, "Air sacs",
                "Tiny balloons at the very ends of the airways, called alveoli. A pair of lungs has hundreds of millions of them.",
                "They swell with every breath in. Oxygen passes through their thin walls into the blood, and carbon dioxide passes out.",
                "They swell on the inhale and can close over cells and gaps. Wait for the breath out, when they shrink back and let you through."),
            Written(Mucus, NotebookSection.Body, NotebookFind.Scan, "Mucus",
                "A sticky gel made by goblet cells: mostly water, with long sticky proteins in it.",
                "It coats the airway walls and catches dust, pollen and germs. Then the cilia carry it up and out.",
                "Touch a blob and you're stuck, and easier to spot. Wriggle to get free (your copies help pull you out), or steer round it."),
            Written(Cilia, NotebookSection.Body, NotebookFind.Scan, "Cilia",
                "Tiny hairs, hundreds on top of each ciliated cell, beating together in waves many times a second.",
                "They push mucus, and everything caught in it, up towards the throat to be coughed out or swallowed. Doctors call it the mucus escalator.",
                "Near the wall they sweep you back towards the throat, and they drag you if you crawl over them. Swim down the middle, or grow Sure grip to halve the drag."),
            Written(RedBloodCell, NotebookSection.Body, NotebookFind.Scan, "Red blood cell",
                "The most common cell in blood: a soft disc, dipped in the middle, with no nucleus. One drop of blood holds millions of them.",
                "It carries oxygen from the lungs to the rest of the body, packed inside a red protein called haemoglobin.",
                "Grab one (E) and ride it. It's the fastest way round the bloodstream."),
            Written(DustKeeperPage, NotebookSection.Immune, NotebookFind.Happens, "The dust keeper",
                "The lungs boss: an alveolar macrophage grown huge, living in its own air sac past the right air sacs. The giant size is made up for the game.",
                "Real alveolar macrophages live in the air sacs and swallow the dust and germs that get breathed in that far.",
                "It lunges with its mouth open along a line it shows you first. After the lunge it stalls and its nucleus glows: one hit there hurts it, nothing else does. It has three stages and heals to the top of yours if you leave. The cough waits until it's beaten."),
            Written(PacekeeperPage, NotebookSection.Immune, NotebookFind.Happens, "The Pacekeeper",
                "The heart boss: a macrophage grown huge on the heart's wiring, in a room of its own under the left ventricle. The giant size, and choosing the beat, are made up for the game.",
                "Real macrophages do live among the cells that carry the heart's signal, and they help the signal pass from the top of the heart to the bottom.",
                "It only strikes on the big thump. The lunge goes along its line, so dash on the beat. When it swells, grip a wall and let the wave pass. Late in the fight it makes the heart skip: wait for the thump after the gap. Hit its glowing nucleus while it stalls."),
            Written(GrumblerPage, NotebookSection.Immune, NotebookFind.Happens, "The Grumbler",
                "The stomach boss: a mast cell grown huge, in a room of its own off the stomach's body. The giant size, and the temper, are made up for the game.",
                "Real mast cells live in the stomach's lining. When they let their histamine go, the cells that make acid make more of it.",
                "When it swells, the acid in its room is about to come up: get to the top, sit in the mucus, or be inside a cell. Late in the fight it lunges while the acid is up. Hit its glowing nucleus while it stalls and the acid drains."),
            Written(GardenerPage, NotebookSection.Immune, NotebookFind.Happens, "The Gardener",
                "The gut boss: a Paneth cell grown huge, in a crypt of its own off the ileum. The giant size is made up for the game, and so is the swimming about.",
                "Real Paneth cells sit at the bottom of the small intestine's crypts and let out proteins that kill bacteria. That keeps the crypts nearly free of them, and guards the stem cells next door.",
                "When it swells, it's about to spray the whole room. Get in among the Squatters: they take it for you, but that patch is gone, so bring phages to win the Locals' patches over. Hit its glowing nucleus while it stalls."),
            Written(JackpotPage, NotebookSection.Body, NotebookFind.Happens, "Jackpot cells",
                "Golden lung cells with three rings round the receptor. Jackpot cells are made up for the game, and so are receptors that open and shut with the breath.",
                "What's real: the lungs' air sacs stretch on every breath in and relax on the way out, and the cells lining them stretch with them.",
                "A jackpot's lock only fills on breaths in. Keep your spike lined up through a breath in and a ring lights; light all three in a row and you're in, for 5 genetic material and 10 exp. Miss a breath and the rings go out. It never gets suspicious, your copies can't take it, and it doesn't count towards taking the lungs. There are three: one in the opening airway, one in the bronchi, one hidden in the air sacs."),
            Written(Cough, NotebookSection.Body, NotebookFind.Happens, "The cough",
                "A sudden blast of air out of the lungs. It starts with a deep breath in, then the airway snaps open.",
                "It's a reflex: the body does it by itself to clear mucus, dust and germs out of the airways.",
                "Once most of the lungs are yours, the host starts coughing. Grip a wall to keep your place; if you're swimming, you'll be blown back up the airway."),

            Written(You, NotebookSection.You, NotebookFind.Start, "You",
                "A made-up virus built from real parts: a round shell called a capsid that holds your DNA, a spike for opening cells, and tail fibers for gripping, like the viruses that infect bacteria (bacteriophages).",
                "Like every virus, you can't copy yourself. You have to get inside a cell and use its machinery. Then you choose: hide your DNA inside the cell (the lysogenic cycle), or make the cell build copies of you until it bursts (the lytic cycle).",
                "Hiding is quiet but slow. Bursting is fast but loud. Every mutation you grow shows on your body, and on your copies."),
            Species(ShapeShifterPage, Progression.SpeciesCatalog.ShapeShifter, "The shape-shifter",
                "A made-up virus based on the flu virus (influenza).",
                "Quick jab ({Ram}): a fast, short hit for a point of damage. Shift ({Skill}): grow your next spike anywhere, and the antibodies lose you for a few seconds. New shape ({Ultimate}): for a while every spike counts as fresh, so antibodies and T cells don't know you or your cells.",
                "Playable from level 3: rest in a resting cell and press {Mutate}. 4 plates and 25% faster than the virus, so it's hard to catch and easy to break. Its own mutations are the Disguise branch, which shares the Block and Star spikes with the virus."),
            Species(BacteriumPage, Progression.SpeciesCatalog.Bacterium, "The bacterium",
                "A made-up bacterium based on Pseudomonas aeruginosa, a germ that can infect the lungs.",
                "Tail lash ({Ram}): a wide sweep that shoves immune cells away. Slime shield ({Skill}): stops hits from the front for a moment. Bloom ({Ultimate}): your colonies nearby grow and throw spores that start new ones.",
                "Playable from level 5. 6 plates and 15% slower. It never gets inside cells: hold {Dock} on a wall to plant a colony, which hides you, grows, spreads and counts towards taking the organ. Its own mutations are the Biofilm branch."),
        };

        public static IReadOnlyList<NotebookSlot> All => Slots;

        public static NotebookSlot Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (NotebookSlot s in Slots) if (s.Id == id) return s;
            return null;
        }

        /// <summary>The text written here for <paramref name="id"/>, or null if it comes from the world.</summary>
        public static EncyclopediaEntry EntryFor(string id) => Find(id)?.Entry;

        /// <summary>Scanning it pays material. Things not in the catalogue (the sandbox's test rooms) pay as cells do.</summary>
        public static bool PaysMaterial(string id) => Find(id)?.PaysMaterial ?? true;

        public static string SectionTitle(NotebookSection s) => s switch
        {
            NotebookSection.Cells => "Cells",
            NotebookSection.Immune => "Immune system",
            NotebookSection.Body => "The body",
            _ => "You",
        };

        /// <summary>What a blank slot says about how to fill it.</summary>
        public static string FindHint(NotebookFind f) => f switch
        {
            NotebookFind.Scan => "Scan it to fill this page",
            NotebookFind.Happens => "Fills in when it happens to you",
            NotebookFind.Unlock => "Fills in when you can play it",
            _ => "",
        };

        /// <summary>What a blank slot says, with the level for a species' page.</summary>
        public static string FindHint(NotebookSlot slot) =>
            slot.Find == NotebookFind.Unlock ? $"Fills in at level {slot.UnlockLevel}, when you can play it"
            : slot.Id is DustKeeperPage or PacekeeperPage or GrumblerPage or GardenerPage or InspectorPage or SifterPage or PrunerPage ? "Fills in when you beat it" : FindHint(slot.Find);

        /// <summary>The species' pages you've unlocked by reaching <paramref name="level"/>.</summary>
        public static IEnumerable<string> UnlockedBy(int level)
        {
            foreach (NotebookSlot s in Slots)
                if (s.Find == NotebookFind.Unlock && level >= s.UnlockLevel) yield return s.Id;
        }

        private static NotebookSlot Scanned(string id, NotebookSection section) =>
            new() { Id = id, Section = section, Find = NotebookFind.Scan, PaysMaterial = true };

        private static NotebookSlot Species(string id, string species, string title, string what, string does, string forYou)
        {
            NotebookSlot slot = Written(id, NotebookSection.You, NotebookFind.Unlock, title, what, does, forYou);
            slot.UnlockLevel = Progression.SpeciesCatalog.Find(species)?.UnlockLevel ?? 1;
            return slot;
        }

        private static NotebookSlot Written(string id, NotebookSection section, NotebookFind find, string title, string what, string does, string forYou) =>
            new()
            {
                Id = id, Section = section, Find = find, PaysMaterial = false,
                Entry = new EncyclopediaEntry { id = id, title = title, whatItIs = what, whatItDoes = does, whatItMeansForYou = forYou },
            };
    }
}
