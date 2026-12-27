using Lysogenic.Audio;
using Lysogenic.Infection;
using Lysogenic.World;
using UnityEngine;

namespace Lysogenic.Immune
{
    /// <summary>
    /// The gut's boss (Phase 27.4): a Paneth cell. In a real gut these sit at the bottom of the crypts, packed with
    /// grains of germ-killing proteins, and keep the bacteria in order. In its room:
    /// <list type="bullet">
    /// <item><b>Lunge</b>: a line shows where.</item>
    /// <item><b>Weed</b>: it swells, then sprays the whole room. Among the Squatters you're safe, but that patch dies
    /// for it and the Locals grow in. Phages win patches back.</item>
    /// <item><b>Mow</b> (stage 3): it sprays while it's still warning, and then lunges at where you hid.</item>
    /// </list>
    /// </summary>
    public sealed class Gardener : Boss
    {
        public const string Id = "gardener";
        public const string SpraySource = "The Gardener's spray";

        [Tooltip("The cloud: a sphere a metre across, scaled up as it spreads.")]
        [SerializeField] private Transform cloud;

        private GardenerMath.Move move;
        private float reach = -1f;
        private bool sprayed, hitYou;
        private Vector3 sprayFrom;

        /// <summary>The Gardener, if it's the boss here.</summary>
        public static new Gardener Current => Boss.Current as Gardener;

        public override string SaveId => Id;
        public override string Title => "The Gardener";
        public override string Name => "the Gardener";
        public override int RewardMaterial => GardenerMath.RewardMaterial;
        public override string NotebookPage => NotebookCatalog.GardenerPage;
        public override string AfterBeaten => "Nobody keeps the bacteria in order now.";
        public override DustKeeperMath.Move Pose => move == GardenerMath.Move.Weed ? DustKeeperMath.Move.Breath : DustKeeperMath.Move.Lunge;

        public GardenerMath.Move CurrentMove => move;
        /// <summary>The spray is crossing the room.</summary>
        public bool Spraying => reach >= 0f;
        private bool Lunges => move != GardenerMath.Move.Weed;
        /// <summary>A spray is still to come in this warning.</summary>
        private bool SprayComing => IsWarning && move != GardenerMath.Move.Lunge && !sprayed;

        /// <summary>Seconds until it strikes.</summary>
        public float TimeLeft => IsWarning ? Mathf.Max(0f, GardenerMath.WarnSeconds(move) - ModeTime) : 0f;

        public override float AttackLength => Lunges && !SprayComing ? lungeDistance : 0f;
        public override float WarnProgress => IsWarning ? Mathf.Clamp01(ModeTime / GardenerMath.WarnSeconds(move)) : 0f;
        public override bool AimLocked => IsWarning && Lunges && TimeLeft <= GardenerMath.LockSeconds;
        public override float LookSwell => 1f + (SprayComing ? 0.2f * Mathf.Clamp01(ModeTime / GardenerMath.MowSprayAt) : 0f);

        public void ConfigureCloud(Transform view)
        {
            cloud = view;
            if (cloud != null) cloud.gameObject.SetActive(false);
        }

        /// <summary>Tests and tuning: how near it starts to warn, how far it lunges and how long it stalls.</summary>
        public void ConfigureLunge(float range, float distance, float stall)
        {
            lungeRange = range;
            lungeDistance = distance;
            stallTime = stall;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            EndSpray();
        }

        protected override void PickMove(int index)
        {
            move = GardenerMath.MoveFor(Stage, index);
            sprayed = false;
        }

        protected override void CallOff() => sprayed = true;

        protected override void Warn(float dt)
        {
            Stop(dt);
            ImmuneTarget player = ImmuneTarget.Current;
            if (!AimLocked && player != null && player.Visibility > 0f) AimAt(player.transform.position);
            Face(aim, dt, 10f);
            if (move == GardenerMath.Move.Mow && !sprayed && ModeTime >= GardenerMath.MowSprayAt) Spray();
            if (TimeLeft > 0f) return;
            if (Lunges) { StartLunge(); return; }
            Spray();
            SetMode(Mode.Lunge);
        }

        protected override void Strike(float dt)
        {
            if (Lunges) { LungeAlong(dt); return; }
            Stop(dt);
            if (!Spraying) StartStall();
        }

        private void Spray()
        {
            sprayed = true;
            hitYou = false;
            reach = 0f;
            sprayFrom = transform.position;
            Sound.PlayNear(Sfx.Slam, sprayFrom, 1f, 70f);
        }

        /// <summary>The cloud spreads whatever else it's doing: a mow lunges behind it.</summary>
        private void LateUpdate()
        {
            if (!Spraying) return;
            if (IsPopped) { EndSpray(); return; }
            reach += GardenerMath.SpraySpeed * Time.deltaTime;
            float full = arenaRadius * 2f;
            if (cloud != null)
            {
                cloud.gameObject.SetActive(true);
                cloud.position = sprayFrom;
                cloud.localScale = Vector3.one * (2f * Mathf.Min(reach, full));
            }
            ImmuneTarget you = ImmuneTarget.Current;
            if (!hitYou && you != null && PlayerInArena && (you.transform.position - sprayFrom).magnitude <= reach)
            {
                hitYou = true;
                GutCrowd shelter = GutCrowd.At(you.transform.position, GutCrowd.Side.Squatters);
                if (shelter != null) shelter.WipeOut();
                else you.Strike(GardenerMath.SprayDamage, SpraySource, sprayFrom, 8f);
            }
            if (reach > full + GardenerMath.SpraySpeed * GardenerMath.SprayFade) EndSpray();
        }

        private void EndSpray()
        {
            reach = -1f;
            if (cloud != null) cloud.gameObject.SetActive(false);
        }

        public override bool ThreatensPerfectDodge(Vector3 at)
        {
            if (!Lunges) return false;
            if (IsWarning) return TimeLeft <= perfectWindow && OnTheLine(at, 3f);
            if (IsStriking) return (at - transform.position).sqrMagnitude < Sq(bodyRadius + 3f) && OnTheLine(at, 2.5f);
            return false;
        }

        public override string MoveHint()
        {
            if (IsBeaten) return null;
            if (SprayComing) return move == GardenerMath.Move.Mow
                ? "<b>It's about to spray, then lunge: hide among the Squatters, then get out!</b>"
                : "<b>It's about to spray the room: get in among the Squatters!</b>";
            if (move == GardenerMath.Move.Mow && IsWarning) return "<b>It saw where you hid. Dodge!</b>";
            return null;
        }
    }
}
