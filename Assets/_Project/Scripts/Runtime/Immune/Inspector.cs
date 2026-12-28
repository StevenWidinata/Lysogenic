using Lysogenic.Audio;
using Lysogenic.Infection;
using Lysogenic.World;
using UnityEngine;

namespace Lysogenic.Immune
{
    /// <summary>
    /// The liver's boss (Phase 28.3): a Kupffer cell. In a real liver these macrophages sit in the blood channels and
    /// check everything that comes in from the gut. In its room:
    /// <list type="bullet">
    /// <item><b>Lunge</b>: a line shows where.</item>
    /// <item><b>Inspect</b>: a food appears over its head, then it looks the whole room over. Dressed as that food
    /// (<see cref="FoodCoat"/>) you pass, and it keeps the food. Anyone else loses a plate.</item>
    /// <item><b>Frisk</b> (stage 3): it looks while it's still warning, and then lunges at you.</item>
    /// </list>
    /// </summary>
    public sealed class Inspector : Boss
    {
        public const string Id = "inspector";
        public const string LookSource = "The Inspector";

        [Tooltip("The light of its look: a sphere a metre across, scaled up as it spreads.")]
        [SerializeField] private Transform cloud;

        [Tooltip("What it asks for, shown over its head, in the order of the nutrients.")]
        [SerializeField] private Transform[] signs;

        private InspectorMath.Move move;
        private int inspections;
        private float reach = -1f;
        private bool looked, hitYou;
        private Vector3 lookFrom;

        /// <summary>The Inspector, if it's the boss here.</summary>
        public static new Inspector Current => Boss.Current as Inspector;

        public override string SaveId => Id;
        public override string Title => "The Inspector";
        public override string Name => "the Inspector";
        public override int RewardMaterial => InspectorMath.RewardMaterial;
        public override string NotebookPage => NotebookCatalog.InspectorPage;
        public override string AfterBeaten => "Nobody checks what comes into the liver now.";
        public override DustKeeperMath.Move Pose => move == InspectorMath.Move.Inspect ? DustKeeperMath.Move.Breath : DustKeeperMath.Move.Lunge;

        public InspectorMath.Move CurrentMove => move;
        /// <summary>The food it wants to see this time.</summary>
        public FoodChest.Nutrient Asks => InspectorMath.AsksFor(inspections);
        private bool Passes => FoodCoat.Worn == Asks;
        /// <summary>Its look is crossing the room.</summary>
        public bool Looking => reach >= 0f;
        private bool Lunges => move != InspectorMath.Move.Inspect;
        /// <summary>A look is still to come in this warning.</summary>
        private bool LookComing => IsWarning && move != InspectorMath.Move.Lunge && !looked;

        /// <summary>Seconds until it strikes.</summary>
        public float TimeLeft => IsWarning ? Mathf.Max(0f, InspectorMath.WarnSeconds(move) - ModeTime) : 0f;

        public override float AttackLength => Lunges && !LookComing ? lungeDistance : 0f;
        public override float WarnProgress => IsWarning ? Mathf.Clamp01(ModeTime / InspectorMath.WarnSeconds(move)) : 0f;
        public override bool AimLocked => IsWarning && Lunges && TimeLeft <= InspectorMath.LockSeconds;
        public override float LookSwell => 1f + (LookComing ? 0.2f * Mathf.Clamp01(ModeTime / InspectorMath.FriskLookAt) : 0f);

        public void ConfigureCloud(Transform view, Transform[] asks)
        {
            signs = asks;
            foreach (Transform s in signs) s.gameObject.SetActive(false);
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
            EndLook();
        }

        protected override void PickMove(int index)
        {
            move = InspectorMath.MoveFor(Stage, index);
            if (move != InspectorMath.Move.Lunge) inspections++;
            looked = false;
        }

        protected override void CallOff() => looked = true;

        protected override void Warn(float dt)
        {
            Stop(dt);
            ImmuneTarget player = ImmuneTarget.Current;
            if (!AimLocked && player != null && player.Visibility > 0f) AimAt(player.transform.position);
            Face(aim, dt, 10f);
            if (move == InspectorMath.Move.Frisk && !looked && ModeTime >= InspectorMath.FriskLookAt) LookOver();
            if (TimeLeft > 0f) return;
            if (Lunges) { StartLunge(); return; }
            LookOver();
            SetMode(Mode.Lunge);
        }

        protected override void Strike(float dt)
        {
            if (Lunges) { LungeAlong(dt); return; }
            Stop(dt);
            if (!Looking) StartStall();
        }

        private void LookOver()
        {
            looked = true;
            hitYou = false;
            reach = 0f;
            lookFrom = transform.position;
            Sound.PlayNear(Sfx.Slam, lookFrom, 1f, 70f);
        }

        /// <summary>The light spreads whatever else it's doing: a frisk lunges behind it.</summary>
        private void LateUpdate()
        {
            for (int i = 0; i < signs.Length; i++)
            {
                bool show = LookComing && !IsPopped && i == (int)Asks;
                if (signs[i].gameObject.activeSelf != show) signs[i].gameObject.SetActive(show);
                if (show) signs[i].SetPositionAndRotation(transform.position + Vector3.up * (bodyRadius + 2.2f), Quaternion.Euler(0f, Time.time * 90f, 0f));
            }
            if (!Looking) return;
            if (IsPopped) { EndLook(); return; }
            reach += InspectorMath.LookSpeed * Time.deltaTime;
            float full = arenaRadius * 2f;
            if (cloud != null)
            {
                cloud.gameObject.SetActive(true);
                cloud.position = lookFrom;
                cloud.localScale = Vector3.one * (2f * Mathf.Min(reach, full));
            }
            ImmuneTarget you = ImmuneTarget.Current;
            if (!hitYou && you != null && PlayerInArena && (you.transform.position - lookFrom).magnitude <= reach)
            {
                hitYou = true;
                if (Passes) FoodCoat.Use();
                else you.Strike(InspectorMath.LookDamage, LookSource, lookFrom, 8f);
            }
            if (reach > full + InspectorMath.LookSpeed * InspectorMath.LookFade) EndLook();
        }

        private void EndLook()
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
            if (LookComing) return move == InspectorMath.Move.Frisk
                ? $"<b>Dress as {FoodCoatMath.Name(Asks)}, then dodge!</b>"
                : Passes ? "<b>You look like what it wants. Stay dressed.</b>" : $"<b>It wants to see {FoodCoatMath.Name(Asks)}. Swim into some!</b>";
            if (move == InspectorMath.Move.Frisk && IsWarning) return "<b>It's coming for you anyway. Dodge!</b>";
            return null;
        }
    }
}
