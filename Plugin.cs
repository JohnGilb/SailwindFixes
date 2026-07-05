using BepInEx;
using HarmonyLib;
using System.Reflection;

namespace ZorkFixes
{
    [BepInPlugin(PLUGIN_ID, PLUGIN_NAME, PLUGIN_VERSION)]
    public class Plugin : BaseUnityPlugin
    {
        public const string PLUGIN_ID = "com.johngilb.zorkfixes";
        public const string PLUGIN_NAME = "ZorkFixes";
        public const string PLUGIN_VERSION = "1.0.0";

        public static Plugin Instance { get; private set; }
        public static BepInEx.Logging.ManualLogSource Log;

        private Harmony _harmony;

        private void Awake()
        {
            Instance = this;
            Log = Logger;

            _harmony = Harmony.CreateAndPatchAll(Assembly.GetExecutingAssembly(), PLUGIN_ID);
            Log.LogInfo("ZorkFixes patches applied successfully!");
        }
    }
}
