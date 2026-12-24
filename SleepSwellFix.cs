using Crest;
using HarmonyLib;
using UnityEngine;

namespace ZorkFixes
{
    /// <summary>
    /// Eases the swell down as the player falls asleep, and back up as they wake.
    /// The game keeps the swell at a quarter of its height while GameState.eyesFullyClosed is set, but switches it in a
    /// single update, at the same moment sleep's 16x speed and long physics steps begin. A ship on a big wave has the
    /// water vanish from under her, and the ocean reads the jump as water rushing down, which drags her under: her rails
    /// go metres deep and the bilge can fill in one frame.
    /// The game sets GameState.sleeping 3 s before the speed-up, so there is time to be at a quarter by then.
    /// </summary>
    [HarmonyPatch(typeof(OceanUpdaterCrest), "DCTInertiaUpdate")]
    public static class SleepSwellFix
    {
        // The game's own multiplier (OceanUpdaterCrest.DCTInertiaUpdate).
        internal const float AsleepSwell = 0.25f;
        // Done before the speed-up at 3 s, with time for Crest's water readings (a few frames late) to catch up.
        internal const float FallAsleepSeconds = 2.5f;
        // As long as the screen takes to fade back in.
        internal const float WakeSeconds = 5f;
        // The first frame after waking still spans a second or more of sleep's fast time: don't rise by all of it at once.
        internal const float MaxWakeStep = 0.1f;

        private static float _swell = 1f;

        /// <summary>The swell's multiplier after this much more game time.</summary>
        internal static float Ease(float swell, bool sleeping, float seconds)
        {
            const float range = 1f - AsleepSwell;
            return sleeping
                ? Mathf.MoveTowards(swell, AsleepSwell, range / FallAsleepSeconds * seconds)
                : Mathf.MoveTowards(swell, 1f, range / WakeSeconds * Mathf.Min(seconds, MaxWakeStep));
        }

        // The game has just set both swells' weights afresh, its own multiplier included: swap that for the eased one.
        [HarmonyPostfix]
        public static void Postfix(ShapeGerstnerBatched[] ___inertiaWaves)
        {
            _swell = Ease(_swell, GameState.sleeping, Time.deltaTime);
            float games = GameState.eyesFullyClosed ? AsleepSwell : 1f;
            if (_swell == games)
                return;
            foreach (ShapeGerstnerBatched waves in ___inertiaWaves)
                waves._weight *= _swell / games;
        }
    }
}
