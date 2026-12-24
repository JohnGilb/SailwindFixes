using BepInEx.Configuration;
using HarmonyLib;
using System;

namespace ZorkFixes
{
    /// <summary>
    /// One fix and its setting. Off means its patches are not in the game at all, so a fix that an update has made
    /// unnecessary, or has broken, can be turned off without a new release. Changing the setting takes effect at once.
    /// </summary>
    internal sealed class FixSwitch
    {
        private readonly string _name;
        private readonly Type[] _patches;
        private readonly Harmony _harmony;
        private readonly ConfigEntry<bool> _enabled;
        private bool _applied;

        internal FixSwitch(ConfigFile config, string name, string description, params Type[] patches)
        {
            _name = name;
            _patches = patches;
            // An id of its own, so that it can be taken out without the others.
            _harmony = new Harmony(Plugin.PLUGIN_ID + "." + name);
            _enabled = config.Bind("Fixes", name, true, description);
            _enabled.SettingChanged += OnChanged;
            if (_enabled.Value)
                Apply();
            else
                Plugin.Log.LogInfo(name + " is turned off in the settings.");
        }

        private void OnChanged(object sender, EventArgs e)
        {
            if (_enabled.Value == _applied)
                return;
            if (_enabled.Value)
                Apply();
            else
                Remove();
            Plugin.Log.LogInfo(_name + " turned " + (_enabled.Value ? "on." : "off."));
        }

        private void Apply()
        {
            _applied = true;
            // One patch class at a time, so a class the game no longer matches doesn't take the others with it.
            foreach (Type type in _patches)
            {
                try
                {
                    _harmony.CreateClassProcessor(type).Patch();
                }
                catch (Exception e)
                {
                    Plugin.PatchFailures.Add(type.Name + ": " + (e.InnerException ?? e).Message);
                    Plugin.Log.LogError("ZorkFixes: patching " + type.Name + " failed: " + e);
                }
            }
        }

        private void Remove()
        {
            _applied = false;
            _harmony.UnpatchSelf();
        }

        /// <summary>Takes the fix out for good, leaving its setting as it is.</summary>
        internal void Teardown()
        {
            _enabled.SettingChanged -= OnChanged;
            Remove();
        }
    }
}
