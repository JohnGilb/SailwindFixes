using BepInEx.Bootstrap;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace ZorkFixes
{
    // Sailwind's SaveLoadManager.DoSaveGame sets a private "busy" flag when it starts and clears it only on its last
    // line. If anything in between throws (for example SaveablePrefab.PrepareSaveData on an item that was destroyed
    // without unregistering), the flag stays set and every later SaveGame call logs "not ready to save" and does
    // nothing until the game is restarted. Nothing tells the player.
    //
    // The guard:
    //  1. Before each step of the save coroutine, repairs the save list: drops destroyed items, re-homes items whose
    //     parent boat is gone, and initialises items whose Start never ran. Each repair is recorded.
    //  2. If the save still throws, clears "busy" so saving works again and records which item was being saved.
    //  3. Writes a report to disk and queues an in-game dialog with the details, for the player to send on.
    internal sealed class SaveAttempt
    {
        public readonly DateTime Started = DateTime.Now;
        public string Stage = "collecting game state";
        public bool BackupsRotated;
        public string FailedItem;
        public readonly List<string> Repairs = new List<string>();
    }

    internal static class SaveGuard
    {
        internal static readonly AccessTools.FieldRef<SaveLoadManager, bool> Busy =
            AccessTools.FieldRefAccess<SaveLoadManager, bool>("busy");
        private static readonly AccessTools.FieldRef<SaveablePrefab, int> ParentObject =
            AccessTools.FieldRefAccess<SaveablePrefab, int>("parentObject");
        private static readonly AccessTools.FieldRef<SaveablePrefab, ShipItem> Item =
            AccessTools.FieldRefAccess<SaveablePrefab, ShipItem>("item");

        internal static SaveAttempt Current;

        internal static void Repair(SaveLoadManager manager, SaveAttempt attempt)
        {
            if (!manager)
                return;
            List<SaveablePrefab> list = manager.GetCurrentPrefabs();
            if (list == null)
                return;
            SaveableObject[] objects = manager.GetCurrentObjects();

            for (int i = list.Count - 1; i >= 0; i--)
            {
                SaveablePrefab p = list[i];
                if (ReferenceEquals(p, null))
                {
                    list.RemoveAt(i);
                    attempt.Repairs.Add("Removed a null entry from the game's list of items to save.");
                    continue;
                }
                if (!p)
                {
                    list.RemoveAt(i);
                    attempt.Repairs.Add("Removed " + Describe(p) + ": the item had been destroyed but was still on the " +
                                        "game's list of items to save (it was not unregistered before it was destroyed).");
                    continue;
                }

                int parent = ParentObject(p);
                if (parent > 0 && (objects == null || parent >= objects.Length || !objects[parent]))
                {
                    ParentObject(p) = 0;
                    attempt.Repairs.Add("Re-homed " + Describe(p) + ": it was attached to boat/object #" + parent +
                                        ", which no longer exists. It will be saved at its current world position.");
                }

                if (Item(p) == null)
                {
                    try { p.Start(); } catch (Exception e) { Plugin.Log.LogWarning("SaveGuard: Start() on " + Describe(p) + " threw: " + e.Message); }
                    if (Item(p) == null)
                    {
                        list.RemoveAt(i);
                        attempt.Repairs.Add("Removed " + Describe(p) + ": it has no ShipItem component, so it cannot be saved.");
                    }
                    else
                    {
                        attempt.Repairs.Add("Initialised " + Describe(p) + ": it was registered to save before its Start() ran.");
                    }
                }
            }
        }

        internal static string Describe(SaveablePrefab p)
        {
            if (ReferenceEquals(p, null))
                return "<null>";
            var sb = new StringBuilder();
            sb.Append('\'').Append(PrefabName(p.prefabIndex)).Append("' (prefab #").Append(p.prefabIndex)
              .Append(", instance id ").Append(p.instanceId);
            if (p.currentCrateId != 0)
                sb.Append(", crate id ").Append(p.currentCrateId);
            sb.Append(", parent object #").Append(ParentObject(p));
            if (!p)
            {
                sb.Append(", destroyed)");
                return sb.ToString();
            }
            try
            {
                sb.Append(", object '").Append(p.gameObject.name).Append('\'');
                Transform root = p.transform.root;
                if (root && root != p.transform)
                    sb.Append(", under '").Append(root.name).Append('\'');
                sb.Append(", active ").Append(p.gameObject.activeInHierarchy);
            }
            catch (Exception e)
            {
                sb.Append(", <unreadable: ").Append(e.GetType().Name).Append('>');
            }
            sb.Append(')');
            return sb.ToString();
        }

        private static string PrefabName(int index)
        {
            try
            {
                GameObject[] dir = PrefabsDirectory.instance ? PrefabsDirectory.instance.directory : null;
                if (dir != null && index >= 0 && index < dir.Length && dir[index])
                    return dir[index].name;
            }
            catch { }
            return "unknown prefab";
        }

        internal static void Finished(SaveAttempt attempt, Exception error)
        {
            if (attempt == null)
                attempt = new SaveAttempt();

            if (error != null)
            {
                Plugin.Log.LogError("SaveGuard: the game failed to save while " + attempt.Stage + ". " +
                                    "Cleared the stuck save state so later saves can run.\n" + error);
                string report = BuildFailureReport(attempt, error);
                string file = WriteReport(report);
                SaveReportDialog.Enqueue(new SaveReportDialog.Entry
                {
                    Failure = true,
                    Title = "ZorkFixes: the game failed to save",
                    Summary = "Sailwind hit an error while saving, so this save did NOT happen. Your last good save is " +
                              LastGoodSaveText(attempt) + ".\n\nWithout this fix the game would silently refuse every " +
                              "save until you restarted it. ZorkFixes has reset it, so the next save should work. " +
                              "You can try saving now.\n\nPlease copy the report below and send it to the mod author " +
                              "(or to the Sailwind developer if you are not using mods that touch items).",
                    Report = report,
                    FilePath = file,
                });
            }
            else if (attempt.Repairs.Count > 0)
            {
                Plugin.Log.LogWarning("SaveGuard: repaired the save list before saving:\n  " + string.Join("\n  ", attempt.Repairs.ToArray()));
                if (!Plugin.ShowRepairNotices.Value)
                    return;
                string report = BuildRepairReport(attempt);
                string file = WriteReport(report);
                SaveReportDialog.Enqueue(new SaveReportDialog.Entry
                {
                    Failure = false,
                    Title = "ZorkFixes: a broken item was fixed before saving",
                    Summary = "Your game saved successfully. Before saving, ZorkFixes found a broken entry in the " +
                              "game's list of items to save. Without this fix the save would have failed, and so " +
                              "would every save after it until you restarted.\n\nThe game or a mod left that entry " +
                              "behind. If you can, copy the report below and send it to the mod author.",
                    Report = report,
                    FilePath = file,
                });
            }
        }

        private static string LastGoodSaveText(SaveAttempt attempt)
        {
            try
            {
                string path = attempt.BackupsRotated
                    ? SaveSlots.GetBackupPath(SaveSlots.currentSlot, 1)
                    : SaveSlots.GetCurrentSavePath();
                if (File.Exists(path))
                    return "from " + File.GetLastWriteTime(path).ToString("yyyy-MM-dd HH:mm") +
                           (attempt.BackupsRotated ? " (backup 1; the main save file may be incomplete)" : "");
            }
            catch { }
            return "unknown";
        }

        private static string BuildFailureReport(SaveAttempt attempt, Exception error)
        {
            var sb = new StringBuilder();
            sb.AppendLine("=== Sailwind save failure (reported by ZorkFixes " + Plugin.PLUGIN_VERSION + ") ===");
            sb.AppendLine("Time: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " (save started " + attempt.Started.ToString("HH:mm:ss") + ")");
            sb.AppendLine();
            sb.AppendLine("SaveLoadManager.DoSaveGame threw while " + attempt.Stage + ". The game was not saved.");
            sb.AppendLine("Vanilla never clears SaveLoadManager.busy after an exception, so every later save fails with");
            sb.AppendLine("\"not ready to save\". ZorkFixes cleared it.");
            sb.AppendLine("Backups already rotated: " + (attempt.BackupsRotated ? "yes (the main save file may be incomplete)" : "no"));
            sb.AppendLine("Last good save on disk: " + LastGoodSaveText(attempt));
            sb.AppendLine();
            sb.AppendLine("Item being saved when it failed: " + (attempt.FailedItem ?? "none (the error was not in an item)"));
            AppendRepairs(sb, attempt);
            sb.AppendLine();
            sb.AppendLine("Exception: " + error.GetType().FullName + ": " + error.Message);
            sb.AppendLine(error.StackTrace);
            for (Exception inner = error.InnerException; inner != null; inner = inner.InnerException)
            {
                sb.AppendLine("Caused by: " + inner.GetType().FullName + ": " + inner.Message);
                sb.AppendLine(inner.StackTrace);
            }
            AppendEnvironment(sb);
            return sb.ToString();
        }

        private static string BuildRepairReport(SaveAttempt attempt)
        {
            var sb = new StringBuilder();
            sb.AppendLine("=== Sailwind save list repaired (reported by ZorkFixes " + Plugin.PLUGIN_VERSION + ") ===");
            sb.AppendLine("Time: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine();
            sb.AppendLine("SaveLoadManager's list of items to save had broken entries. Each one would make");
            sb.AppendLine("SaveablePrefab.PrepareSaveData throw and leave the game unable to save until restart.");
            sb.AppendLine("ZorkFixes repaired the list, and the save succeeded.");
            AppendRepairs(sb, attempt);
            sb.AppendLine();
            sb.AppendLine("A destroyed item usually means something called Object.Destroy on a ShipItem directly");
            sb.AppendLine("instead of ShipItem.DestroyItem(), which unregisters it first.");
            AppendEnvironment(sb);
            return sb.ToString();
        }

        private static void AppendRepairs(StringBuilder sb, SaveAttempt attempt)
        {
            sb.AppendLine();
            if (attempt.Repairs.Count == 0)
            {
                sb.AppendLine("Repairs made before saving: none");
                return;
            }
            sb.AppendLine("Repairs made before saving (" + attempt.Repairs.Count + "):");
            foreach (string r in attempt.Repairs)
                sb.AppendLine("  - " + r);
        }

        private static void AppendEnvironment(StringBuilder sb)
        {
            sb.AppendLine();
            sb.AppendLine("Game version: " + Application.version + ", Unity " + Application.unityVersion +
                          ", save slot " + SaveSlots.currentSlot);
            try
            {
                var plugins = Chainloader.PluginInfos.Values
                    .Where(p => p != null && p.Metadata != null)
                    .OrderBy(p => p.Metadata.Name, StringComparer.OrdinalIgnoreCase)
                    .ToList();
                sb.AppendLine("Loaded BepInEx plugins (" + plugins.Count + "):");
                foreach (var p in plugins)
                    sb.AppendLine("  " + p.Metadata.Name + " " + p.Metadata.Version + " [" + p.Metadata.GUID + "]");
            }
            catch (Exception e)
            {
                sb.AppendLine("Plugin list unavailable: " + e.Message);
            }
        }

        private static string WriteReport(string report)
        {
            try
            {
                string dir = Path.Combine(Application.persistentDataPath, "ZorkFixes");
                Directory.CreateDirectory(dir);
                string path = Path.Combine(dir, "save-report-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".txt");
                File.WriteAllText(path, report);
                return path;
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("SaveGuard: could not write the report file: " + e.Message);
                return null;
            }
        }
    }

    [HarmonyPatch(typeof(SaveLoadManager), nameof(SaveLoadManager.SaveGame))]
    internal static class SaveGuard_SaveGame
    {
        // A coroutine stopped from outside (scene change) never reaches the finalizer; start each save fresh.
        [HarmonyPrefix]
        private static void Prefix(SaveLoadManager __instance)
        {
            if (!SaveGuard.Busy(__instance))
                SaveGuard.Current = null;
        }
    }

    [HarmonyPatch]
    internal static class SaveGuard_DoSaveGame
    {
        private static MethodBase TargetMethod() =>
            AccessTools.EnumeratorMoveNext(AccessTools.Method(typeof(SaveLoadManager), "DoSaveGame"));

        [HarmonyPrefix]
        private static void Prefix()
        {
            if (SaveGuard.Current == null)
                SaveGuard.Current = new SaveAttempt();
            try
            {
                SaveGuard.Repair(SaveLoadManager.instance, SaveGuard.Current);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("SaveGuard: repairing the save list failed: " + e);
            }
        }

        [HarmonyFinalizer]
        private static Exception Finalizer(Exception __exception, ref bool __result)
        {
            SaveAttempt attempt = SaveGuard.Current;
            if (__exception == null)
            {
                if (!__result)
                {
                    SaveGuard.Current = null;
                    try { SaveGuard.Finished(attempt, null); }
                    catch (Exception e) { Plugin.Log.LogError("SaveGuard: reporting failed: " + e); }
                }
                return null;
            }

            SaveGuard.Current = null;
            __result = false;
            try
            {
                if (SaveLoadManager.instance)
                    SaveGuard.Busy(SaveLoadManager.instance) = false;
                SaveGuard.Finished(attempt, __exception);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("SaveGuard: reporting failed: " + e);
            }
            return null; // swallow: the save coroutine ends and the game keeps running
        }
    }

    [HarmonyPatch(typeof(SaveablePrefab), nameof(SaveablePrefab.PrepareSaveData))]
    internal static class SaveGuard_PrepareSaveData
    {
        [HarmonyFinalizer]
        private static Exception Finalizer(Exception __exception, SaveablePrefab __instance)
        {
            if (__exception != null && SaveGuard.Current != null && SaveGuard.Current.FailedItem == null)
                SaveGuard.Current.FailedItem = SaveGuard.Describe(__instance);
            return __exception;
        }
    }

    [HarmonyPatch(typeof(SaveLoadManager), nameof(SaveLoadManager.SaveModData))]
    internal static class SaveGuard_SaveModData
    {
        [HarmonyPrefix]
        private static void Prefix()
        {
            if (SaveGuard.Current != null)
                SaveGuard.Current.Stage = "saving mod data";
        }
    }

    [HarmonyPatch(typeof(SaveSlots), nameof(SaveSlots.PushBackups))]
    internal static class SaveGuard_PushBackups
    {
        [HarmonyPrefix]
        private static void Prefix()
        {
            if (SaveGuard.Current != null)
                SaveGuard.Current.Stage = "rotating save backups";
        }

        [HarmonyPostfix]
        private static void Postfix()
        {
            if (SaveGuard.Current != null)
            {
                SaveGuard.Current.BackupsRotated = true;
                SaveGuard.Current.Stage = "writing the save file";
            }
        }
    }
}
