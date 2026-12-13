#if HS2
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx.Configuration;
using BepInEx.Logging;
using GameLoadCharaFileSystem;
using HarmonyLib;
using KKAPI.Maker;
using KKAPI.Studio;
using KKAPI.Utilities;
using UnityEngine;

namespace BrowserFolders
{
    /// <summary>
    /// Lightweight in-game character picker folder browser for HoneySelect 2.
    /// Independent of BaseFolderBrowser/FolderTreeView (those hang main-game scenes).
    /// Provides a hotkey-toggled IMGUI window and redirects CreateCharaFileInfoList scan paths.
    /// Covers the picker UIs that scan directories: Config/Group/Male/PlayerSelect.
    /// </summary>
    internal static class MainGameCharaBrowser
    {
        private static ManualLogSource _log;
        private static ConfigEntry<bool> _enabled;
        private static ConfigEntry<KeyboardShortcut> _hotkey;
        private static string _femaleRoot, _maleRoot;

        private static string _curFemale = "", _curMale = "";
        private static bool _lastMale;
        private static string[] _femaleDirs = new string[0], _maleDirs = new string[0];
        private static bool _windowOpen, _refreshing;
        private static Rect _winRect;
        private static Vector2 _scroll;

        public static void Init(Harmony harmony, ConfigFile config, ManualLogSource log)
        {
            _log = log;
            _enabled = config.Bind("Main game", "Enable in-game character folder browser", true,
                "Add a folder browser to in-game character pickers. Restart to apply.");
            _hotkey = config.Bind("Main game", "Toggle folder window hotkey",
                new KeyboardShortcut(KeyCode.R, KeyCode.LeftControl),
                "Press this key anywhere to show/hide the folder window.");
            if (!_enabled.Value) return;

            _femaleRoot = Path.Combine(BrowserFoldersPlugin.UserDataPath, "chara/female");
            _maleRoot = Path.Combine(BrowserFoldersPlugin.UserDataPath, "chara/male");
            _winRect = new Rect((int)(Screen.width * 0.024f), (int)(Screen.height * 0.30f),
                (int)(Screen.width * 0.18f), (int)(Screen.height * 0.45f));
            RebuildDirs();
            harmony.PatchAll(typeof(Hooks));
            log.LogInfo("HS2 MainGameCharaBrowser ready (f=" + _femaleDirs.Length + ", m=" + _maleDirs.Length + ")");
        }

        private static bool InGame => !MakerAPI.InsideMaker && !StudioAPI.InsideStudio;

        private static void RebuildDirs()
        {
            _femaleDirs = SafeDirs(_femaleRoot);
            _maleDirs = SafeDirs(_maleRoot);
        }

        private static string[] SafeDirs(string root)
        {
            try
            {
                if (!Directory.Exists(root)) return new string[0];
                return Directory.GetDirectories(root, "*", SearchOption.AllDirectories)
                    .Select(d => d.Substring(root.Length).Replace('\\', '/').Trim('/'))
                    .Where(s => s.Length > 0).OrderBy(s => s, StringComparer.OrdinalIgnoreCase).ToArray();
            }
            catch (Exception e) { _log?.LogWarning("dir scan failed: " + e.Message); return new string[0]; }
        }

        public static string PathFemale() => (!InGame || _curFemale.Length == 0) ? "chara/female/" : "chara/female/" + _curFemale + "/";
        public static string PathMale() => (!InGame || _curMale.Length == 0) ? "chara/male/" : "chara/male/" + _curMale + "/";

        public static void Update()
        {
            if (_enabled == null || !_enabled.Value || _hotkey == null) return;
            if (_hotkey.Value.IsDown())
            {
                _windowOpen = !_windowOpen;
                if (_windowOpen) RebuildDirs();
            }
        }

        private const int WindowID = 0x515A7E;

        public static void OnGui()
        {
            if (!_windowOpen) return;
            var orig = GUI.skin;
            GUI.skin = IMGUIUtils.SolidBackgroundGuiSkin;
            _winRect = GUILayout.Window(WindowID, _winRect, DrawWindow, "角色文件夹");
            GUI.skin = orig;
        }

        private static void DrawWindow(int id)
        {
            GUILayout.Label("当前: 女=" + (_curFemale.Length == 0 ? "根" : _curFemale) +
                            "  男=" + (_curMale.Length == 0 ? "根" : _curMale));
            GUILayout.Space(2);
            _scroll = GUILayout.BeginScrollView(_scroll);
            DrawTree("女性", _femaleDirs, false);
            GUILayout.Space(6);
            DrawTree("男性", _maleDirs, true);
            GUILayout.EndScrollView();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("打开当前文件夹")) OpenCurrentFolder();
            if (GUILayout.Button("刷新列表")) RefreshLists();
            GUILayout.EndHorizontal();
            _winRect = IMGUIUtils.DragResizeEatWindow(id, _winRect);
        }

        private static void DrawTree(string header, string[] dirs, bool male)
        {
            GUILayout.Label("— " + header + " —");
            if (GUILayout.Button("  (根目录)")) SelectFolder(male, "");
            foreach (var d in dirs)
            {
                int depth = d.Count(c => c == '/');
                var name = d.Substring(d.LastIndexOf('/') + 1);
                var cur = male ? _curMale : _curFemale;
                var prefix = cur == d ? "▶ " : new string(' ', Math.Min(depth, 8) * 2);
                if (GUILayout.Button(prefix + name)) SelectFolder(male, d);
            }
        }

        private static void OpenCurrentFolder()
        {
            var rel = _lastMale ? _curMale : _curFemale;
            var root = _lastMale ? _maleRoot : _femaleRoot;
            var path = string.IsNullOrEmpty(rel) ? root : Path.Combine(root, rel.Replace('/', Path.DirectorySeparatorChar));
            Utils.OpenDirInExplorer(path);
        }

        private static void SelectFolder(bool male, string rel)
        {
            _lastMale = male;
            if (male) _curMale = rel; else _curFemale = rel;
            RefreshLists();
        }

        // Rebuild all active in-game picker lists so the new folder path takes effect.
        private static void RefreshLists()
        {
            if (_refreshing) return;
            _refreshing = true;
            try
            {
                // Existing in-game CharaEditUI pickers (STR/group/male/player select).
                var editUIs = UnityEngine.Object.FindObjectsOfType<HS2.CharaEditUI>();
                foreach (var edit in editUIs)
                {
                    if (edit == null || !edit.isActiveAndEnabled) continue;
                    var flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
                    foreach (var f in typeof(HS2.CharaEditUI).GetFields(flags))
                    {
                        if (f.FieldType == null || !f.FieldType.Name.Contains("CharaSelectUI")) continue;
                        var ui = f.GetValue(edit);
                        if (ui == null) continue;
                        RebuildList(ui);
                    }
                }

                // Config > TitleSetting > "Select girls to show" picker. It is a separate
                // MonoBehaviour (Config.ConfigCharaSelectUI) that also calls
                // GameCharaFileInfoAssist.CreateCharaFileInfoList, but is NOT a field of
                // CharaEditUI. Find it by type name and rebuild it as well.
                var all = UnityEngine.Object.FindObjectsOfType<MonoBehaviour>();
                foreach (var mb in all)
                {
                    if (mb == null || !mb.isActiveAndEnabled) continue;
                    var tn = mb.GetType().Name;
                    if (tn != "ConfigCharaSelectUI" && tn != "GameLoadCharaWindow") continue;
                    RebuildList(mb);
                }
            }
            catch (Exception e) { _log?.LogWarning("refresh failed: " + e.Message); }
            finally { _refreshing = false; }
        }

        private static void RebuildList(object ui)
        {
            if (ui == null) return;
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            var t = ui.GetType();
            var create = t.GetMethod("CreateList", flags, null, new[] { typeof(int) }, null)
                         ?? t.GetMethod("CreateList", flags, null, Type.EmptyTypes, null);
            var redraw = t.GetMethod("ReDrawListView", flags);
            try
            {
                if (create != null)
                    create.Invoke(ui, create.GetParameters().Length == 0 ? new object[0] : new object[] { 0 });
                redraw?.Invoke(ui, null);
            }
            catch (Exception e) { _log?.LogDebug("refresh one UI failed: " + e.Message); }
        }

        private static class Hooks
        {
            [HarmonyTranspiler]
            [HarmonyPatch(typeof(GameCharaFileInfoAssist), nameof(GameCharaFileInfoAssist.CreateCharaFileInfoList))]
            private static IEnumerable<CodeInstruction> RedirectPath(IEnumerable<CodeInstruction> ins)
            {
                var mf = AccessTools.Method(typeof(MainGameCharaBrowser), nameof(PathFemale));
                var mm = AccessTools.Method(typeof(MainGameCharaBrowser), nameof(PathMale));
                foreach (var i in ins)
                {
                    var s = i.operand as string;
                    if (i.opcode == OpCodes.Ldstr && s == "chara/female/")
                        yield return new CodeInstruction(OpCodes.Call, mf);
                    else if (i.opcode == OpCodes.Ldstr && s == "chara/male/")
                        yield return new CodeInstruction(OpCodes.Call, mm);
                    else
                        yield return i;
                }
            }
        }
    }
}
#endif
