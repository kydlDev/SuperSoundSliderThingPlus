using KydlCore.Ui;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace SuperSoundSliderThingPlus.Ui
{
    /// <summary>
    /// Unity-only preview of a tab of the mod in the KY hub (NOT compiled into the mod: only Runtime/ is). Add this
    /// component to any GameObject of an empty scene and press Play: the menu opens in the Game view in the same look
    /// as in game (game fonts from Assets/Kydl.Ui/Preview/GameAssets). Set the Game view to 1920x1080 (the panel scales
    /// from that like in game).
    /// </summary>
    public sealed class MenuPreview : MonoBehaviour
    {
        // where KydlUiSync puts the kit (TargetRelative)
        const string FontFolder = "Assets/Kydl.Ui/Preview/GameAssets/";

        void OnEnable()
        {
            LoadGameFonts();
            UiKit.Reset();
            var root = UiKit.Root;
            if (root == null) { Debug.LogError("[MenuPreview] UI Toolkit panel could not be made"); return; }
            // in game the hub (KydlCore) draws the window around a tab page; the preview draws a plain window with the
            // same kit
            var window = UiKit.Window(UiText.English("supersoundsliderthingplus_menu_title"), UiText.English("superso" +
                "undsliderthingplus_menu_footer"), () => Debug.Log("[MenuPreview] close pressed"), out UiScroll body);
            // the sliders are config entries: in game KydlCore draws them in its config tabs (user, 2026-11-17: no own
            // Sound tab); the preview shows the example tab
            ExamplePage page = new ExamplePage(50f, 0f, 100f, v => UiLog.Verbose("MenuPreview: example " + v));
            body.Content.Add(ExampleTabView.Build(UiText.English, page));
            root.Add(window);
            Debug.Log("[MenuPreview] SuperSoundSliderThingPlus menu shown");
        }

        void OnDisable() { UiKit.Reset(); }

        // UiKit finds the game fonts by name among the loaded fonts (Norse, Norsebold, NotoEmoji-Regular): load them
        // first.
        static void LoadGameFonts()
        {
#if UNITY_EDITOR
            foreach (var f in new[] { "Norse.otf", "Norsebold.otf", "NotoEmoji-Regular.ttf" })
                if (AssetDatabase.LoadAssetAtPath<Font>(FontFolder + f) == null) Debug.LogWarning("[MenuPreview] " +
                    "font missing: " + FontFolder + f + " (Kydl > Sync shared UI kit)");
#endif
        }
    }
}
