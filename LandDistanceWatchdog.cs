using HarmonyLib;
using UnityEngine;

namespace ZorkFixes
{
    /// <summary>
    /// Restarts the game's land distance tracker when its measuring coroutine has died.
    /// The coroutine loops over the island list one island per frame. If the list changes under it (Terra Incognita
    /// adds islands while a save loads), it throws before clearing "updating", and the tracker never measures again.
    /// GameState.distanceToLand then stays at 999999, so every port gets the open ocean's swell and wind.
    /// </summary>
    [HarmonyPatch(typeof(IslandDistanceTracker), "Update")]
    public static class LandDistanceWatchdog
    {
        private const int MinStuckFrames = 300;
        private const int MaxWarnings = 3;

        private static IslandDistanceTracker _tracker;
        private static int _framesUpdating;
        private static int _restarts;

        [HarmonyPostfix]
        public static void Postfix(IslandDistanceTracker __instance, ref bool ___updating, ref float ___cooldownTimer)
        {
            if (_tracker != __instance)
            {
                _tracker = __instance;
                _framesUpdating = 0;
                _restarts = 0;
            }

            if (!___updating)
            {
                _framesUpdating = 0;
                return;
            }

            // A healthy pass takes one frame per island, so allow several times that before calling it dead.
            // Being wrong is harmless: two passes overlap for a moment and both write the same distance.
            _framesUpdating++;
            if (_framesUpdating < Mathf.Max(MinStuckFrames, __instance.islands.Count * 3))
                return;

            _framesUpdating = 0;
            ___updating = false;
            ___cooldownTimer = 0f; // measure again on the next frame

            // Something that breaks every pass would otherwise fill the log.
            _restarts++;
            if (_restarts <= MaxWarnings)
            {
                Plugin.Log.LogWarning("Land distance tracker was stuck (distance to land " + GameState.distanceToLand +
                    "); restarted it." + (_restarts == MaxWarnings ? " Further restarts won't be logged." : ""));
            }
        }
    }
}
