using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using System;
using UnityEngine;

namespace AnimationStudio
{
    [BepInPlugin("com.lorifel007.animationstudio", "Animation Studio", "0.1.11")]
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

        // Loading progress
        private int _initStage = 0; // 0 = не начато, 1..3 = этапы загрузки, 4 = готово
        private float _initProgress = 0f;
        private string _initStatusText = "";
        private Texture2D _progressBgTex;
        private Texture2D _progressFillTex;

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

            // Пошаговая инициализация с отрисовкой прогресс-бара между кадрами
            if (_initStage >= 1 && _initStage <= 4)
            {
                RunNextInitStage();
                return;
            }

            if (Input.GetKeyDown(ToggleWindowKey.Value))
            {
                if (isFreePoseOpen || (_windowUI != null && _windowUI.IsVisible))
                {
                    if (_initStage == 0)
                    {
                        _initStage = 1;
                        _initProgress = 0.15f;
                        _initStatusText = "First-time initialization (once per game session) may take up to 1 minute.\nPlease wait and DO NOT click the window...";
                        return;
                    }

                    _windowUI?.ToggleVisible();
                }
            }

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
                Session.RefreshActiveCharacter();
            }

            Session.UpdateAnchorAndGizmo(_windowUI.IsVisible);
        }

        private void RunNextInitStage()
        {
            if (_initStage == 1)
            {
                // Пропускаем 1 кадр, чтобы OnGUI гарантированно вывел предупреждение на экран до фриза
                _initStage = 2;
                _initProgress = 0.25f;
            }
            else if (_initStage == 2)
            {
                // Тяжёлый этап: создание сессии и прогрев Newtonsoft.Json
                Session = new StudioSession();
                _initStage = 3;
                _initProgress = 0.70f;
                _initStatusText = "Warming up animation serializer...\nPlease wait and DO NOT click the window...";
            }
            else if (_initStage == 3)
            {
                try
                {
                    var dummy = new System.Collections.Generic.Dictionary<string, float[]>
                    {
                        { "warmup", new float[] { 0f, 0f, 0f } }
                    };
                    string json = Newtonsoft.Json.JsonConvert.SerializeObject(dummy);
                    Newtonsoft.Json.JsonConvert.DeserializeObject<System.Collections.Generic.Dictionary<string, float[]>>(json);
                }
                catch { }

                _initStage = 4;
                _initProgress = 0.90f;
                _initStatusText = "Building Animation Studio interface...";
            }
            else if (_initStage == 4)
            {
                _windowUI = new StudioWindowUI(Session);
                _windowUI.SetVisible(true);
                _initStage = 5;
                _initProgress = 1f;
                _initStatusText = "";
            }
        }

        private void OnDestroy()
        {
            _windowUI?.SaveWindowPositionToConfig();
            Session?.UpdateAnchorAndGizmo(false);

            if (_progressBgTex != null) Destroy(_progressBgTex);
            if (_progressFillTex != null) Destroy(_progressFillTex);
        }

        private void OnGUI()
        {
            if (_initStage >= 1 && _initStage <= 4)
            {
                DrawLoadingOverlay();
                return;
            }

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

        private void DrawLoadingOverlay()
        {
            if (_progressBgTex == null)
            {
                _progressBgTex = new Texture2D(1, 1);
                _progressBgTex.SetPixel(0, 0, new Color(0.10f, 0.11f, 0.14f, 0.95f));
                _progressBgTex.Apply();
            }
            if (_progressFillTex == null)
            {
                _progressFillTex = new Texture2D(1, 1);
                _progressFillTex.SetPixel(0, 0, new Color(0.24f, 0.68f, 0.92f, 1f));
                _progressFillTex.Apply();
            }

            float boxW = 550f;
            float boxH = 120f;
            Rect boxRect = new Rect((Screen.width - boxW) * 0.5f, (Screen.height - boxH) * 0.5f, boxW, boxH);

            GUI.DrawTexture(boxRect, _progressBgTex);

            GUIStyle labelStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                wordWrap = true
            };
            labelStyle.normal.textColor = Color.white;

            GUI.Label(new Rect(boxRect.x + 16f, boxRect.y + 12f, boxW - 32f, 46f), _initStatusText, labelStyle);

            Rect barBg = new Rect(boxRect.x + 24f, boxRect.y + 68f, boxW - 48f, 18f);
            GUI.Box(barBg, GUIContent.none);

            Rect barFill = new Rect(barBg.x + 2f, barBg.y + 2f, (barBg.width - 4f) * Mathf.Clamp01(_initProgress), barBg.height - 4f);
            GUI.DrawTexture(barFill, _progressFillTex);
        }

    }
}
