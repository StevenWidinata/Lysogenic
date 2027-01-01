using Lysogenic.Progression;
using UnityEngine;

namespace Lysogenic.Species
{
    /// <summary>
    /// Puts what you're wearing on your body, wherever it sits on the germ you're playing. Lives beside the other looks on
    /// your visual, so the shop's preview (a clone) carries one too and can try things on.
    /// </summary>
    public sealed class AccessoryLook : MonoBehaviour
    {
        public const string PartName = "Accessory";

        /// <summary>Where things sit on one kind of germ: on top, tipped to one side of the spike, at the neck, and over the mouth.</summary>
        private readonly struct Fit
        {
            public readonly Vector3 Top, Side, Neck, Lip;
            public readonly float Tilt, Size;

            public Fit(Vector3 top, Vector3 side, float tilt, Vector3 neck, Vector3 lip, float size)
            {
                Lip = lip;
                Top = top;
                Side = side;
                Tilt = tilt;
                Neck = neck;
                Size = size;
            }
        }

        private static readonly Fit Virus = new(new Vector3(0f, 0.36f, 0f), new Vector3(0.19f, 0.36f, 0.02f), -30f, new Vector3(0f, -0.2f, 0.2f), new Vector3(0f, -0.07f, 0.4f), 0.85f);
        private static readonly Fit Shifter = new(new Vector3(0f, 0.4f, 0f), new Vector3(0.2f, 0.36f, 0.12f), -28f, new Vector3(0f, -0.26f, 0.42f), new Vector3(0f, -0.07f, 0.5f), 0.9f);
        private static readonly Fit Bacterium = new(new Vector3(0f, 0.32f, 0.3f), new Vector3(0.05f, 0.32f, 0.3f), -10f, new Vector3(0f, -0.3f, 0.5f), new Vector3(0f, -0.07f, 0.72f), 0.9f);

        private Transform made;
        private string shown, body;
        private bool trying;
        private string tried;

        /// <summary>What's on it now, or null.</summary>
        public string Shown => shown;

        private void OnEnable()
        {
            Wardrobe.Changed += Refresh;
            PlayerSpecies.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            Wardrobe.Changed -= Refresh;
            PlayerSpecies.Changed -= Refresh;
        }

        /// <summary>The shop: show this one here whatever you're wearing.</summary>
        public void TryOn(string id)
        {
            trying = true;
            tried = id;
            Refresh();
        }

        public void Refresh()
        {
            string id = trying ? tried : Wardrobe.Worn, on = PlayerSpecies.CurrentId;
            if (made != null && id == shown && on == body) return;
            // A clone comes with a copy of what the original wore.
            foreach (Transform t in transform)
            {
                if (t.name != PartName) continue;
                t.gameObject.SetActive(false);
                Destroy(t.gameObject);
            }
            made = null;
            shown = id;
            body = on;
            made = Dress(transform, id, on);
        }

        /// <summary>Put <paramref name="id"/> on <paramref name="visual"/>, a body of the germ <paramref name="species"/>. Null if there's nothing to put on.</summary>
        public static Transform Dress(Transform visual, string id, string species)
        {
            if (Wardrobe.Find(id) == null) return null;
            Fit f = species == SpeciesCatalog.Bacterium ? Bacterium : species == SpeciesCatalog.ShapeShifter ? Shifter : Virus;
            var holder = new GameObject(PartName).transform;
            holder.SetParent(visual, false);
            // The spike comes up through the middle: rings (and a band over the head) go round it, hats sit to one side of it.
            bool ring = id is Wardrobe.Crown or Wardrobe.Halo or Wardrobe.Headphones, neck = id == Wardrobe.BowTie, lip = id == Wardrobe.Moustache;
            holder.localPosition = lip ? f.Lip : neck ? f.Neck : ring ? f.Top : f.Side;
            holder.localRotation = Quaternion.Euler(0f, 0f, lip || neck || ring ? 0f : f.Tilt);
            holder.localScale = Vector3.one * f.Size;
            AccessoryShapes.Build(id, holder);
            return holder;
        }
    }
}
