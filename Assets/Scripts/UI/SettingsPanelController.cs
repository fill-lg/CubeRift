using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace CubeRift
{
    /// <summary>
    /// Settings overlay only. It deliberately does not change GameState, cursor state or Time.timeScale.
    /// The owner of Title/Pause decides when to call Show/Hide.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SettingsPanelController : MonoBehaviour
    {
        [Header("Overlay")]
        [SerializeField] private GameObject overlay;
        [SerializeField] private Selectable firstSelected;

        [Header("Controls")]
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private Slider sensitivitySlider;
        [SerializeField] private Button fpsLimitButton;
        [SerializeField] private TMP_Text fpsLimitValueLabel;
        [SerializeField] private Toggle fullscreenToggle;
        [SerializeField] private Toggle reducedFlashesToggle;
        [SerializeField] private Toggle cameraShakeToggle;
        [SerializeField] private Button languageButton;
        [SerializeField] private Button backButton;

        private ThirdPersonCameraRig boundCamera;
        private DimensionAudioController boundAudio;
        private GameObject selectionBeforeShow;
        private bool refreshing;
        private Volume postProcessing;
        private VolumeProfile runtimeProfile;
        private Bloom bloom;
        private float baseBloomIntensity = -1f;

        /// <summary>
        /// Raised after every ApplyBindings and settings change. The integrator applies the snapshot
        /// to ThirdPersonCameraRig.ApplySettings and DimensionAudioController.ApplySettings.
        /// Null camera/audio references are allowed.
        /// </summary>
        public event Action<ThirdPersonCameraRig, DimensionAudioController, GameSettingsSnapshot> Applied;
        public event Action Closed;

        public bool IsVisible => overlay != null && overlay.activeSelf;

        private void Awake()
        {
            if (musicSlider != null) musicSlider.onValueChanged.AddListener(OnMusicChanged);
            if (sfxSlider != null) sfxSlider.onValueChanged.AddListener(OnSfxChanged);
            if (sensitivitySlider != null) sensitivitySlider.onValueChanged.AddListener(OnSensitivityChanged);
            if (fpsLimitButton != null) fpsLimitButton.onClick.AddListener(CycleFpsLimit);
            if (fullscreenToggle != null) fullscreenToggle.onValueChanged.AddListener(OnFullscreenChanged);
            if (reducedFlashesToggle != null) reducedFlashesToggle.onValueChanged.AddListener(OnReducedFlashesChanged);
            if (cameraShakeToggle != null) cameraShakeToggle.onValueChanged.AddListener(OnCameraShakeChanged);
            if (languageButton != null) languageButton.onClick.AddListener(ToggleLanguage);
            if (backButton != null) backButton.onClick.AddListener(Hide);
        }

        private void OnEnable()
        {
            GameSettings.Changed += OnSettingsChanged;
            RefreshControls();
        }

        private void Start() => ApplySettings();

        private void OnDisable() => GameSettings.Changed -= OnSettingsChanged;

        public void Show()
        {
            if (overlay == null)
            {
                Debug.LogWarning("SETTINGS PANEL: overlay is not bound", this);
                return;
            }

            if (!IsVisible && EventSystem.current != null)
                selectionBeforeShow = EventSystem.current.currentSelectedGameObject;
            overlay.SetActive(true);
            RefreshControls();
            SelectFirst();
        }

        public void Hide()
        {
            if (overlay == null) return;
            overlay.SetActive(false);
            Closed?.Invoke();

            if (EventSystem.current == null) return;
            if (selectionBeforeShow != null && selectionBeforeShow.activeInHierarchy)
                EventSystem.current.SetSelectedGameObject(selectionBeforeShow);
            else
                EventSystem.current.SetSelectedGameObject(null);
            selectionBeforeShow = null;
        }

        public void Toggle()
        {
            if (IsVisible) Hide();
            else Show();
        }

        /// <summary>Supplies runtime consumers and immediately raises Applied with the current snapshot.</summary>
        public void ApplyBindings(ThirdPersonCameraRig camera, DimensionAudioController audio)
        {
            boundCamera = camera;
            boundAudio = audio;
            ApplySettings();
        }

        private void OnSettingsChanged()
        {
            RefreshControls();
            ApplySettings();
        }

        private void ApplySettings()
        {
            GameSettingsSnapshot settings = GameSettings.Current;
            bool fullscreen = settings.Fullscreen && !GameSettings.IsQaIsolated;
            Screen.fullScreenMode = fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            ApplyReducedFlashes(settings.ReducedFlashes);
            Debug.Log($"SETTINGS APPLIED: {GameSettings.QaTel()} actual_fullscreen={(Screen.fullScreen ? 1 : 0)} actual_target_fps={Application.targetFrameRate} actual_vsync={QualitySettings.vSyncCount}", this);
            Applied?.Invoke(boundCamera, boundAudio, settings);
        }

        private void ApplyReducedFlashes(bool reduced)
        {
            if (postProcessing == null) postProcessing = FindAnyObjectByType<Volume>();
            if (postProcessing == null || postProcessing.sharedProfile == null) return;
            if (runtimeProfile == null)
            {
                runtimeProfile = Instantiate(postProcessing.sharedProfile);
                postProcessing.profile = runtimeProfile;
                if (runtimeProfile.TryGet(out bloom)) baseBloomIntensity = bloom.intensity.value;
            }
            if (bloom == null || baseBloomIntensity < 0f) return;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = baseBloomIntensity * (reduced ? 0.25f : 1f);
        }

        private void OnDestroy()
        {
            if (runtimeProfile != null) Destroy(runtimeProfile);
        }

        private void RefreshControls()
        {
            if (refreshing) return;
            refreshing = true;
            try
            {
                GameSettingsSnapshot settings = GameSettings.Current;
                if (musicSlider != null) musicSlider.SetValueWithoutNotify(settings.MusicVolume);
                if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(settings.SfxVolume);
                if (sensitivitySlider != null) sensitivitySlider.SetValueWithoutNotify(settings.CameraSensitivity);
                if (fpsLimitValueLabel != null)
                    fpsLimitValueLabel.text = settings.FpsLimit == GameSettings.UnlimitedFpsLimit
                        ? Localization.T("settings.fps_limit_unlimited")
                        : settings.FpsLimit.ToString(CultureInfo.InvariantCulture);
                if (fullscreenToggle != null) fullscreenToggle.SetIsOnWithoutNotify(settings.Fullscreen);
                if (reducedFlashesToggle != null) reducedFlashesToggle.SetIsOnWithoutNotify(settings.ReducedFlashes);
                if (cameraShakeToggle != null) cameraShakeToggle.SetIsOnWithoutNotify(settings.CameraShake);
            }
            finally
            {
                refreshing = false;
            }
        }

        private void SelectFirst()
        {
            if (EventSystem.current == null || firstSelected == null) return;
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(firstSelected.gameObject);
        }

        private void OnMusicChanged(float value)
        {
            if (!refreshing) GameSettings.SetMusicVolume(value);
        }

        private void OnSfxChanged(float value)
        {
            if (!refreshing) GameSettings.SetSfxVolume(value);
        }

        private void OnSensitivityChanged(float value)
        {
            if (!refreshing) GameSettings.SetCameraSensitivity(value);
        }

        private void CycleFpsLimit()
        {
            if (refreshing) return;
            int current = GameSettings.Current.FpsLimit;
            int next = GameSettings.DefaultFpsLimit;
            for (int i = 0; i < GameSettings.FpsLimitOptions.Count; i++)
            {
                if (GameSettings.FpsLimitOptions[i] != current) continue;
                next = GameSettings.FpsLimitOptions[(i + 1) % GameSettings.FpsLimitOptions.Count];
                break;
            }
            GameSettings.SetFpsLimit(next);
        }

        private void OnFullscreenChanged(bool value)
        {
            if (!refreshing) GameSettings.SetFullscreen(value);
        }

        private void OnReducedFlashesChanged(bool value)
        {
            if (!refreshing) GameSettings.SetReducedFlashes(value);
        }

        private void OnCameraShakeChanged(bool value)
        {
            if (!refreshing) GameSettings.SetCameraShake(value);
        }

        private void ToggleLanguage() =>
            Localization.SetLanguage(Localization.CurrentLanguage == Localization.Russian
                ? Localization.English
                : Localization.Russian);

        public string QaTel() => $"settings_visible={(IsVisible ? 1 : 0)} bloom={(bloom != null ? bloom.intensity.value : 0f):0.00} actual_fullscreen={(Screen.fullScreen ? 1 : 0)} {GameSettings.QaTel()}";
    }
}
