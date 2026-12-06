using System.Collections.Generic;

namespace Lysogenic.Infection
{
    /// <summary>The notebook's sections, in the order the notebook shows them.</summary>
    public enum NotebookSection { Cells, Immune, Body, You }

    /// <summary>How an entry gets into the notebook.</summary>
    public enum NotebookFind { Scan, Happens, Start }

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

        private static readonly List<NotebookSlot> Slots = new()
        {
            Scanned("lining-cell", NotebookSection.Cells),
            Scanned("ciliated-cell", NotebookSection.Cells),
            Scanned("goblet-cell", NotebookSection.Cells),
            Scanned("basal-cell", NotebookSection.Cells),
            Scanned("club-cell", NotebookSection.Cells),

            Scanned("macrophage", NotebookSection.Immune),
            Scanned("neutrophil", NotebookSection.Immune),
            Scanned("killer-t-cell", NotebookSection.Immune),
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
            Written(Cough, NotebookSection.Body, NotebookFind.Happens, "The cough",
                "A sudden blast of air out of the lungs. It starts with a deep breath in, then the airway snaps open.",
                "It's a reflex: the body does it by itself to clear mucus, dust and germs out of the airways.",
                "Once most of the lungs are yours, the host starts coughing. Grip a wall to keep your place; if you're swimming, you'll be blown back up the airway."),

            Written(You, NotebookSection.You, NotebookFind.Start, "You",
                "A made-up virus built from real parts: a round shell called a capsid that holds your DNA, a spike for opening cells, and tail fibers for gripping, like the viruses that infect bacteria (bacteriophages).",
                "Like every virus, you can't copy yourself. You have to get inside a cell and use its machinery. Then you choose: hide your DNA inside the cell (the lysogenic cycle), or make the cell build copies of you until it bursts (the lytic cycle).",
                "Hiding is quiet but slow. Bursting is fast but loud. Every mutation you grow shows on your body, and on your copies."),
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
            _ => "",
        };

        private static NotebookSlot Scanned(string id, NotebookSection section) =>
            new() { Id = id, Section = section, Find = NotebookFind.Scan, PaysMaterial = true };

        private static NotebookSlot Written(string id, NotebookSection section, NotebookFind find, string title, string what, string does, string forYou) =>
            new()
            {
                Id = id, Section = section, Find = find, PaysMaterial = false,
                Entry = new EncyclopediaEntry { id = id, title = title, whatItIs = what, whatItDoes = does, whatItMeansForYou = forYou },
            };
    }
}
