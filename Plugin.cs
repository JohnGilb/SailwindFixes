using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Reflection;

namespace ZorkFixes
{
    [BepInPlugin(PLUGIN_ID, PLUGIN_NAME, PLUGIN_VERSION)]
    public class Plugin : BaseUnityPlugin
    {
        public const string PLUGIN_ID = "com.johngilb.zorkfixes";
        public const string PLUGIN_NAME = "ZorkFixes";
        public const string PLUGIN_VERSION = "1.2.1";

        public static Plugin Instance { get; private set; }
        public static BepInEx.Logging.ManualLogSource Log;
        public static ConfigEntry<bool> ShowRepairNotices;

        /// <summary>1 for the copy BepInEx loaded; the Virtual Crew harness sets 2, 3, ... on each hot-reloaded copy before it starts.</summary>
        internal static int Generation = 1;

        /// <summary>Patch classes that failed to apply ("Type: message"). The rest of the mod still runs.</summary>
        internal static readonly List<string> PatchFailures = new List<string>();

        private Harmony _harmony;
        private SaveReportDialog _dialog;

        private void Awake()
        {
            Instance = this;
            Log = Logger;

            ShowRepairNotices = Config.Bind("SaveGuard", "ShowRepairNotices", true,
                "Show an in-game report when a broken item is repaired before saving (the save itself succeeds). " +
                "Save failures are always reported.");
            _dialog = gameObject.AddComponent<SaveReportDialog>();

            // One patch class at a time, so a class the game no longer matches doesn't take the others with it.
            _harmony = new Harmony(PLUGIN_ID);
            foreach (Type type in AccessTools.GetTypesFromAssembly(Assembly.GetExecutingAssembly()))
            {
                try
                {
                    _harmony.CreateClassProcessor(type).Patch();
                }
                catch (Exception e)
                {
                    PatchFailures.Add(type.Name + ": " + (e.InnerException ?? e).Message);
                    Log.LogError("ZorkFixes: patching " + type.Name + " failed: " + e);
                }
            }
            Log.LogInfo(PatchFailures.Count == 0
                ? "ZorkFixes patches applied successfully!" + (Generation > 1 ? " (generation " + Generation + ")" : "")
                : "ZorkFixes applied its patches with " + PatchFailures.Count + " failure(s).");
        }

        /// <summary>
        /// Stops this generation of the mod completely: the report dialog, every Harmony patch, then this component.
        /// Used by the Virtual Crew harness's hot reload; returns what was done.
        /// </summary>
        internal List<string> Teardown()
        {
            var report = new List<string>();
            if (_dialog)
                report.Add(_dialog.Teardown());
            _dialog = null;
            try
            {
                _harmony?.UnpatchSelf();
                report.Add("unpatched " + PLUGIN_ID);
            }
            catch (Exception e)
            {
                report.Add("unpatch failed: " + e.Message);
            }
            SaveGuard.Current = null;
            StopAllCoroutines();
            if (Instance == this)
                Instance = null;
            Destroy(this);
            return report;
        }
    }
}
