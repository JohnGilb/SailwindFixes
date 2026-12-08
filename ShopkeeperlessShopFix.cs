using HarmonyLib;
using System.Collections.Generic;
using UnityEngine;

namespace ZorkFixes
{
    /// <summary>
    /// Sailwind 1.0 made a shopkeeper claim only one ShopArea (ShopArea.OnTriggerEnter now skips a keeper whose
    /// HasShop() is true). Where one keeper stands in two overlapping shop areas, as at Gold Rock's market, the
    /// second area is left with no keeper: its items show no price and clicking to buy them throws a
    /// NullReferenceException in ShipItem.OnAltActivate, so they can't be bought.
    /// These patches give such an area the keeper anyway, as 0.41 did, without moving the keeper's own shop.
    /// </summary>
    internal static class ShopkeeperlessShop
    {
        internal static readonly AccessTools.FieldRef<ShopArea, Shopkeeper> Keeper =
            AccessTools.FieldRefAccess<ShopArea, Shopkeeper>("keeper");
        internal static readonly AccessTools.FieldRef<ShipItem, ShopArea> ItemShopArea =
            AccessTools.FieldRefAccess<ShipItem, ShopArea>("shopArea");

        internal static void Adopt(ShopArea area, Shopkeeper keeper)
        {
            Keeper(area) = keeper;
            Plugin.Log.LogInfo("ZorkFixes: shop area '" + area.name + "' had no shopkeeper; sharing '" + keeper.name + "'.");
        }
    }

    [HarmonyPatch(typeof(ShopArea), "OnTriggerEnter")]
    public static class ShopAreaAdoptKeeperPatch
    {
        [HarmonyPostfix]
        public static void Postfix(ShopArea __instance, Collider other)
        {
            if (ShopkeeperlessShop.Keeper(__instance) != null)
                return;
            Shopkeeper keeper = other.GetComponent<Shopkeeper>();
            if (keeper != null)
                ShopkeeperlessShop.Adopt(__instance, keeper);
        }
    }

    /// <summary>
    /// Catches areas whose trigger events already fired before the fix was loaded (a hot reload): every few
    /// seconds a keeperless area looks for a shopkeeper standing inside its bounds.
    /// </summary>
    [HarmonyPatch(typeof(ShopArea), "Update")]
    public static class ShopAreaKeeperSweepPatch
    {
        private static readonly Dictionary<ShopArea, float> NextCheck = new Dictionary<ShopArea, float>();

        [HarmonyPostfix]
        public static void Postfix(ShopArea __instance)
        {
            if (ShopkeeperlessShop.Keeper(__instance) != null)
                return;
            float now = Time.time;
            if (NextCheck.TryGetValue(__instance, out float next) && now < next)
                return;
            NextCheck[__instance] = now + 3f;
            if (NextCheck.Count > 256)
                NextCheck.Clear();

            Collider area = __instance.GetComponent<Collider>();
            if (area == null)
                return;
            Bounds b = area.bounds;
            Shopkeeper best = null;
            float bestDist = float.MaxValue;
            foreach (Collider c in Physics.OverlapBox(b.center, b.extents, Quaternion.identity, ~0, QueryTriggerInteraction.Collide))
            {
                Shopkeeper k = c.GetComponent<Shopkeeper>();
                if (k == null)
                    continue;
                float d = (k.transform.position - b.center).sqrMagnitude;
                if (d < bestDist)
                {
                    best = k;
                    bestDist = d;
                }
            }
            if (best != null)
                ShopkeeperlessShop.Adopt(__instance, best);
        }
    }

    /// <summary>
    /// Shopkeeper.SellItem only takes the item off its own shop's list; take it off the shared area's list too.
    /// </summary>
    [HarmonyPatch(typeof(Shopkeeper), "SellItem")]
    public static class ShopkeeperSellFromSharedAreaPatch
    {
        [HarmonyPostfix]
        public static void Postfix(ShipItem item)
        {
            ShopArea area = item != null ? ShopkeeperlessShop.ItemShopArea(item) : null;
            if (area != null)
                area.itemsForSale.Remove(item);
        }
    }
}
