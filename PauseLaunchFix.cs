using HarmonyLib;
using UnityEngine;

namespace ZorkFixes
{
    // After a pause the player's ship can be thrown into the air, or drop from it. Two faults in the game add up:
    //  1. BoatMass sets the ship's mass and centre of mass every frame, paused or not. Each time, physics works the
    //     body's pose out again and rounds it, so the body creeps away while the ship on screen stays put: metres in
    //     a few minutes, more the longer the pause.
    //  2. BoatPhysicsSwitcher puts the ship back on resuming by giving the transform the position it already has.
    //     If interpolation is still off at that first physics step, that does nothing, and the ship jumps to her body.

    /// <summary>
    /// Leaves the ship's mass alone while the game is paused: most of the drift. The mooring ropes (RopeEffect turns their
    /// ends every frame) still move her a little, which ResumePositionFix makes good.
    /// </summary>
    [HarmonyPatch(typeof(BoatMass), "Update")]
    public static class PausedMassFix
    {
        [HarmonyPrefix]
        public static bool Prefix() => Time.timeScale != 0f;
    }

    /// <summary>Puts the ship's physics body back as well when the game resumes, whatever moved it.</summary>
    [HarmonyPatch(typeof(BoatPhysicsSwitcher), "FixedUpdate")]
    public static class ResumePositionFix
    {
        [HarmonyPrefix]
        public static void Prefix(BoatPhysicsSwitcher __instance, out bool __state) => __state = __instance.paused;

        // The game clears "paused" in the step in which it puts the ship back.
        [HarmonyPostfix]
        public static void Postfix(BoatPhysicsSwitcher __instance, Rigidbody ___body, bool __state)
        {
            if (!__state || __instance.paused)
                return;
            ___body.position = __instance.transform.position;
            ___body.rotation = __instance.transform.rotation;
        }
    }
}
