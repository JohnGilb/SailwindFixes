using BepInEx;
using BepInEx.Configuration;
using System;
using System.Collections.Generic;

namespace ZorkFixes
{
    [BepInPlugin(PLUGIN_ID, PLUGIN_NAME, PLUGIN_VERSION)]
    public class Plugin : BaseUnityPlugin
    {
        public const string PLUGIN_ID = "com.johngilb.zorkfixes";
        public const string PLUGIN_NAME = "ZorkFixes";
        public const string PLUGIN_VERSION = "1.5.0";

        public static Plugin Instance { get; private set; }
        public static BepInEx.Logging.ManualLogSource Log;
        public static ConfigEntry<bool> ShowRepairNotices;

        /// <summary>1 for the copy BepInEx loaded; the Virtual Crew harness sets 2, 3, ... on each hot-reloaded copy before it starts.</summary>
        internal static int Generation = 1;

        /// <summary>Patch classes that failed to apply ("Type: message"). The rest of the mod still runs.</summary>
        internal static readonly List<string> PatchFailures = new List<string>();

        private readonly List<FixSwitch> _fixes = new List<FixSwitch>();
        private SaveReportDialog _dialog;

        private void Awake()
        {
            Instance = this;
            Log = Logger;

            ShowRepairNotices = Config.Bind("SaveGuard", "ShowRepairNotices", true,
                "Show an in-game report when a broken item is repaired before saving (the save itself succeeds). " +
                "Save failures are always reported.");
            _dialog = gameObject.AddComponent<SaveReportDialog>();

            // Every patch class belongs to one of these; a class that is not listed is not applied.
            AddFix("FailedSaves",
                "Repair broken items before saving, and keep saving working if a save still fails.",
                typeof(SaveGuard_SaveGame), typeof(SaveGuard_DoSaveGame), typeof(SaveGuard_PrepareSaveData),
                typeof(SaveGuard_SaveModData), typeof(SaveGuard_PushBackups));
            AddFix("CargoHighlights",
                "Stop other items from lighting up while you are carrying cargo.",
                typeof(CargoHighlightFix));
            AddFix("RoughSeasInPort",
                "Restart the game's measurement of your distance from land when it gets stuck, which gives ports open-ocean waves and wind.",
                typeof(LandDistanceWatchdog));
            AddFix("SleepFlooding",
                "Ease the waves down as you fall asleep and back up as you wake, instead of all at once.",
                typeof(SleepSwellFix));
            AddFix("StuckAfterPause",
                "Keep you able to walk when something pushes you while the game is paused, and repair the food and water that breaks.",
                typeof(StuckAfterPauseFix), typeof(StuckAfterPauseFix_LoadNeeds));
            AddFix("ShopChipLogs",
                "Keep the float of a chip log for sale on its reel. On far islands added by mods it could be flung away, which stops items from highlighting or being clicked, on and off.",
                typeof(ShopChipLogFix));
            AddFix("FalseGrounding",
                "Stop a ship from running aground on her own parts, such as the water in her bilge, which wakes you over and over in open water.",
                typeof(FalseGroundingFix));
            Log.LogInfo(PatchFailures.Count == 0
                ? "ZorkFixes patches applied successfully!" + (Generation > 1 ? " (generation " + Generation + ")" : "")
                : "ZorkFixes applied its patches with " + PatchFailures.Count + " failure(s).");
        }

        private void AddFix(string name, string description, params Type[] patches) =>
            _fixes.Add(new FixSwitch(Config, name, description, patches));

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
                foreach (FixSwitch fix in _fixes)
                    fix.Teardown();
                _fixes.Clear();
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
