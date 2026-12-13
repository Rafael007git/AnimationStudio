using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using System;
using UnityEngine;

namespace AnimationStudio
{
    [BepInPlugin("com.lorifel007.animationstudio", "Animation Studio", "0.1.9")]
    [BepInDependency("com.lorifel007.furnitureanimations", BepInDependency.DependencyFlags.HardDependency)]
    public class AnimationStudioPlugin : BaseUnityPlugin
    {
        public static ManualLogSource Log;
        public static StudioSession Session;
        public static ConfigEntry<KeyCode> ToggleWindowKey;
        public static ConfigEntry<float> WindowX;
        public static ConfigEntry<float> WindowY;
        private static bool _isInitialized;
        private static bool _warmupDone;

        private StudioWindowUI _windowUI;
        private bool _wasFreePoseOpen = false;

        private void Awake()
        {
            Log = Logger;

            ToggleWindowKey = Config.Bind(
                "General",
                "ToggleStudioKey",
                KeyCode.F7,
                "Hotkey to toggle the Animation Studio window."
            );

            WindowX = Config.Bind(
                "UI",
                "WindowX",
                580f,
                "Saved X position of the Animation Studio window."
            );

            WindowY = Config.Bind(
                "UI",
                "WindowY",
                Mathf.Max(20f, Screen.height - 270f),
                "Saved Y position of the Animation Studio window."
            );

            // Прогреваем Newtonsoft.Json на старте (1 крошечный файл), чтобы первый F7 в Free Pose не ронял Unity
            // BoneFilterConfig.Load();

            Log.LogInfo($"[AnimationStudio] Loaded in sleep mode. Press {ToggleWindowKey.Value} in Free Pose to open studio.");
        }

        private static void TraceCrash(string step)
        {
            string line = $"[{DateTime.Now:HH:mm:ss.fff}] {step}\n";
            System.IO.File.AppendAllText(System.IO.Path.Combine(BepInEx.Paths.BepInExRootPath, "studio_trace.txt"), line);
        }

        private void EnsureInitialized()
        {
            if (Session != null && _windowUI != null) return;
            TraceCrash("1. Before new StudioSession()");
            Session = new StudioSession();
            TraceCrash("2. After new StudioSession(), before new StudioWindowUI()");
            _windowUI = new StudioWindowUI(Session);
            TraceCrash("3. After new StudioWindowUI()");
        }

        private void Update()
        {
            bool isFreePoseOpen = Global.code != null &&
                                  Global.code.uiFreePose != null &&
                                  Global.code.uiFreePose.gameObject.activeInHierarchy;

            if (Input.GetKeyDown(ToggleWindowKey.Value))
            {
                if (isFreePoseOpen || (_windowUI != null && _windowUI.IsVisible))
                {
                    EnsureInitialized();
                    _windowUI.ToggleVisible();
                }
            }

            // Пока студия ни разу не открывалась — полный сон, ноль нагрузки на игру
            if (Session == null || _windowUI == null) return;

            if (_wasFreePoseOpen && !isFreePoseOpen)
            {
                Session.ReleaseCharacter();
                if (_windowUI.IsVisible)
                {
                    _windowUI.SetVisible(false);
                }
            }
            _wasFreePoseOpen = isFreePoseOpen;

            if (_windowUI.IsVisible)
            {
                TraceCrash("4. Before RefreshActiveCharacter()");
                Session.RefreshActiveCharacter();
                TraceCrash("5. After RefreshActiveCharacter()");
            }

            TraceCrash("6. Before UpdateAnchorAndGizmo()");
            Session.UpdateAnchorAndGizmo(_windowUI.IsVisible);
            TraceCrash("7. After UpdateAnchorAndGizmo()");

        }

        private void OnDestroy()
        {
            _windowUI?.SaveWindowPositionToConfig();
            Session?.UpdateAnchorAndGizmo(false);
        }

        private void OnGUI()
        {
            if (_windowUI == null || !_windowUI.IsVisible) return;

            TraceCrash("8. Before _windowUI.Draw()");
            _windowUI.Draw();
            TraceCrash("9. After _windowUI.Draw()");

            if (_windowUI.IsMouseOverUI && Event.current != null)
            {
                EventType t = Event.current.type;
                if (t == EventType.MouseDown || t == EventType.MouseUp || t == EventType.MouseDrag || t == EventType.ScrollWheel)
                {
                    Event.current.Use();
                }
            }
        }
    }
}
