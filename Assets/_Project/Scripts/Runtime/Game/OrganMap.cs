using System.Collections.Generic;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace Lysogenic.Game
{
    /// <summary>
    /// The organ you're in as a 3D model you can turn (Phase 38, asked for by the owner): the real walls, cut open towards
    /// you, with where you are and which way you face, the statues, the ways out, the boss and the goal on it. Places you
    /// haven't been to are only an outline. It's a copy of the walls parked far under the zone with a camera of its own that
    /// draws into a texture; <see cref="BodyMapScreen"/> shows it and does the travelling.
    /// </summary>
    public sealed class OrganMap : MonoBehaviour
    {
        private static readonly Vector3 Parking = new(0f, -8000f, 0f);
        private const float Fov = 26f, MinZoom = 0.2f, MaxZoom = 1.5f;

        private sealed class Piece
        {
            public string Name;
            public Vector3 Centre;
            public bool Chamber, Seen;
        }

        private readonly List<Piece> pieces = new();
        private readonly List<Rect> taken = new();
        private readonly List<Vector3> corners = new();
        private Material seenMat, hereMat, unseenMat, seenLine, unseenLine;
        private Camera cam;
        private Vector3 middle, focus, focusTo;
        private float reach, fit, yaw, yawTo, pitch = 24f, pitchTo = 24f, zoom = 1f, zoomTo = 1f;
        private string zone;
        private Vector3 you, youFace;
        private bool dragging;
        private GUIStyle placeStyle, handStyle;

        public RenderTexture Texture { get; private set; }
        /// <summary>The resting cell picked on the map or in the list, by name, or null.</summary>
        public string Selected { get; private set; }
        public int Pieces => pieces.Count;
        public int PiecesSeen { get; private set; }

        /// <summary>A model of the zone that's loaded, or null if it has no walls to show.</summary>
        public static OrganMap Create(string zone)
        {
            var root = new GameObject("Organ Map");
            root.transform.position = Parking;
            var map = root.AddComponent<OrganMap>();
            map.zone = zone;
            map.Build();
            if (map.pieces.Count > 0) return map;
            Destroy(root);
            return null;
        }

        private void Build()
        {
            Shader shader = Resources.Load<Shader>("Map/OrganMap");
            if (shader == null) return;
            seenMat = Look(shader, default, 0f, behind: false);
            hereMat = Look(shader, default, 0f, behind: false);
            hereMat.SetFloat("_Bright", 1f);
            // Blank paper with a softer line, until you've been there.
            Color blank = UiStyle.Hex(0xEDEBF3);
            blank.a = 0.96f;
            unseenMat = Look(shader, blank, 0f, behind: true);
            seenLine = Look(shader, UiStyle.Ink, 2.4f, behind: false);
            unseenLine = Look(shader, UiStyle.Hex(0xA79DB2), 1.6f, behind: true);

            Explorer explorer = FindAnyObjectByType<Explorer>();
            string here = explorer != null ? explorer.Here : null;
            var bounds = new Bounds();
            bool any = false;
            void Add(Component from, Vector3 centre, bool chamber)
            {
                if (!from.TryGetComponent(out MeshFilter f) || f.sharedMesh == null) return;
                var p = new Piece { Name = from.name, Centre = centre, Chamber = chamber, Seen = Explored.Has(zone, from.name) };
                if (p.Seen) PiecesSeen++;
                Copy(f, !p.Seen ? unseenMat : p.Name == here ? hereMat : seenMat, "Walls");
                Copy(f, p.Seen ? seenLine : unseenLine, "Line");
                pieces.Add(p);
                Bounds b = from.GetComponent<Renderer>().bounds;
                for (int i = 0; i < 8; i++)
                    corners.Add(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)));
                if (any) bounds.Encapsulate(b); else bounds = b;
                any = true;
            }
            foreach (JunctionChamber c in FindObjectsByType<JunctionChamber>(FindObjectsSortMode.None)) Add(c, c.transform.position, true);
            foreach (ProceduralTube t in FindObjectsByType<ProceduralTube>(FindObjectsSortMode.None))
                if (t.Path != null) Add(t, t.Path.Evaluate(t.Path.Length * 0.5f).Position, false);
            if (!any) return;

            middle = focus = focusTo = bounds.center;
            reach = 1f;
            foreach (Piece p in pieces) reach = Mathf.Max(reach, (p.Centre - middle).magnitude + 8f);
            yaw = yawTo = LongestAcross();

            if (ImmuneTarget.Current != null)
            {
                you = ImmuneTarget.Current.transform.position;
                youFace = Camera.main != null ? Camera.main.transform.forward : ImmuneTarget.Current.transform.forward;
            }

            var camGo = new GameObject("Map Camera");
            camGo.transform.SetParent(transform, false);
            cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(UiStyle.Paper.r, UiStyle.Paper.g, UiStyle.Paper.b, 0f);
            cam.fieldOfView = Fov;
            cam.nearClipPlane = 1f;
            cam.enabled = false;
        }

        private static Material Look(Shader shader, Color flat, float push, bool behind)
        {
            var m = new Material(shader) { hideFlags = HideFlags.DontSave };
            m.SetColor("_Flat", flat);
            m.SetFloat("_Push", push);
            m.SetFloat("_Behind", behind ? 1f : 0f);
            return m;
        }

        private void Copy(MeshFilter from, Material look, string name)
        {
            var go = new GameObject($"{from.name} ({name})");
            go.transform.SetParent(transform, false);
            go.transform.SetPositionAndRotation(from.transform.position + Parking, from.transform.rotation);
            go.transform.localScale = from.transform.lossyScale;
            go.AddComponent<MeshFilter>().sharedMesh = from.sharedMesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = look;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        /// <summary>
        /// How far back the whole organ just fits a page this shape, the way it's turned when the map opens, and the middle of
        /// it as seen from there.
        /// </summary>
        private void FitTo(float aspect)
        {
            Quaternion un = Quaternion.Inverse(Quaternion.Euler(pitchTo, yawTo, 0f));
            Vector2 min = Vector2.one * float.MaxValue, max = Vector2.one * float.MinValue;
            foreach (Vector3 c in corners)
            {
                Vector3 v = un * (c - middle);
                min = Vector2.Min(min, v);
                max = Vector2.Max(max, v);
            }
            bool whole = (focusTo - middle).sqrMagnitude < 0.01f;
            middle += Quaternion.Inverse(un) * (Vector3)((min + max) * 0.5f);
            if (whole) focus = focusTo = middle;
            // Each corner asks for its own distance: the ones towards you need more.
            float tan = Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad);
            fit = 1f;
            foreach (Vector3 c in corners)
            {
                Vector3 v = un * (c - middle);
                fit = Mathf.Max(fit, Mathf.Max(Mathf.Abs(v.x) / aspect, Mathf.Abs(v.y)) / tan - v.z);
            }
        }

        /// <summary>The way round that lays the organ's longest side across the page.</summary>
        private float LongestAcross()
        {
            float xx = 0f, zz = 0f, xz = 0f;
            foreach (Piece p in pieces)
            {
                Vector3 d = p.Centre - middle;
                xx += d.x * d.x;
                zz += d.z * d.z;
                xz += d.x * d.z;
            }
            return -0.5f * Mathf.Atan2(2f * xz, xx - zz) * Mathf.Rad2Deg;
        }

        private void OnDestroy()
        {
            if (Texture != null)
            {
                Texture.Release();
                Destroy(Texture);
            }
            foreach (Material m in new[] { seenMat, hereMat, unseenMat, seenLine, unseenLine }) if (m != null) Destroy(m);
        }

        // ---- Turning it ----

        public void Turn(float dYaw, float dPitch)
        {
            yawTo += dYaw;
            pitchTo = Mathf.Clamp(pitchTo + dPitch, -80f, 85f);
        }

        /// <summary>Nearer (below 1) or further, round what's in the middle.</summary>
        public void Zoom(float by)
        {
            zoomTo = Mathf.Clamp(zoomTo * by, MinZoom, MaxZoom);
            // All the way out, the whole organ is in the middle again.
            if (zoomTo > 0.95f) focusTo = middle;
        }

        /// <summary>Pick a statue: the map comes in on it. Null lets go.</summary>
        public void Select(string restingCell, bool look = true)
        {
            Selected = restingCell;
            RestingCell c = Find(restingCell);
            if (c == null || !look) return;
            focusTo = c.ExitPoint;
            zoomTo = Mathf.Min(zoomTo, 0.55f);
        }

        /// <summary>Back to you.</summary>
        public void LookAtYou()
        {
            focusTo = you;
            zoomTo = 0.4f;
        }

        private static RestingCell Find(string name)
        {
            foreach (RestingCell r in RestingCell.All) if (r.name == name) return r;
            return null;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            Keyboard kb = Keyboard.current;
            Gamepad pad = Gamepad.current;
            Vector2 turn = Vector2.zero;
            float z = 0f;
            if (kb != null)
            {
                turn.x += (kb.aKey.isPressed ? 1f : 0f) - (kb.dKey.isPressed ? 1f : 0f);
                turn.y += (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f);
                z += (kb.eKey.isPressed ? 1f : 0f) - (kb.qKey.isPressed ? 1f : 0f);
            }
            if (pad != null)
            {
                Vector2 s = pad.rightStick.ReadValue();
                if (s.magnitude > 0.15f) turn += new Vector2(-s.x, s.y);
                z += pad.rightTrigger.ReadValue() - pad.leftTrigger.ReadValue();
            }
            if (turn != Vector2.zero) Turn(turn.x * 110f * dt, turn.y * 80f * dt);
            if (Mathf.Abs(z) > 0.05f) Zoom(Mathf.Exp(-z * 1.4f * dt));

            float k = 1f - Mathf.Exp(-12f * dt);
            yaw = Mathf.Lerp(yaw, yawTo, k);
            pitch = Mathf.Lerp(pitch, pitchTo, k);
            zoom = Mathf.Lerp(zoom, zoomTo, k);
            focus = Vector3.Lerp(focus, focusTo, k);
        }

        // ---- Drawing ----

        /// <summary>
        /// The model in <paramref name="area"/> with its marks. Returns a statue pressed on the map, or null. Drag turns it, the
        /// wheel zooms.
        /// </summary>
        public string Draw(Rect area)
        {
            if (cam == null) return null;
            Styles();
            Event e = Event.current;
            if (e.type == EventType.Repaint) Render(area);
            string pressed = null;
            taken.Clear();
            GUI.BeginClip(area);
            var inside = new Rect(0f, 0f, area.width, area.height);
            if (e.type == EventType.Repaint && Texture != null) GUI.DrawTexture(inside, Texture, ScaleMode.StretchToFill, true);

            if (e.type == EventType.Repaint) Cells(inside);
            Ways(inside);
            foreach (RestingCell r in RestingCell.All)
            {
                if (r.gameObject.scene.name != zone) continue;
                if (StatueMark(r, inside)) pressed = r.name;
            }
            if (e.type == EventType.Repaint)
            {
                Traders(inside);
                Neighbours(inside);
                Bosses(inside);
                Goal(inside);
                You(inside);
                Places(inside);
            }

            if (e.type == EventType.MouseDown && e.button == 0 && inside.Contains(e.mousePosition)) { dragging = true; e.Use(); }
            else if (e.type == EventType.MouseDrag && dragging) { Turn(e.delta.x * 0.35f, e.delta.y * 0.3f); e.Use(); }
            else if (e.rawType == EventType.MouseUp) dragging = false;
            else if (e.type == EventType.ScrollWheel && inside.Contains(e.mousePosition)) { Zoom(Mathf.Exp(Mathf.Clamp(e.delta.y, -3f, 3f) * 0.07f)); e.Use(); }
            GUI.EndClip();
            return pressed;
        }

        private void Render(Rect area)
        {
            int w = Mathf.Max(64, Mathf.RoundToInt(area.width)), h = Mathf.Max(64, Mathf.RoundToInt(area.height));
            if (Texture == null || Texture.width != w || Texture.height != h)
            {
                if (Texture != null) { cam.targetTexture = null; Texture.Release(); Destroy(Texture); }
                Texture = new RenderTexture(w, h, 24) { name = "Organ Map", antiAliasing = 4 };
                cam.targetTexture = Texture;
                FitTo(w / (float)h);
            }
            cam.enabled = true;
            Aim();
        }

        /// <summary>Is the whole organ on a page this shape, the way it's shown when the map opens?</summary>
        public bool FitsWhole(float aspect)
        {
            FitTo(aspect);
            (yaw, pitch, zoom, focus) = (yawTo, pitchTo, 1f, middle);
            cam.aspect = aspect;
            Aim();
            foreach (Vector3 c in corners)
            {
                Vector3 v = cam.WorldToViewportPoint(c + Parking);
                if (v.z <= 0f || v.x < 0f || v.x > 1f || v.y < 0f || v.y > 1f) return false;
            }
            return corners.Count > 0;
        }

        private void Aim()
        {
            float back = fit * 1.02f * zoom;
            Quaternion turn = Quaternion.Euler(pitch, yaw, 0f);
            cam.transform.SetPositionAndRotation(focus + Parking - turn * Vector3.forward * back, turn);
            // Close round the organ, so there's depth to spare for the lines.
            cam.nearClipPlane = Mathf.Max(1f, back - reach * 2f);
            cam.farClipPlane = back + reach * 2.2f;
        }

        /// <summary>Where a place in the zone lands in the drawn area, and whether it's on it.</summary>
        private bool Spot(Vector3 world, Rect area, out Vector2 at)
        {
            Vector3 v = cam.WorldToViewportPoint(world + Parking);
            at = new Vector2(v.x * area.width, (1f - v.y) * area.height);
            return v.z > 0f && area.Contains(at);
        }

        private bool SeenAt(Vector3 at)
        {
            foreach (JunctionChamber c in FindObjectsByType<JunctionChamber>(FindObjectsSortMode.None))
                if (Explored.Inside(c, at)) return Explored.Has(zone, c.name);
            foreach (ProceduralTube t in FindObjectsByType<ProceduralTube>(FindObjectsSortMode.None))
                if (Explored.Inside(t, at)) return Explored.Has(zone, t.name);
            return false;
        }

        /// <summary>The organ's cells in the places you've been: mint for yours, a ring for the rest.</summary>
        private void Cells(Rect area)
        {
            foreach (HostCell c in HostCell.Cells)
            {
                if (c.gameObject.scene.name != zone || !Seen(c.transform) || !Spot(c.transform.position, area, out Vector2 at)) continue;
                bool yours = c.IsTaken;
                Dot(at, 5f, UiStyle.Ink);
                Dot(at, 3.6f, yours ? UiStyle.Mint : UiStyle.Paper);
            }
        }

        private readonly Dictionary<Transform, bool> seenCells = new();

        private bool Seen(Transform t)
        {
            if (!seenCells.TryGetValue(t, out bool seen)) seenCells[t] = seen = SeenAt(t.position);
            return seen;
        }

        private bool StatueMark(RestingCell r, Rect area)
        {
            if (!r.IsLit && !Seen(r.transform)) return false;
            if (!Spot(r.ExitPoint, area, out Vector2 at)) return false;
            bool picked = r.name == Selected;
            float s = picked ? 19f : 15f;
            var box = new Rect(at.x - s, at.y - s, s * 2f, s * 2f);
            Event e = Event.current;
            bool over = box.Contains(e.mousePosition);
            if (e.type == EventType.Repaint)
            {
                Dot(at, s + 2.5f, UiStyle.Ink);
                Dot(at, s, r.IsLit ? (over || picked ? UiStyle.MintLight : UiStyle.Mint) : UiStyle.PaperHover);
                // A little figure on a plinth.
                Color ink = r.IsLit ? UiStyle.Ink : UiStyle.InkSoft;
                float k = s / 15f;
                Dot(at + new Vector2(0f, -4.5f * k), 4f * k, ink);
                UiStyle.Line(at + new Vector2(0f, -2f * k), at + new Vector2(0f, 6f * k), ink, 4f * k);
                UiStyle.Line(at + new Vector2(-6f * k, 7f * k), at + new Vector2(6f * k, 7f * k), ink, 3f * k);
                if (picked || over || zoom < 0.7f || pieces.Count < 10) Name(Explored.NameOf(zone, r.name), at + new Vector2(0f, s + 4f), area);
                taken.Add(box);
            }
            if (e.type != EventType.MouseDown || e.button != 0 || !over) return false;
            e.Use();
            return true;
        }

        private void Ways(Rect area)
        {
            if (Event.current.type != EventType.Repaint) return;
            foreach (ZoneGate g in FindObjectsByType<ZoneGate>(FindObjectsSortMode.None))
            {
                if (g.gameObject.scene.name != zone || !Spot(g.transform.position, area, out Vector2 at)) continue;
                var box = new Rect(at.x - 10f, at.y - 12f, 20f, 24f);
                UiStyle.Rounded(box, g.IsOpen ? UiStyle.Gold : UiStyle.PaperHover, 5f);
                UiStyle.Outline(box, UiStyle.Ink, 2.5f, 5f);
                Dot(at + new Vector2(4.5f, 1f), 1.8f, UiStyle.Ink);
                taken.Add(box);
                BodyPart to = BodyAtlas.ForZone(g.TargetZone);
                if (to != null) Name(g.IsOpen ? $"To the {to.Name.ToLowerInvariant()}" : $"{to.Name} (shut)", at + new Vector2(0f, 14f), area);
            }
        }

        /// <summary>A coin where somebody trades, once you've been there.</summary>
        private void Traders(Rect area)
        {
            foreach (Trader t in Trader.All)
            {
                if (t.Zone != zone || !Seen(t.transform) || !Spot(t.transform.position, area, out Vector2 at)) continue;
                // Beside the statue's mark when the two fall together.
                foreach (Rect r in taken) if (r.Contains(at)) { at = new Vector2(r.xMax + 9f, r.yMax - 8f); break; }
                TalkScreen.Token(at, sugar: false);
                taken.Add(new Rect(at.x - 9f, at.y - 9f, 18f, 18f));
                Name(t.Name, at + new Vector2(0f, 11f), area);
            }
        }

        /// <summary>Somebody with a favour to ask, once you've been there: a yellow mark while they want a word.</summary>
        private void Neighbours(Rect area)
        {
            foreach (Neighbour n in Neighbour.All)
            {
                if (n.Zone != zone || !Seen(n.transform) || !Spot(n.transform.position, area, out Vector2 at)) continue;
                foreach (Rect r in taken) if (r.Contains(at)) { at = new Vector2(r.xMax + 9f, r.yMax - 8f); break; }
                UiStyle.Picture("quests", at, 1, n.WantsYou ? 1f : 0.6f);
                taken.Add(new Rect(at.x - 9f, at.y - 9f, 18f, 18f));
                Name(n.Name, at + new Vector2(0f, 11f), area);
            }
        }

        private void Bosses(Rect area)
        {
            Boss b = null;
            foreach (Boss any in FindObjectsByType<Boss>(FindObjectsSortMode.None)) if (any.gameObject.scene.name == zone && !any.IsBeaten) b = any;
            if (b == null || !SeenAt(b.ArenaCentre) || !Spot(b.ArenaCentre, area, out Vector2 at)) return;
            Dot(at, 17.5f, UiStyle.Ink);
            Dot(at, 15f, UiStyle.Coral);
            // A crown.
            Vector2 P(float x, float y) => at + new Vector2(x, y);
            foreach ((Vector2 a, Vector2 c) in new[] { (P(-7f, 5f), P(7f, 5f)), (P(-7f, 5f), P(-8f, -5f)), (P(-8f, -5f), P(-3f, 0f)), (P(-3f, 0f), P(0f, -7f)), (P(0f, -7f), P(3f, 0f)), (P(3f, 0f), P(8f, -5f)), (P(8f, -5f), P(7f, 5f)) })
                UiStyle.Line(a, c, UiStyle.Ink, 3f);
            taken.Add(new Rect(at.x - 18f, at.y - 18f, 36f, 36f));
            Name(b.Title, at + new Vector2(0f, 19f), area);
        }

        /// <summary>A gold flag where the goal is.</summary>
        private void Goal(Rect area)
        {
            Vector3? goal = GoalLine.Current != null ? GoalLine.Current.Target : null;
            if (!goal.HasValue || !Spot(goal.Value, area, out Vector2 at)) return;
            // Right where you are: the flag stands beside your mark instead of under it.
            bool beside = Spot(you, area, out Vector2 me) && (me - at).magnitude < 50f;
            if (beside) at = me + new Vector2(-24f, 14f);
            UiStyle.Line(at, at + new Vector2(0f, -30f), UiStyle.Ink, 4f);
            var flag = new Rect(beside ? at.x - 22f : at.x, at.y - 32f, 22f, 15f);
            UiStyle.Rounded(flag, UiStyle.Gold, 3f);
            UiStyle.Outline(flag, UiStyle.Ink, 2.5f, 3f);
            float word = handStyle.CalcSize(new GUIContent("goal")).x;
            GUI.Label(new Rect(beside ? flag.x - word - 5f : at.x + 26f, at.y - 36f, 80f, 24f), "goal", handStyle);
        }

        /// <summary>You, with a point the way you look.</summary>
        private void You(Rect area)
        {
            if (!Spot(you, area, out Vector2 at)) return;
            Vector3 ahead = cam.WorldToViewportPoint(you + Parking + youFace * 3f);
            Vector2 way = new Vector2(ahead.x * area.width, (1f - ahead.y) * area.height) - at;
            way = way.sqrMagnitude > 0.5f ? way.normalized : Vector2.up * -1f;
            Vector2 side = new(-way.y, way.x);
            Dot(at, 15f, UiStyle.Ink);
            Dot(at, 12.5f, UiStyle.Paper);
            Vector2 tip = at + way * 9f, l = at - way * 6f + side * 6.5f, r = at - way * 6f - side * 6.5f, notch = at - way * 2.5f;
            UiStyle.Line(tip, l, UiStyle.Coral, 4.5f);
            UiStyle.Line(tip, r, UiStyle.Coral, 4.5f);
            UiStyle.Line(l, notch, UiStyle.Coral, 4.5f);
            UiStyle.Line(r, notch, UiStyle.Coral, 4.5f);
            Dot(at, 2.5f, UiStyle.Coral);
            UiStyle.Callout(at + new Vector2(13f, -9f), at + new Vector2(40f, -34f), "you", UiStyle.Coral, UiStyle.Large + 4);
            taken.Add(new Rect(at.x - 16f, at.y - 16f, 90f, 32f));
        }

        /// <summary>The names of the chambers you've found, where there's room for them.</summary>
        private void Places(Rect area)
        {
            foreach (Piece p in pieces)
            {
                if (!p.Chamber || !p.Seen) continue;
                string name = Explored.NameOf(zone, p.Name);
                if (name == null || !Spot(p.Centre, area, out Vector2 at)) continue;
                Name(name, at - new Vector2(0f, 10f), area, onlyIfFree: true);
            }
        }

        /// <summary>A name under a mark, kept off the edges. <paramref name="onlyIfFree"/>: not where something else already is.</summary>
        private void Name(string text, Vector2 top, Rect area, bool onlyIfFree = false)
        {
            if (string.IsNullOrEmpty(text)) return;
            var label = new GUIContent(text);
            Vector2 size = placeStyle.CalcSize(label) + new Vector2(12f, 4f);
            var r = new Rect(Mathf.Clamp(top.x - size.x * 0.5f, 2f, area.width - size.x - 2f), Mathf.Clamp(top.y, 2f, area.height - size.y - 2f), size.x, size.y);
            foreach (Rect t in taken) if (t.Overlaps(r) && onlyIfFree) return;
            // The same name twice (a chamber and its statue): once is enough.
            if (onlyIfFree && said.Contains(text)) return;
            said.Add(text);
            taken.Add(r);
            UiStyle.Rounded(r, new Color(UiStyle.Paper.r, UiStyle.Paper.g, UiStyle.Paper.b, 0.86f), 6f);
            GUI.Label(r, label, placeStyle);
        }

        private readonly HashSet<string> said = new();

        private void LateUpdate() => said.Clear();

        private static void Dot(Vector2 at, float r, Color c) => UiStyle.Rounded(new Rect(at.x - r, at.y - r, r * 2f, r * 2f), c, r);

        private void Styles()
        {
            if (placeStyle != null) return;
            placeStyle = UiStyle.Label(UiStyle.Small, UiStyle.Ink, TextAnchor.MiddleCenter, bold: true);
            handStyle = UiStyle.Lettering(UiStyle.Large + 4, UiStyle.Ink);
        }
    }
}
