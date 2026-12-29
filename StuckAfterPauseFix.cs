using HarmonyLib;
using UnityEngine;

namespace ZorkFixes
{
    /// <summary>
    /// Keeps the player able to walk when something pushes them while the game is paused.
    /// OVRPlayerController turns any push into speed by dividing it by the frame's time, which is zero while paused. The
    /// speed becomes infinite, then "not a number", and stays that way: the movement keys are dead until a restart.
    /// Food and water are drained by how far the player moves, so they stop being numbers too, and are saved like that.
    /// </summary>
    [HarmonyPatch(typeof(OVRPlayerController), "UpdateController")]
    public static class StuckAfterPauseFix
    {
        private static float _lastLogged = float.NegativeInfinity;

        [HarmonyPrefix]
        public static void Prefix(Vector3 ___MoveThrottle, out Vector3 __state) => __state = ___MoveThrottle;

        // Runs before PlayerNeeds reads outLastMovement in LateUpdate.
        [HarmonyPostfix]
        public static void Postfix(OVRPlayerController __instance, ref Vector3 ___MoveThrottle, Vector3 __state)
        {
            if (IsFinite(___MoveThrottle) && IsFinite(__instance.outLastMovement))
                return;
            ___MoveThrottle = IsFinite(__state) ? __state : Vector3.zero;
            if (!IsFinite(__instance.outLastMovement))
                __instance.outLastMovement = Vector3.zero;
            // Something that keeps pushing does so every frame.
            if (Time.unscaledTime - _lastLogged < 10f)
                return;
            _lastLogged = Time.unscaledTime;
            Plugin.Log.LogInfo("Stuck after pause: the player was pushed while the game was paused; their speed was put back.");
        }

        internal static bool IsFinite(Vector3 v) => IsFinite(v.x) && IsFinite(v.y) && IsFinite(v.z);

        private static bool IsFinite(float f) => !float.IsNaN(f) && !float.IsInfinity(f);
    }

    /// <summary>
    /// Repairs a save made while the player was stuck. The game itself sets food and water that are not numbers to 100,
    /// but only after the bars have read them, and a bar whose length is not a number stays empty until a restart.
    /// </summary>
    [HarmonyPatch(typeof(SaveLoadManager), "LoadNeeds")]
    public static class StuckAfterPauseFix_LoadNeeds
    {
        [HarmonyPostfix]
        public static void Postfix()
        {
            if (!float.IsNaN(PlayerNeeds.food) && !float.IsNaN(PlayerNeeds.water))
                return;
            if (float.IsNaN(PlayerNeeds.food))
                PlayerNeeds.food = 100f;
            if (float.IsNaN(PlayerNeeds.water))
                PlayerNeeds.water = 100f;
            Plugin.Log.LogInfo("Stuck after pause: the save's food or water was not a number; set to 100, as the game does.");
        }
    }
}
