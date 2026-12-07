using System.Collections.Generic;
using UnityEngine;

namespace ZorkFixes
{
    // A dismissable in-game window (IMGUI) that shows a report with a copy button. Reports queue up and are shown
    // one at a time once the player is awake and in the world with no game menu open, so a failure during the
    // sleep save appears after waking. While a report is open the cursor is freed the same way the game's own
    // menus free it.
    internal sealed class SaveReportDialog : MonoBehaviour
    {
        internal sealed class Entry
        {
            public string Title;
            public string Summary;
            public string Report;
            public string FilePath;
            public bool Failure;
        }

        private const int WindowId = 0x5A0F1;
        private const int MaxShownChars = 12000;
        private static readonly Queue<Entry> Pending = new Queue<Entry>();

        private Entry _shown;
        private string _shownText;
        private bool _tookCursor;
        private Vector2 _scroll;
        private float _copiedUntil;
        private GUIStyle _summaryStyle, _reportStyle, _pathStyle;

        internal static void Enqueue(Entry entry)
        {
            if (entry != null)
                Pending.Enqueue(entry);
        }

        /// <summary>
        /// Hot reload: closes the dialog (handing the cursor back if it took it) and drops queued reports, which
        /// are also in the log and in the report files. Returns what was done.
        /// </summary>
        internal string Teardown()
        {
            int dropped = Pending.Count + (_shown != null ? 1 : 0);
            Pending.Clear();
            _shown = null;
            _shownText = null;
            if (_tookCursor)
            {
                _tookCursor = false;
                MouseLook.ToggleMouseLookAndCursor(newState: true);
            }
            Destroy(this);
            return "closed the save report dialog" + (dropped > 0 ? " (dropped " + dropped + " report(s))" : "");
        }

        private static bool CanShow() =>
            GameState.playing && !GameState.currentlyLoading && GameState.inBed == null && !GameState.inCursorMenu;

        private void Update()
        {
            if (_shown == null && Pending.Count > 0 && CanShow())
                Show(Pending.Dequeue());

            // A game menu that closed meanwhile re-locked the cursor; take it back.
            if (_shown != null && Cursor.lockState == CursorLockMode.Locked && CanShow())
                TakeCursor();
        }

        private void Show(Entry entry)
        {
            _shown = entry;
            _shownText = entry.Report.Length > MaxShownChars
                ? entry.Report.Substring(0, MaxShownChars) + "\n... (truncated here; Copy report copies all of it)"
                : entry.Report;
            _scroll = Vector2.zero;
            _copiedUntil = 0f;
            TakeCursor();
        }

        private void TakeCursor()
        {
            if (Cursor.lockState == CursorLockMode.Locked || !GameState.inCursorMenu)
            {
                MouseLook.ToggleMouseLookAndCursor(newState: false);
                _tookCursor = true;
            }
        }

        private void Dismiss()
        {
            _shown = null;
            _shownText = null;
            if (_tookCursor && Pending.Count == 0)
            {
                _tookCursor = false;
                MouseLook.ToggleMouseLookAndCursor(newState: true);
            }
        }

        private void OnGUI()
        {
            if (_shown == null)
                return;

            if (_summaryStyle == null)
            {
                _summaryStyle = new GUIStyle(GUI.skin.label) { wordWrap = true, fontSize = 15 };
                _reportStyle = new GUIStyle(GUI.skin.textArea) { wordWrap = true, fontSize = 13 };
                _pathStyle = new GUIStyle(GUI.skin.label) { wordWrap = true, fontSize = 12 };
            }

            float scale = Mathf.Max(1f, Screen.height / 1080f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float w = Screen.width / scale, h = Screen.height / scale;
            float ww = Mathf.Min(820f, w - 40f), wh = Mathf.Min(640f, h - 40f);

            GUI.depth = -1000;
            GUI.Box(new Rect(0f, 0f, w, h), GUIContent.none);
            GUI.Window(WindowId, new Rect((w - ww) / 2f, (h - wh) / 2f, ww, wh), DrawWindow, _shown.Title);
            GUI.FocusWindow(WindowId);
        }

        private void DrawWindow(int id)
        {
            Entry entry = _shown;
            if (entry == null)
                return;

            GUILayout.Space(6f);
            GUILayout.Label(entry.Summary, _summaryStyle);
            GUILayout.Space(6f);

            _scroll = GUILayout.BeginScrollView(_scroll, GUILayout.ExpandHeight(true));
            GUILayout.TextArea(_shownText, _reportStyle, GUILayout.ExpandHeight(true)); // read-only: edits are dropped
            GUILayout.EndScrollView();

            if (!string.IsNullOrEmpty(entry.FilePath))
                GUILayout.Label("Also saved to: " + entry.FilePath, _pathStyle);

            GUILayout.Space(4f);
            GUILayout.BeginHorizontal();
            string copyLabel = Time.unscaledTime < _copiedUntil ? "Copied!" : "Copy report";
            if (GUILayout.Button(copyLabel, GUILayout.Width(150f), GUILayout.Height(32f)))
            {
                GUIUtility.systemCopyBuffer = entry.Report;
                _copiedUntil = Time.unscaledTime + 2f;
            }
            GUILayout.FlexibleSpace();
            if (entry.Failure)
            {
                GUI.enabled = SaveLoadManager.readyToSave && SaveLoadManager.instance;
                if (GUILayout.Button("Dismiss and save now", GUILayout.Width(190f), GUILayout.Height(32f)))
                {
                    Dismiss();
                    SaveLoadManager.instance.SaveGame(compressed: true);
                }
                GUI.enabled = true;
            }
            if (GUILayout.Button("Dismiss", GUILayout.Width(110f), GUILayout.Height(32f)))
                Dismiss();
            GUILayout.EndHorizontal();
        }
    }
}
