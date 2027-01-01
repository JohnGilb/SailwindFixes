using HarmonyLib;
using UnityEngine;

namespace ZorkFixes
{
    /// <summary>
    /// The game feels for the ground with a short ray straight down from a sensor at each end of the ship, and takes
    /// whatever it meets for the sea bed, the ship's own parts included. The bilge water is one of them, and at sleep
    /// speed its physics body runs up to a metre or more ahead of the drawn ship, which the sensors go by. The game's
    /// own ships have their sensors well below it, but a ship added by a mod can have them close to it (The Starling
    /// 0.18.9 has them just above): then she runs aground in open water, which wakes you soon after you fall asleep.
    /// The ship's own parts are looked through here, and ground beneath them still counts.
    /// </summary>
    // A postfix, because RadFixes replaces the method with one that has the same flaw.
    [HarmonyPatch(typeof(BoatImpactSounds), "IsScraping")]
    public static class FalseGroundingFix
    {
        private const float Reach = 0.2f; // the game's own
        private const int PlayerHullLayer = 12; // never ground, as the game has it

        private static readonly RaycastHit[] Hits = new RaycastHit[16];

        [HarmonyPostfix]
        public static void Postfix(Transform pos, Rigidbody ___boat, ref Collider __result)
        {
            if (__result && ___boat && __result.transform.IsChildOf(___boat.transform))
                __result = GroundBelow(pos.position, ___boat.transform);
        }

        /// <summary>What the game's ray would meet if the ship's own parts weren't there.</summary>
        private static Collider GroundBelow(Vector3 from, Transform ship)
        {
            Collider nearest = null;
            float distance = float.MaxValue;
            int count = Physics.RaycastNonAlloc(from, Vector3.down, Hits, Reach);
            for (int i = 0; i < count; i++)
            {
                Collider hit = Hits[i].collider;
                if (Hits[i].distance >= distance || hit.transform.IsChildOf(ship))
                    continue;
                nearest = hit;
                distance = Hits[i].distance;
            }
            return nearest && nearest.gameObject.layer != PlayerHullLayer ? nearest : null;
        }
    }
}
