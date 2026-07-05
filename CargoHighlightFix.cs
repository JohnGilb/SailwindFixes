using HarmonyLib;
using UnityEngine;

namespace ZorkFixes
{
    [HarmonyPatch(typeof(GoPointer), "DoRaycast")]
    public static class CargoHighlightFix
    {
        private static bool IsCargo(PickupableItem item)
        {
            if (item == null) return false;
            if (item is ShipItemCrate) return true;
            if (item.GetComponent<Good>() != null) return true;
            if (item is ShipItem shipItem)
            {
                if (shipItem.IsBulk()) return true;
                if (shipItem.category == TransactionCategory.mission) return true;
                
                string nameLower = (shipItem.name ?? "").ToLower();
                if (nameLower.Contains("barrel") || nameLower.Contains("keg") || nameLower.Contains("crate") || nameLower.Contains("package") || nameLower.Contains("parcel"))
                {
                    return true;
                }
            }
            return false;
        }

        [HarmonyPostfix]
        public static void Postfix(GoPointer __instance)
        {
            PickupableItem held = __instance.GetHeldItem();
            if (held != null && IsCargo(held))
            {
                var pointedAtButtonField = AccessTools.Field(typeof(GoPointer), "pointedAtButton");
                if (pointedAtButtonField == null) return;
                
                GoPointerButton pointedAt = (GoPointerButton)pointedAtButtonField.GetValue(__instance);
                if (pointedAt != null)
                {
                    // Suppress highlight on other pickupable/ship items
                    if (pointedAt is PickupableItem || pointedAt.GetComponent<PickupableItem>() != null)
                    {
                        pointedAt.ForceUnlook();
                        pointedAtButtonField.SetValue(__instance, null);
                        
                        var currentLookDistanceField = AccessTools.Field(typeof(GoPointer), "currentLookDistance");
                        if (currentLookDistanceField != null)
                        {
                            currentLookDistanceField.SetValue(__instance, 0f);
                        }
                    }
                }
            }
        }
    }
}
