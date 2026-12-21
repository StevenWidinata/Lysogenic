using Lysogenic.Progression;
using UnityEngine;

namespace Lysogenic.Audio
{
    /// <summary>Sounds for things the game announces to anyone listening (gems caught, levels gained), hooked up once.</summary>
    public static class GameSounds
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Hook()
        {
            // The events are cleared on each start (SubsystemRegistration), so this joins them fresh every time.
            ExpDrops.Collected += _ => Sound.Play(Sfx.Gem, 0.45f);
            Experience.LevelledUp += _ => Sound.Play(Sfx.LevelUp, 0.75f);
            Sound.Preload();
        }
    }
}
