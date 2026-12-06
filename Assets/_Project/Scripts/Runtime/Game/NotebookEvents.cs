using Lysogenic.Immune;
using Lysogenic.Infection;
using UnityEngine;

namespace Lysogenic.Game
{
    /// <summary>
    /// Fills in the notebook pages that can't be scanned, the first time each one happens to you: an antibody sticks,
    /// a cell sends out the interferon alarm, the fever starts, the host coughs. Only during play, so loading a save
    /// never adds anything.
    /// </summary>
    public sealed class NotebookEvents : MonoBehaviour
    {
        private void OnEnable()
        {
            HostCell.AlarmRaised += OnAlarm;
            LungsCough.Started += OnCough;
        }

        private void OnDisable()
        {
            HostCell.AlarmRaised -= OnAlarm;
            LungsCough.Started -= OnCough;
        }

        private static bool Playing => GameSession.Current != null && GameSession.Current.State == GameSession.Mode.Playing;

        private static void OnAlarm(HostCell cell)
        {
            if (Playing) Encyclopedia.Learn(NotebookCatalog.Interferon);
        }

        private static void OnCough(LungsCough cough)
        {
            if (Playing) Encyclopedia.Learn(NotebookCatalog.Cough);
        }

        private void Update()
        {
            if (!Playing) return;
            if (ImmuneTarget.Current != null && ImmuneTarget.Current.Stuck > 0 && !Encyclopedia.IsKnown(NotebookCatalog.Antibodies))
                Encyclopedia.Learn(NotebookCatalog.Antibodies);
            if (BodyClock.Current != null && BodyClock.Current.Stage >= BodyStage.Fever && !Encyclopedia.IsKnown(NotebookCatalog.Fever))
                Encyclopedia.Learn(NotebookCatalog.Fever);
        }
    }
}
