using HarmonyLib;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace ZorkFixes
{
    /// <summary>
    /// The game locks a chip log's float to its reel only once the chip log is sold. While a save loads, every shop that
    /// exists is stocked, however far off. The game's own far shops are not loaded then, but the shops of islands added by
    /// mods can be, and far land is sunk by up to kilometres. The float's lift grows with the cube of its depth, so it is
    /// thrown out to an enormous distance (3e18 m was seen), and one such body is enough to make the game's raycasts below
    /// y = 0 miss everything movable: items have no highlight and can't be clicked, on and off with the waves.
    /// An unsold chip log keeps its float locked instead.
    /// </summary>
    [HarmonyPatch]
    public static class ShopChipLogFix
    {
        // OnLoad comes at the end of the frame the item is made in, before physics can move the float. ExtraLateUpdate
        // keeps it on the reel. It isn't called on an item that is switched off, as far ones can be, so a float that was
        // thrown before this fix was turned on may only come back after a reload.
        [HarmonyTargetMethods]
        private static IEnumerable<MethodBase> Targets()
        {
            yield return AccessTools.DeclaredMethod(typeof(ShipItemChipLog), nameof(ShipItemChipLog.OnLoad));
            yield return AccessTools.DeclaredMethod(typeof(ShipItemChipLog), nameof(ShipItemChipLog.ExtraLateUpdate));
        }

        [HarmonyPostfix]
        public static void Postfix(ShipItemChipLog __instance, Rigidbody ___bobberBody, Vector3 ___initialBobberPos)
        {
            if (__instance.sold || !___bobberBody) return; // once sold, the game does this itself
            if (!___bobberBody.isKinematic) ___bobberBody.isKinematic = true;
            Transform reel = __instance.transform;
            ___bobberBody.transform.SetPositionAndRotation(reel.TransformPoint(___initialBobberPos), reel.rotation);
        }
    }
}
