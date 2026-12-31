namespace Lysogenic.Game
{
    /// <summary>Whether an organ's finale is under way: the cough, the heart's beats, the acid and the rest of the ways out.</summary>
    public static class Finale
    {
        public static bool Running =>
            (LungsCough.Current != null && LungsCough.Current.State is LungsCough.Phase.Warning or LungsCough.Phase.Coughing)
            || (HeartRun.Current != null && HeartRun.Current.State == HeartRun.Phase.Running)
            || (StomachRun.Current != null && StomachRun.Current.State == StomachRun.Phase.Running)
            || (GutRun.Current != null && GutRun.Current.State == GutRun.Phase.Running)
            || (LiverRun.Current != null && LiverRun.Current.State == LiverRun.Phase.Running)
            || (KidneyRun.Current != null && KidneyRun.Current.State == KidneyRun.Phase.Running)
            || (BrainRun.Current != null && BrainRun.Current.State == BrainRun.Phase.Running);
    }
}
