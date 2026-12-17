using HarmonyLib;
using UnityEngine;

namespace ZorkFixes
{
    /// <summary>
    /// Since 1.0 the game takes the player off the ship when their view leaves the ship's small embark collider while
    /// FPS is under 30 (a guard against being carried along by a ship they have stepped off). Sleep's time warp drags
    /// FPS down, and on a heeling ship a low bed can carry the view just outside that collider, so a sleeping player is
    /// put off the ship and the ship stops dead until they wake. Asleep or in bed, the player cannot have stepped off:
    /// leave the collider as the game does, but stay aboard.
    /// </summary>
    [HarmonyPatch(typeof(PlayerEmbarkerNew), "ObserverTriggerExit")]
    public static class SleepDisembarkFix
    {
        [HarmonyPrefix]
        public static bool Prefix(Collider other, ref Collider ___currentSmallCol)
        {
            if (!(GameState.inBed || GameState.sleeping) || other == null || other != ___currentSmallCol)
                return true;

            ___currentSmallCol = null;
            Plugin.Log.LogDebug("ZorkFixes: left the small embark collider in bed; staying aboard (FPS " + CurrentFPS.fps + ").");
            return false;
        }
    }
}
