using BepInEx;
using FurnitureAnimationsMod;
using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace AnimationStudio
{
    public class KeyframeEntry
    {
        public int frames = 30;
        public EaseMode? easeMode = null;
        public float[] bezier = null; // [x1, y1, x2, y2]
        public Vector3 rootPos;
        public Vector3 rootRot;
        public Dictionary<string, BonePose> bones = new Dictionary<string, BonePose>();
    }

    public struct BonePose
    {
        public Vector3 pos;
        public Vector3 rot;
    }

    public class CharacterTrack
    {
        public string AnimationName = "New_Animation";
        public float Rate = 0.025f;
        public bool Loop = true;
        public bool Reverse = false;

        public List<KeyframeEntry> Keyframes = new List<KeyframeEntry>();
        public int SelectedIndex = -1;
        public bool IsPlaying = false;

        public Vector3 AnchorPos;
        public Vector3 AnchorRot;
        public bool HasAnchor;
        public bool LockAnchor = false;
        public string RightHandProp = string.Empty;
        public string LeftHandProp = string.Empty;
        public string RightHandTransform = string.Empty;
        public string LeftHandTransform = string.Empty;
    }

    public class StudioSession
    {
        private readonly Dictionary<CharacterCustomization, CharacterTrack> _tracks =
            new Dictionary<CharacterCustomization, CharacterTrack>();

        public CharacterTrack ActiveTrack { get; private set; } = new CharacterTrack();

        public string AnimationName
        {
            get => ActiveTrack.AnimationName;
            set => ActiveTrack.AnimationName = value;
        }

        public float Rate
        {
            get => ActiveTrack.Rate;
            set => ActiveTrack.Rate = value;
        }

        public bool Loop
        {
            get => ActiveTrack.Loop;
            set => ActiveTrack.Loop = value;
        }

        public bool Reverse
        {
            get => ActiveTrack.Reverse;
            set => ActiveTrack.Reverse = value;
        }

        public string RightHandProp
        {
            get => ActiveTrack.RightHandProp;
            set
            {
                if (ActiveTrack.RightHandProp != value)
                {
                    ActiveTrack.RightHandProp = value;
                    ActiveTrack.RightHandTransform = string.Empty;
                }
            }
        }

        public string LeftHandProp
        {
            get => ActiveTrack.LeftHandProp;
            set
            {
                if (ActiveTrack.LeftHandProp != value)
                {
                    ActiveTrack.LeftHandProp = value;
                    ActiveTrack.LeftHandTransform = string.Empty;
                }
            }
        }

        public List<KeyframeEntry> Keyframes => ActiveTrack.Keyframes;

        public int SelectedIndex
        {
            get => ActiveTrack.SelectedIndex;
            set => ActiveTrack.SelectedIndex = value;
        }

        public bool IsPlaying
        {
            get => ActiveTrack.IsPlaying;
            set => ActiveTrack.IsPlaying = value;
        }

        public bool IsAnyPlaying
        {
            get
            {
                foreach (var track in _tracks.Values)
                {
                    if (track.IsPlaying) return true;
                }
                return false;
            }
        }

        public CharacterCustomization ActiveCharacter { get; private set; }
        public BoneFilterConfig FilterConfig { get; private set; }

        public StudioSession()
        {
            FilterConfig = BoneFilterConfig.Load();
        }

        public BoneFilterProfile ActiveFilter => FilterConfig.CurrentProfile;

        private Vector3 _anchorPos
        {
            get => ActiveTrack.AnchorPos;
            set => ActiveTrack.AnchorPos = value;
        }

        private Vector3 _anchorRot
        {
            get => ActiveTrack.AnchorRot;
            set => ActiveTrack.AnchorRot = value;
        }

        private bool _hasAnchor
        {
            get => ActiveTrack.HasAnchor;
            set => ActiveTrack.HasAnchor = value;
        }

        public bool LockAnchor
        {
            get => ActiveTrack != null && ActiveTrack.LockAnchor;
            set
            {
                if (ActiveTrack != null)
                {
                    ActiveTrack.LockAnchor = value;
                }
            }
        }

        private readonly AnchorGizmoMarker _anchorMarker = new AnchorGizmoMarker();
        private string SaveFolder => Path.Combine(Paths.PluginPath, "PoseAnimations");

        private CharacterCustomization _pendingRestoreChar;
        private Vector3 _pendingRestoreRootPos;
        private Vector3 _pendingRestoreRootRot;
        private Dictionary<Transform, BonePose> _pendingRestoreBones;

        public void RefreshActiveCharacter()
        {
            CharacterCustomization target = null;

            if (_pendingRestoreBones != null && _pendingRestoreChar != null)
            {
                AnimationStudioPlugin.Log?.LogInfo($"[AnimationStudio] PendingRestore applied for {_pendingRestoreChar.name}, avatar={_pendingRestoreChar.anim?.avatar?.name}, rootPos={_pendingRestoreRootPos}");
                _pendingRestoreChar.transform.localPosition = _pendingRestoreRootPos;
                _pendingRestoreChar.transform.localEulerAngles = _pendingRestoreRootRot;
                foreach (var kv in _pendingRestoreBones)
                {
                    if (kv.Key != null)
                    {
                        kv.Key.localPosition = kv.Value.pos;
                        kv.Key.localEulerAngles = kv.Value.rot;
                    }
                }
                _pendingRestoreChar.anim.enabled = false;
                _pendingRestoreBones = null;
                _pendingRestoreChar = null;
            }

            // Priority 1: Directly from game's Global.code.uiFreePose singleton
            if (Global.code != null && Global.code.uiFreePose != null && Global.code.uiFreePose.gameObject.activeInHierarchy)
            {
                if (Global.code.uiFreePose.selectedCharacter != null)
                {
                    target = Global.code.uiFreePose.selectedCharacter.GetComponent<CharacterCustomization>();
                }
            }

            // Priority 2: Fallback if Free Pose is closed
            if (target == null)
            {
                if (ActiveCharacter != null && ActiveCharacter.gameObject.activeInHierarchy)
                    return;

                if (Player.code != null)
                {
                    target = Player.code.GetComponent<CharacterCustomization>();
                }
            }

            if (target != null && target != ActiveCharacter)
            {
                ActiveCharacter = target;

                if (!_tracks.TryGetValue(ActiveCharacter, out var track))
                {
                    track = new CharacterTrack
                    {
                        AnimationName = $"Anim_{ActiveCharacter.name}",
                        AnchorPos = ActiveCharacter.transform.localPosition,
                        AnchorRot = ActiveCharacter.transform.localEulerAngles,
                        HasAnchor = true
                    };
                    _tracks[ActiveCharacter] = track;
                }

                ActiveTrack = track;
                AnimationStudioPlugin.Log?.LogInfo($"[AnimationStudio] Target character switched to: {ActiveCharacter.name} (frames: {ActiveTrack.Keyframes.Count})");
            }

            // Detach active character from floor (Humanoid Foot IK) without requiring a manual pose preset click
            if (ActiveCharacter != null && ActiveCharacter.anim != null && RM.code != null && RM.code.genericAvatar != null)
            {
                if (ActiveCharacter.anim.avatar != RM.code.genericAvatar && ActiveTrack != null && ActiveTrack.Keyframes.Count == 0)
                {
                    DetachCharacterFromFloor(ActiveCharacter);
                }
            }
        }

        public void ReleaseCharacter()
        {
            StopAllPreviews();
            _tracks.Clear();
            ActiveTrack = new CharacterTrack();

            if (ActiveCharacter != null)
            {
                AnimationStudioPlugin.Log?.LogInfo($"[AnimationStudio] Released character control: {ActiveCharacter.name}");
                ActiveCharacter = null;
            }
        }

        public void UpdateAnchorAndGizmo(bool isStudioVisible)
        {
            if (!isStudioVisible || ActiveCharacter == null || !ActiveCharacter.gameObject.activeInHierarchy)
            {
                _anchorMarker.UpdateTransform(Vector3.zero, Quaternion.identity, false);
                return;
            }

            if (!_hasAnchor)
            {
                _anchorPos = ActiveCharacter.transform.localPosition;
                _anchorRot = ActiveCharacter.transform.localEulerAngles;
                _hasAnchor = true;
            }

            // На Кадре 0 (или до записи кадров) обновляем якорь, только если якорь не зафиксирован (LockAnchor == false)
            if (!IsPlaying && SelectedIndex <= 0 && !LockAnchor)
            {
                _anchorPos = ActiveCharacter.transform.localPosition;
                _anchorRot = ActiveCharacter.transform.localEulerAngles;
                _hasAnchor = true;
            }

            // Отрисовываем крест в мировых координатах (учитывая возможного родителя персонажа)
            Transform parent = ActiveCharacter.transform.parent;
            Vector3 worldPos = parent != null ? parent.TransformPoint(_anchorPos) : _anchorPos;
            Quaternion worldRot = parent != null ? parent.rotation * Quaternion.Euler(_anchorRot) : Quaternion.Euler(_anchorRot);

            _anchorMarker.UpdateTransform(worldPos, worldRot, true);
        }

        public void CaptureNewFrame(int insertAfterIndex = -1)
        {
            RefreshActiveCharacter();
            if (ActiveCharacter == null) return;

            if (Keyframes.Count == 0)
            {
                if (!LockAnchor)
                {
                    _anchorPos = ActiveCharacter.transform.localPosition;
                    _anchorRot = ActiveCharacter.transform.localEulerAngles;
                    _hasAnchor = true;
                }

                if (string.IsNullOrWhiteSpace(RightHandProp) && string.IsNullOrWhiteSpace(LeftHandProp))
                {
                    ScanHandProps();
                }
            }

            var entry = ReadCurrentSkeleton(ActiveCharacter);

            if (insertAfterIndex >= 0 && insertAfterIndex < Keyframes.Count)
            {
                Keyframes.Insert(insertAfterIndex + 1, entry);
                SelectedIndex = insertAfterIndex + 1;
            }
            else
            {
                Keyframes.Add(entry);
                SelectedIndex = Keyframes.Count - 1;
            }
        }

        public void UpdateSelectedFrame()
        {
            RefreshActiveCharacter();
            if (ActiveCharacter == null || SelectedIndex < 0 || SelectedIndex >= Keyframes.Count) return;

            var prev = Keyframes[SelectedIndex];

            if (SelectedIndex == 0 && !LockAnchor)
            {
                _anchorPos = ActiveCharacter.transform.localPosition;
                _anchorRot = ActiveCharacter.transform.localEulerAngles;
                _hasAnchor = true;
            }

            var updated = ReadCurrentSkeleton(ActiveCharacter);
            updated.frames = prev.frames;
            updated.easeMode = prev.easeMode;
            updated.bezier = prev.bezier != null ? (float[])prev.bezier.Clone() : null;

            if (SelectedIndex == 0 && LockAnchor)
            {
                Vector3 posShift = updated.rootPos - prev.rootPos;
                Vector3 rotShift = updated.rootRot - prev.rootRot;
                for (int i = 1; i < Keyframes.Count; i++)
                {
                    Keyframes[i].rootPos += posShift;
                    Keyframes[i].rootRot += rotShift;
                }
            }

            Keyframes[SelectedIndex] = updated;
            SelectAndSnap(SelectedIndex);
        }

        public void DeleteSelectedFrame()
        {
            if (SelectedIndex < 0 || SelectedIndex >= Keyframes.Count) return;
            Keyframes.RemoveAt(SelectedIndex);
            SelectedIndex = Mathf.Clamp(SelectedIndex - 1, -1, Keyframes.Count - 1);
        }

        public void PlayPreview()
        {
            RefreshActiveCharacter();
            if (ActiveCharacter == null || Keyframes.Count < 2) return;

            var data = BuildPoseAnimationData(ActiveTrack, ActiveFilter, bypassFilter: true);

            /* if (_hasAnchor)
            {
                data.startPos = ToArr(_anchorPos);
                data.startRot = ToArr(_anchorRot);
            } */

            FurnitureAnimAPI.StartPreview(ActiveCharacter, data, 1.0f);
            IsPlaying = true;
        }

        public void StopPreview()
        {
            RefreshActiveCharacter();
            if (ActiveCharacter != null)
            {
                FurnitureAnimAPI.StopPreview(ActiveCharacter);
            }
            IsPlaying = false;
        }

        public void PlayAllPreviews()
        {
            StopAllPreviews();

            foreach (var kv in _tracks)
            {
                var cc = kv.Key;
                var track = kv.Value;
                if (cc == null || !cc.gameObject.activeInHierarchy || track.Keyframes.Count < 2)
                    continue;
                var data = BuildPoseAnimationData(track, ActiveFilter, bypassFilter: true);
                /* if (track.HasAnchor)
                {
                    data.startPos = ToArr(track.AnchorPos);
                    data.startRot = ToArr(track.AnchorRot);
                } */
                FurnitureAnimAPI.StartPreview(cc, data, 1.0f);
                track.IsPlaying = true;
            }
        }
        public void StopAllPreviews()
        {
            foreach (var kv in _tracks)
            {
                if (kv.Key != null && kv.Value.IsPlaying)
                {
                    FurnitureAnimAPI.StopPreview(kv.Key);
                    kv.Value.IsPlaying = false;
                }
            }
        }
        public void SaveToJson()
        {
            if (Keyframes.Count < 2) return;
            Directory.CreateDirectory(SaveFolder);
            var data = BuildPoseAnimationData(ActiveTrack, ActiveFilter, bypassFilter: false);
            /* if (_hasAnchor)
            {
                data.startPos = ToArr(_anchorPos);
                data.startRot = ToArr(_anchorRot);
            } */
            string safeName = string.IsNullOrWhiteSpace(AnimationName) ? "CustomAnim" : AnimationName.Trim();
            string path = Path.Combine(SaveFolder, safeName + ".json");
            string pngPath = Path.Combine(SaveFolder, safeName + ".png");
            string json = JsonConvert.SerializeObject(data, Newtonsoft.Json.Formatting.Indented, new JsonSerializerSettings
            {
                NullValueHandling = NullValueHandling.Ignore
            });
            File.WriteAllText(path, json);
            CaptureThumbnailForAnimation(pngPath);
            FurnitureAnimAPI.ReloadAnimationsFromDisk();
            AnimationStudioPlugin.Log.LogInfo($"[AnimationStudio] Saved: {path}");
        }
        private void CaptureThumbnailForAnimation(string pngPath)
        {
            try
            {
                if (Global.code == null || Global.code.uiFreePose == null || Global.code.freeCamera == null)
                    return;
                var photoComp = Global.code.uiFreePose.GetComponent<TakePhotos>();
                var cam = Global.code.freeCamera.GetComponent<Camera>();
                if (photoComp == null || cam == null)
                    return;
                UpdateAnchorAndGizmo(false);
                Texture2D capturedTex = null;
                try
                {
                    capturedTex = photoComp.CameraCapture(cam, new Rect(0f, 0f, 300f, 300f), "");
                }
                finally
                {
                    UpdateAnchorAndGizmo(true);
                }
                if (capturedTex != null)
                {
                    try
                    {
                        byte[] pngBytes = ImageConversion.EncodeToPNG(capturedTex);
                        if (pngBytes != null && pngBytes.Length > 0)
                        {
                            File.WriteAllBytes(pngPath, pngBytes);
                            AnimationStudioPlugin.Log?.LogInfo($"[AnimationStudio] Saved thumbnail: {pngPath}");
                        }
                    }
                    finally
                    {
                        UnityEngine.Object.Destroy(capturedTex);
                    }
                }
            }
            catch (Exception ex)
            {
                AnimationStudioPlugin.Log?.LogWarning($"[AnimationStudio] Failed to capture thumbnail: {ex.Message}");
            }
        }
        public void LoadFromJson(string fileNameWithoutExt)
        {
            string path = Path.Combine(SaveFolder, fileNameWithoutExt + ".json");
            if (!File.Exists(path)) return;
            var data = JsonConvert.DeserializeObject<PoseAnimationData>(File.ReadAllText(path));
            if (data == null) return;
            RefreshActiveCharacter();
            AnimationName = data.name ?? fileNameWithoutExt;
            Rate = data.rate;
            Loop = data.loop;
            Reverse = data.reverse;
            SplitPropSpec(data.rightHandProp, out string loadedRProp, out string loadedRTrans);
            SplitPropSpec(data.leftHandProp, out string loadedLProp, out string loadedLTrans);
            ActiveTrack.RightHandProp = loadedRProp;
            ActiveTrack.RightHandTransform = loadedRTrans;
            ActiveTrack.LeftHandProp = loadedLProp;
            ActiveTrack.LeftHandTransform = loadedLTrans;
            Keyframes.Clear();
            // Frame 0 (всегда в начале локальных координат якоря)
            var f0 = new KeyframeEntry { rootPos = Vector3.zero, rootRot = Vector3.zero };
            if (data.boneStartDict != null)
            {
                foreach (var kv in data.boneStartDict)
                {
                    f0.bones[kv.Key] = new BonePose
                    {
                        pos = FromArr(kv.Value.endPos),
                        rot = FromArr(kv.Value.endRot)
                    };
                }
            }
            Keyframes.Add(f0);
            // Deltas -> Keyframes 1..N (локальные смещения относительно якоря)
            if (data.deltas != null)
            {
                foreach (var d in data.deltas)
                {
                    var kf = new KeyframeEntry
                    {
                        frames = Mathf.Max(1, d.frames),
                        easeMode = d.easeMode,
                        bezier = d.bezier != null && d.bezier.Length == 4 ? (float[])d.bezier.Clone() : null,
                        rootPos = FromArr(d.endPosDelta),
                        rootRot = FromArr(d.endRotDelta)
                    };
                    if (d.boneDatas != null)
                    {
                        foreach (var kv in d.boneDatas)
                        {
                            kf.bones[kv.Key] = new BonePose
                            {
                                pos = FromArr(kv.Value.endPos),
                                rot = FromArr(kv.Value.endRot)
                            };
                        }
                    }
                    Keyframes.Add(kf);
                }
            }
            // Выравниваем пропущенные кости и углы по всей ленте кадров
            InflateLoadedKeyframes();
            SelectedIndex = Keyframes.Count > 0 ? 0 : -1;
            if (ActiveCharacter != null)
            {
                if (ActiveCharacter.anim != null && RM.code != null && RM.code.genericAvatar != null && ActiveCharacter.anim.avatar != RM.code.genericAvatar)
                {
                    DetachCharacterFromFloor(ActiveCharacter);
                }
                _anchorPos = ActiveCharacter.transform.localPosition;
                _anchorRot = ActiveCharacter.transform.localEulerAngles;
                _hasAnchor = true;
            }
            if (SelectedIndex == 0) SelectAndSnap(0);
            AnimationStudioPlugin.Log.LogInfo($"[AnimationStudio] Загружена анимация: {path} (кадров: {Keyframes.Count})");
        }

        private static void SplitPropSpec(string raw, out string prop, out string transformSuffix)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                prop = string.Empty;
                transformSuffix = string.Empty;
                return;
            }
            int pipe = raw.IndexOf('|');
            if (pipe >= 0)
            {
                prop = raw.Substring(0, pipe).Trim();
                transformSuffix = raw.Substring(pipe);
            }
            else
            {
                prop = raw.Trim();
                transformSuffix = string.Empty;
            }
        }

        public string[] GetAvailableJsonFiles()
        {
            if (!Directory.Exists(SaveFolder)) return Array.Empty<string>();
            var files = Directory.GetFiles(SaveFolder, "*.json");
            for (int i = 0; i < files.Length; i++)
                files[i] = Path.GetFileNameWithoutExtension(files[i]);
            return files;
        }
        private static readonly HashSet<string> NativeIgnoreBones = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
            "makeup loc (1)",
            "lgroup",
            "rgroup",
            "head target"
            };
        private static string FixBoneName(string name)
        {
            if (name.EndsWith("eyesRoot")) return "eyesRoot";
            if (name.EndsWith("head parent")) return "head parent";
            if (name.EndsWith("head target")) return "head target";
            return name;
        }
        private KeyframeEntry ReadCurrentSkeleton(CharacterCustomization character)
        {
            var entry = new KeyframeEntry
            {
                rootPos = _hasAnchor ? (character.transform.localPosition - _anchorPos) : Vector3.zero,
                rootRot = _hasAnchor ? (character.transform.localEulerAngles - _anchorRot) : Vector3.zero
            };
            if (character.bonesNeedSave == null) return entry;
            foreach (Transform t in character.bonesNeedSave)
            {
                if (t == null || t == character.transform) continue;
                string boneName = FixBoneName(t.name);
                if (NativeIgnoreBones.Contains(boneName)) continue;
                entry.bones[boneName] = new BonePose
                {
                    pos = t.localPosition,
                    rot = t.localEulerAngles
                };
            }
            return entry;
        }
        public void SelectAndSnap(int index)
        {
            RefreshActiveCharacter();
            if (ActiveCharacter == null || index < 0 || index >= Keyframes.Count) return;
            // Автоматически включаем режим FREEPOSE, если до этого была выбрана ванильная поза
            if (Global.code != null &&
            Global.code.uiFreePose != null &&
            Global.code.uiFreePose.gameObject.activeInHierarchy &&
            !Global.code.uiFreePose.isCustomPoseMode)
            {
                Global.code.uiFreePose.LetRuntimeTransformRun();
            }
            if (IsPlaying)
            {
                StopAllPreviews();
            }
            SelectedIndex = index;
            var kf = Keyframes[index];
            if (!_hasAnchor)
            {
                _anchorPos = ActiveCharacter.transform.localPosition;
                _anchorRot = ActiveCharacter.transform.localEulerAngles;
                _hasAnchor = true;
            }
            ActiveCharacter.transform.localPosition = _anchorPos + kf.rootPos;
            ActiveCharacter.transform.localEulerAngles = _anchorRot + kf.rootRot;
            if (ActiveCharacter.bonesNeedSave == null) return;
            foreach (Transform t in ActiveCharacter.bonesNeedSave)
            {
                if (t == null) continue;
                string boneName = FixBoneName(t.name);
                if (NativeIgnoreBones.Contains(boneName)) continue;
                if (kf.bones.TryGetValue(boneName, out var bonePose))
                {
                    t.localPosition = bonePose.pos;
                    t.localEulerAngles = bonePose.rot;
                }
            }
        }
        // Вызывается в конце LoadFromJson(string fileNameWithoutExt) перед SelectAndSnap(0)
        private void InflateLoadedKeyframes()
        {
            if (Keyframes.Count < 2) return;
            // 1. Собираем все кости, встречающиеся хоть в одном кадре
            var allBones = new HashSet<string>();
            foreach (var kf in Keyframes)
                foreach (var b in kf.bones.Keys)
                    allBones.Add(b);
            // 2. Протягиваем значения вперед по всей ленте кадров
            for (int i = 0; i < Keyframes.Count; i++)
            {
                var curr = Keyframes[i];
                foreach (var boneName in allBones)
                {
                    if (!curr.bones.ContainsKey(boneName))
                    {
                        if (i > 0 && Keyframes[i - 1].bones.TryGetValue(boneName, out var prevPose))
                        {
                            curr.bones[boneName] = prevPose;
                        }
                    }
                }
            }
        }

        public void ScanHandProps()
        {
            RefreshActiveCharacter();
            if (ActiveCharacter == null) return;

            var cc = ActiveCharacter;
            ScanRightHand(cc, out string rProp, out string rTransform);
            ScanLeftHand(cc, out string lProp, out string lTransform);

            ActiveTrack.RightHandProp = rProp;
            ActiveTrack.RightHandTransform = rTransform;
            ActiveTrack.LeftHandProp = lProp;
            ActiveTrack.LeftHandTransform = lTransform;

            AnimationStudioPlugin.Log?.LogInfo(
                $"[AnimationStudio] Hand props scanned -> R: '{rProp}{rTransform}', L: '{lProp}{lTransform}'"
            );
        }

        private static void ScanRightHand(CharacterCustomization cc, out string prop, out string transformSuffix)
        {
            Transform[] rightSockets = { cc.rh, cc.rhtwohand, cc.rhaxe, cc.rhspear, cc.rhjav };
            foreach (var sock in rightSockets)
            {
                if (TryReadSocketProp(sock, out prop, out transformSuffix))
                    return;
            }
            prop = string.Empty;
            transformSuffix = string.Empty;
        }

        private static void ScanLeftHand(CharacterCustomization cc, out string prop, out string transformSuffix)
        {
            Transform[] leftSockets = { cc.lh, cc.shieldHandLoc, cc.bowHandLoc };
            foreach (var sock in leftSockets)
            {
                if (TryReadSocketProp(sock, out prop, out transformSuffix))
                    return;
            }
            prop = string.Empty;
            transformSuffix = string.Empty;
        }

        private static bool TryReadSocketProp(Transform socket, out string prop, out string transformSuffix)
        {
            prop = string.Empty;
            transformSuffix = string.Empty;
            if (socket == null) return false;

            for (int i = 0; i < socket.childCount; i++)
            {
                Transform child = socket.GetChild(i);
                if (child != null && child.gameObject.activeInHierarchy)
                {
                    string cleanName = child.name.Replace("(Clone)", "").Trim();
                    prop = $"{socket.name}:{cleanName}";

                    Vector3 p = child.localPosition;
                    Vector3 r = child.localEulerAngles;
                    Vector3 s = child.localScale;

                    bool hasTransform =
                        p.sqrMagnitude > 1e-8f ||
                        r.sqrMagnitude > 1e-4f ||
                        (s - Vector3.one).sqrMagnitude > 1e-6f;

                    if (hasTransform)
                    {
                        var inv = System.Globalization.CultureInfo.InvariantCulture;
                        transformSuffix = string.Format(inv,
                            "|{0:F4},{1:F4},{2:F4}|{3:F2},{4:F2},{5:F2}|{6:F4},{7:F4},{8:F4}",
                            p.x, p.y, p.z,
                            r.x, r.y, r.z,
                            s.x, s.y, s.z);
                    }
                    return true;
                }
            }
            return false;
        }

        private void DetachCharacterFromFloor(CharacterCustomization cc)
        {
            if (cc == null || cc.anim == null || RM.code == null || RM.code.genericAvatar == null)
                return;

            AnimationStudioPlugin.Log?.LogInfo($"[AnimationStudio] DetachCharacterFromFloor called for {cc.name}, current avatar={cc.anim.avatar?.name}, rootPos={cc.transform.localPosition}");

            Vector3 savedRootPos = cc.transform.localPosition;
            Vector3 savedRootRot = cc.transform.localEulerAngles;
            var savedBones = new Dictionary<Transform, BonePose>();

            if (cc.bonesNeedSave != null)
            {
                foreach (Transform t in cc.bonesNeedSave)
                {
                    if (t == null || t == cc.transform) continue;
                    savedBones[t] = new BonePose
                    {
                        pos = t.localPosition,
                        rot = t.localEulerAngles
                    };
                }
            }

            var uiFreePose = Global.code != null ? Global.code.uiFreePose : null;
            if (uiFreePose != null)
            {
                global::Pose targetPose = uiFreePose.defaulPose;
                if (targetPose == null && RM.code.allFreePoses != null && RM.code.allFreePoses.items.Count > 0)
                {
                    var firstItem = RM.code.allFreePoses.items[0];
                    if (firstItem != null)
                        targetPose = firstItem.GetComponent<global::Pose>();
                }

                var prevSelected = uiFreePose.selectedCharacter;
                uiFreePose.selectedCharacter = cc.transform;
                try
                {
                    if (targetPose != null)
                        uiFreePose.PoseButtonClicked(targetPose);
                    else
                        cc.anim.avatar = RM.code.genericAvatar;
                }
                finally
                {
                    uiFreePose.selectedCharacter = prevSelected;

                    // Принудительно прогоняем кадр Animator сейчас, чтобы он не перезаписал кости в конце кадра
                    cc.anim.enabled = true;
                    cc.anim.Update(0f);

                    if (!uiFreePose.isCustomPoseMode)
                    {
                        uiFreePose.LetRuntimeTransformRun();
                    }

                    // Восстанавливаем исходную позу уже ПОСЛЕ того, как Animator отработал
                    cc.transform.localPosition = savedRootPos;
                    cc.transform.localEulerAngles = savedRootRot;
                    foreach (var kv in savedBones)
                    {
                        if (kv.Key != null)
                        {
                            kv.Key.localPosition = kv.Value.pos;
                            kv.Key.localEulerAngles = kv.Value.rot;
                        }
                    }
                    // Выключаем Animator после ребинда genericAvatar, чтобы он не перетирал позу в конце кадра
                    cc.anim.enabled = false;
                    _pendingRestoreChar = cc;
                    _pendingRestoreRootPos = savedRootPos;
                    _pendingRestoreRootRot = savedRootRot;
                    _pendingRestoreBones = savedBones;
                }
            }
            else
            {
                cc.anim.avatar = RM.code.genericAvatar;
            }
        }

        // Сборка PoseAnimationData для указанной дорожки с фильтрами, инфляцией и выпрямлением углов
        private static PoseAnimationData BuildPoseAnimationData(CharacterTrack track, BoneFilterProfile filter, bool bypassFilter = false)
        {
            Vector3 basePos = track.HasAnchor ? track.AnchorPos : Vector3.zero;
            Vector3 baseRot = track.HasAnchor ? track.AnchorRot : Vector3.zero;
            var keyframes = track.Keyframes;
            var f0 = keyframes[0];
            var data = new PoseAnimationData
            {
                name = track.AnimationName,
                rate = track.Rate,
                loop = track.Loop,
                reverse = track.Reverse,
                rightHandProp = string.IsNullOrWhiteSpace(track.RightHandProp) ? null : (track.RightHandProp.Trim() + track.RightHandTransform),
                leftHandProp = string.IsNullOrWhiteSpace(track.LeftHandProp) ? null : (track.LeftHandProp.Trim() + track.LeftHandTransform),
                startPos = ToArr(basePos + f0.rootPos),
                startRot = ToArr(baseRot + f0.rootRot)
            };

            // 1. Собираем все уникальные кости и проверяем по активному профилю фильтра
            var allBones = new HashSet<string>();
            foreach (var kf in keyframes)
                foreach (var b in kf.bones.Keys)
                    allBones.Add(b);

            var approvedBones = new List<string>();
            foreach (var boneName in allBones)
            {
                if (bypassFilter || filter.ShouldIncludeBone(boneName))
                {
                    approvedBones.Add(boneName);
                }
            }

            // 2. Заполняем boneStartDict для всех прошедших фильтр костей (стартовая поза фиксируется полностью)
            foreach (var boneName in approvedBones)
            {
                if (f0.bones.TryGetValue(boneName, out var startPose))
                {
                    data.boneStartDict[boneName] = new BoneDelta(ToArr(startPose.pos), ToArr(startPose.rot));
                }
            }

            // 3. Для дельт оставляем только те кости, которые реально двигались на протяжении таймлайна
            var animatedBones = new List<string>();
            foreach (var boneName in approvedBones)
            {
                if (CheckBoneMovedAcrossTimeline(keyframes, boneName, minAngle: 0.05f, minPos: 0.0005f))
                {
                    animatedBones.Add(boneName);
                }
            }

            // 4. Строим бесшовную цепочку дельт только для анимированных костей
            for (int i = 1; i < keyframes.Count; i++)
            {
                var curr = keyframes[i];
                var delta = new PoseAnimationDelta
                {
                    frames = Mathf.Max(1, curr.frames),
                    easeMode = curr.easeMode,
                    bezier = curr.bezier != null ? (float[])curr.bezier.Clone() : null,
                    endPosDelta = ToArr(curr.rootPos - f0.rootPos),
                    endRotDelta = ToArr(curr.rootRot - f0.rootRot)
                };

                foreach (var boneName in animatedBones)
                {
                    // Берем точку старта строго из финиша предыдущей дельты (или boneStartDict)
                    float[] prevPos = (i > 1 && data.deltas[i - 2].boneDatas.TryGetValue(boneName, out var prevDelta))
                        ? prevDelta.endPos
                        : (data.boneStartDict.TryGetValue(boneName, out var bStart) ? bStart.endPos : null);
                    float[] prevRot = (i > 1 && data.deltas[i - 2].boneDatas.TryGetValue(boneName, out var prevDeltaR))
                        ? prevDeltaR.endRot
                        : (data.boneStartDict.TryGetValue(boneName, out var bStartR) ? bStartR.endRot : null);

                    if (prevPos == null || prevRot == null) continue;

                    if (curr.bones.TryGetValue(boneName, out var targetPose))
                    {
                        delta.boneDatas[boneName] = new BoneDelta(
                            prevPos,
                            ToArr(targetPose.pos),
                            prevRot,
                            ToArr(targetPose.rot)
                        );
                    }
                    else
                    {
                        // Инфляция: если кость пропущена в кадре, фиксируем её на месте прошлого кадра
                        delta.boneDatas[boneName] = new BoneDelta(prevPos, prevPos, prevRot, prevRot);
                    }
                }

                data.deltas.Add(delta);
            }

            return data;
        }

        private static bool CheckBoneMovedAcrossTimeline(List<KeyframeEntry> keyframes, string boneName, float minAngle, float minPos)
        {
            if (keyframes == null || keyframes.Count < 2)
                return false;

            // Если кость появилась не с 0-го кадра, считаем её изменившейся
            if (!keyframes[0].bones.TryGetValue(boneName, out var basePose))
            {
                for (int i = 1; i < keyframes.Count; i++)
                {
                    if (keyframes[i].bones.ContainsKey(boneName)) return true;
                }
                return false;
            }

            for (int i = 1; i < keyframes.Count; i++)
            {
                if (!keyframes[i].bones.TryGetValue(boneName, out var p)) continue;
                if (Vector3.Distance(basePose.pos, p.pos) > minPos) return true;
                if (Mathf.Abs(Mathf.DeltaAngle(basePose.rot.x, p.rot.x)) > minAngle) return true;
                if (Mathf.Abs(Mathf.DeltaAngle(basePose.rot.y, p.rot.y)) > minAngle) return true;
                if (Mathf.Abs(Mathf.DeltaAngle(basePose.rot.z, p.rot.z)) > minAngle) return true;
            }
            return false;
        }

        private static float CleanFloat(float val)
        {
            if (Mathf.Abs(val) < 0.0001f) return 0f;
            return (float)Math.Round(val, 4);
        }

        private static float[] ToArr(Vector3 v) => new[] { CleanFloat(v.x), CleanFloat(v.y), CleanFloat(v.z) };

        private static Vector3 StraightenEuler(Vector3 start, Vector3 end)
        {
            return new Vector3(
            start.x + Mathf.DeltaAngle(start.x, end.x),
            start.y + Mathf.DeltaAngle(start.y, end.y),
            start.z + Mathf.DeltaAngle(start.z, end.z)
            );
        }
        private static Vector3 FromArr(float[] a) =>
        (a != null && a.Length >= 3) ? new Vector3(a[0], a[1], a[2]) : Vector3.zero;
    }
}