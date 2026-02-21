using System;
using System.Collections.Generic;
using PixelCrushers;
using PixelCrushers.DialogueSystem;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class StartSettingsPanel : BaseUI
{
    [Header("Layout")]
    [SerializeField] private Image         backdrop;
    [SerializeField] private RectTransform windowRoot;
    [SerializeField] private TMP_Text      titleText;
    [SerializeField] private TMP_Text      summaryText;

    [Header("Values")]
    [SerializeField] private TMP_Text languageValueText;
    [SerializeField] private TMP_Text resolutionValueText;
    [SerializeField] private TMP_Text fullscreenValueText;
    [SerializeField] private TMP_Text musicValueText;
    [SerializeField] private TMP_Text sfxValueText;
    [SerializeField] private TMP_Text muteValueText;
    [SerializeField] private TMP_Text autoSaveValueText;

    [Header("Buttons")]
    [SerializeField] private TitleBtn languageBtn;
    [SerializeField] private TitleBtn languagePrevBtn;
    [SerializeField] private TitleBtn languageNextBtn;
    [SerializeField] private TitleBtn resolutionPrevBtn;
    [SerializeField] private TitleBtn resolutionNextBtn;
    [SerializeField] private TitleBtn fullscreenBtn;
    [SerializeField] private TitleBtn musicDownBtn;
    [SerializeField] private TitleBtn musicUpBtn;
    [SerializeField] private TitleBtn sfxDownBtn;
    [SerializeField] private TitleBtn sfxUpBtn;
    [SerializeField] private TitleBtn muteBtn;
    [SerializeField] private TitleBtn autoSaveBtn;
    [SerializeField] private TitleBtn closeBtn;
    [SerializeField] private TitleBtn metaUnlockBtn;

    private const float VolumeStep = 0.1f;
    private static readonly string[] LanguageOptions = { "zh", "en" };

    private readonly List<Vector2Int> _resolutionOptions = new();
    private bool _bound;
    private bool _loggedMissingBindings;
    private int  _resolutionIndex;

    public static StartSettingsPanel EnsureRuntimePanel(Transform parent, TMP_Text template = null)
    {
        if (parent == null) return null;

        var panel = parent.GetComponentInChildren<StartSettingsPanel>(true);
        if (panel == null)
        {
            var go = new GameObject("StartSettingsPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image),
                                    typeof(StartSettingsPanel));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var image = go.GetComponent<Image>();
            image.color = Color.clear;
            image.raycastTarget = false;

            panel = go.GetComponent<StartSettingsPanel>();
        }

        panel.BuildRuntimeUiIfNeeded(template);
        panel.Hide();
        return panel;
    }

    private void Awake()
    {
        Hide();
    }

    public override void Show()
    {
        if (!EnsureBindings())
            BuildRuntimeUiIfNeeded(FindFallbackTemplateText());
        if (!EnsureBindings()) return;
        EnsureMetaUnlockButton();
        base.Show();
        BindButtons();
        ApplySavedSettingsToRuntime();
        RefreshView();
    }

    private void OnDestroy()
    {
        UnbindButtons();
    }

    public void ApplySavedSettingsToRuntime()
    {
        var setting = EnsureSetting();
        if (setting == null) return;

        BuildResolutionOptions();
        var changed = NormalizeSetting(setting);
        ApplyRuntime(setting);
        SaveSystemSever.I?.ApplyAutoSaveSetting();

        if (changed)
            SaveSystemSever.I?.MarkDirty();
    }

    public void RefreshView()
    {
        if (!EnsureBindings()) return;
        var setting = EnsureSetting();
        if (setting == null) return;

        BuildResolutionOptions();
        NormalizeSetting(setting);

        if (titleText != null)
        {
            titleText.text = "Game Settings";
            titleText.raycastTarget = false;
        }

        if (summaryText != null)
        {
            summaryText.text = "Changes apply immediately. Close to return.";
            summaryText.raycastTarget = false;
        }

        if (languageValueText != null)
            languageValueText.text = $"Language: {FormatLanguage(setting.LanguageCode)}";
        if (resolutionValueText != null)
            resolutionValueText.text = $"Resolution: {setting.ResolutionWidth} x {setting.ResolutionHeight}";
        if (fullscreenValueText != null)
            fullscreenValueText.text = $"Display: {(setting.FullScreen ? "Fullscreen" : "Windowed")}";
        if (musicValueText != null)
            musicValueText.text = $"Music Volume: {Mathf.RoundToInt(setting.MusicVolume * 100f)}%";
        if (sfxValueText != null)
            sfxValueText.text = $"SFX Volume: {Mathf.RoundToInt(setting.SfxVolume * 100f)}%";
        if (muteValueText != null)
            muteValueText.text = $"Mute: {(setting.Mute ? "ON" : "OFF")}";
        if (autoSaveValueText != null)
            autoSaveValueText.text = $"AutoSave: {(setting.AutoSave ? "ON" : "OFF")}";

        SetButtonLabel(languagePrevBtn, "<");
        SetButtonLabel(languageNextBtn, ">");
        SetButtonLabel(resolutionPrevBtn, "<");
        SetButtonLabel(resolutionNextBtn, ">");
        SetButtonLabel(fullscreenBtn, "Toggle");
        SetButtonLabel(musicDownBtn, "-");
        SetButtonLabel(musicUpBtn, "+");
        SetButtonLabel(sfxDownBtn, "-");
        SetButtonLabel(sfxUpBtn, "+");
        SetButtonLabel(muteBtn, "Toggle");
        SetButtonLabel(autoSaveBtn, "Toggle");
        SetButtonLabel(closeBtn, "Back");
        SetButtonLabel(metaUnlockBtn, "Meta Unlock");
        if (metaUnlockBtn != null)
            metaUnlockBtn.gameObject.SetActive(CanOpenMetaUnlockScene());
    }

    private void OnLanguagePrevClicked()
    {
        ShiftLanguage(-1);
    }

    private void OnLanguageNextClicked()
    {
        ShiftLanguage(1);
    }

    private void OnLanguageClicked()
    {
        // Backward-compatible with legacy single "LanguageBtn".
        ShiftLanguage(1);
    }

    private void ShiftLanguage(int delta)
    {
        var setting = EnsureAndNormalizeSetting();
        if (setting == null) return;

        var current = NormalizeLanguageCode(setting.LanguageCode);
        var index = Array.IndexOf(LanguageOptions, current);
        if (index < 0) index = 0;

        index += delta;
        while (index < 0) index += LanguageOptions.Length;
        index %= LanguageOptions.Length;
        setting.LanguageCode = LanguageOptions[index];

        ApplyRuntime(setting);
        SaveSystemSever.I?.MarkDirty();
        RefreshView();
    }

    private void OnResolutionPrevClicked()
    {
        var setting = EnsureAndNormalizeSetting();
        if (setting == null) return;
        if (_resolutionOptions.Count == 0) return;

        _resolutionIndex--;
        if (_resolutionIndex < 0)
            _resolutionIndex = _resolutionOptions.Count - 1;

        ApplyResolutionSelection(setting);
    }

    private void OnResolutionNextClicked()
    {
        var setting = EnsureAndNormalizeSetting();
        if (setting == null) return;
        if (_resolutionOptions.Count == 0) return;

        _resolutionIndex++;
        if (_resolutionIndex >= _resolutionOptions.Count)
            _resolutionIndex = 0;

        ApplyResolutionSelection(setting);
    }

    private void OnFullscreenClicked()
    {
        var setting = EnsureAndNormalizeSetting();
        if (setting == null) return;
        setting.FullScreen = !setting.FullScreen;
        ApplyRuntime(setting);
        SaveSystemSever.I?.MarkDirty();
        RefreshView();
    }

    private void OnMusicDownClicked()
    {
        var setting = EnsureAndNormalizeSetting();
        if (setting == null) return;
        setting.MusicVolume = Mathf.Clamp01(setting.MusicVolume - VolumeStep);
        ApplyRuntime(setting);
        SaveSystemSever.I?.MarkDirty();
        RefreshView();
    }

    private void OnMusicUpClicked()
    {
        var setting = EnsureAndNormalizeSetting();
        if (setting == null) return;
        setting.MusicVolume = Mathf.Clamp01(setting.MusicVolume + VolumeStep);
        ApplyRuntime(setting);
        SaveSystemSever.I?.MarkDirty();
        RefreshView();
    }

    private void OnSfxDownClicked()
    {
        var setting = EnsureAndNormalizeSetting();
        if (setting == null) return;
        setting.SfxVolume = Mathf.Clamp01(setting.SfxVolume - VolumeStep);
        ApplyRuntime(setting);
        SaveSystemSever.I?.MarkDirty();
        RefreshView();
    }

    private void OnSfxUpClicked()
    {
        var setting = EnsureAndNormalizeSetting();
        if (setting == null) return;
        setting.SfxVolume = Mathf.Clamp01(setting.SfxVolume + VolumeStep);
        ApplyRuntime(setting);
        SaveSystemSever.I?.MarkDirty();
        RefreshView();
    }

    private void OnMuteClicked()
    {
        var setting = EnsureAndNormalizeSetting();
        if (setting == null) return;
        setting.Mute = !setting.Mute;
        ApplyRuntime(setting);
        SaveSystemSever.I?.MarkDirty();
        RefreshView();
    }

    private void OnAutoSaveClicked()
    {
        var setting = EnsureAndNormalizeSetting();
        if (setting == null) return;
        setting.AutoSave = !setting.AutoSave;
        SaveSystemSever.I?.ApplyAutoSaveSetting();
        SaveSystemSever.I?.MarkDirty();
        RefreshView();
    }

    private void OnCloseClicked()
    {
        Hide();
    }

    private void OnMetaUnlockClicked()
    {
        if (!CanOpenMetaUnlockScene())
            return;

        Hide();
        var sceneFlow = _flow ?? GlobalUIManager?.SceneFlow;
        if (sceneFlow == null)
        {
            Debug.LogError("[StartSettingsPanel] SceneFlow is null, cannot open MetaUnlock scene.");
            return;
        }

        sceneFlow.LoadScene(AppScene.MetaUnlock);
    }

    private void ApplyResolutionSelection(SaveSystemClass.GameSettingSaveData setting)
    {
        if (_resolutionOptions.Count == 0) return;
        _resolutionIndex = Mathf.Clamp(_resolutionIndex, 0, _resolutionOptions.Count - 1);
        var selected = _resolutionOptions[_resolutionIndex];
        setting.ResolutionWidth = selected.x;
        setting.ResolutionHeight = selected.y;
        ApplyRuntime(setting);
        SaveSystemSever.I?.MarkDirty();
        RefreshView();
    }

    private void ApplyRuntime(SaveSystemClass.GameSettingSaveData setting)
    {
        if (setting == null) return;

        setting.EnsureValid();
        setting.LanguageCode = NormalizeLanguageCode(setting.LanguageCode);

        ApplyLanguage(setting.LanguageCode);
        ApplyResolution(setting.ResolutionWidth, setting.ResolutionHeight, setting.FullScreen);

        var audio = AudioSystem.Instance;
        audio.SetMusicVolume(setting.MusicVolume);
        audio.SetSFXVolume(setting.SfxVolume);
        audio.SetMute(setting.Mute);
    }

    private SaveSystemClass.GameSettingSaveData EnsureAndNormalizeSetting()
    {
        var setting = EnsureSetting();
        if (setting == null) return null;

        BuildResolutionOptions();
        NormalizeSetting(setting);
        return setting;
    }

    private SaveSystemClass.GameSettingSaveData EnsureSetting()
    {
        if (!DataStream.TryGetExisting(out var ds) || ds == null)
            return null;

        ds.GameSetting ??= new SaveSystemClass.GameSettingSaveData();
        ds.GameSetting.EnsureValid();
        return ds.GameSetting;
    }

    private bool NormalizeSetting(SaveSystemClass.GameSettingSaveData setting)
    {
        if (setting == null) return false;

        var changed = false;
        setting.EnsureValid();

        var normalizedLanguage = NormalizeLanguageCode(setting.LanguageCode);
        if (!string.Equals(normalizedLanguage, setting.LanguageCode, StringComparison.OrdinalIgnoreCase))
        {
            setting.LanguageCode = normalizedLanguage;
            changed = true;
        }

        var normalizedMusic = Mathf.Clamp01(setting.MusicVolume);
        if (!Mathf.Approximately(normalizedMusic, setting.MusicVolume))
        {
            setting.MusicVolume = normalizedMusic;
            changed = true;
        }

        var normalizedSfx = Mathf.Clamp01(setting.SfxVolume);
        if (!Mathf.Approximately(normalizedSfx, setting.SfxVolume))
        {
            setting.SfxVolume = normalizedSfx;
            changed = true;
        }

        if (_resolutionOptions.Count > 0)
        {
            if (!TryFindResolutionIndex(setting.ResolutionWidth, setting.ResolutionHeight, out _resolutionIndex))
            {
                _resolutionIndex = FindNearestResolutionIndex(setting.ResolutionWidth, setting.ResolutionHeight);
                var nearest = _resolutionOptions[_resolutionIndex];
                if (setting.ResolutionWidth != nearest.x || setting.ResolutionHeight != nearest.y)
                {
                    setting.ResolutionWidth = nearest.x;
                    setting.ResolutionHeight = nearest.y;
                    changed = true;
                }
            }
        }

        return changed;
    }

    private void BuildResolutionOptions()
    {
        _resolutionOptions.Clear();
        var seen = new HashSet<long>();
        var resolutions = Screen.resolutions;
        for (var i = 0; i < resolutions.Length; i++)
        {
            var width = resolutions[i].width;
            var height = resolutions[i].height;
            var key = ((long)width << 32) | (uint)height;
            if (!seen.Add(key)) continue;
            _resolutionOptions.Add(new Vector2Int(width, height));
        }

        if (_resolutionOptions.Count == 0)
            _resolutionOptions.Add(new Vector2Int(Mathf.Max(640, Screen.width), Mathf.Max(360, Screen.height)));

        _resolutionOptions.Sort((a, b) =>
        {
            var areaA = a.x * a.y;
            var areaB = b.x * b.y;
            var areaCompare = areaA.CompareTo(areaB);
            if (areaCompare != 0) return areaCompare;
            return a.x.CompareTo(b.x);
        });
    }

    private bool TryFindResolutionIndex(int width, int height, out int index)
    {
        for (var i = 0; i < _resolutionOptions.Count; i++)
        {
            var item = _resolutionOptions[i];
            if (item.x != width || item.y != height) continue;
            index = i;
            return true;
        }

        index = -1;
        return false;
    }

    private int FindNearestResolutionIndex(int width, int height)
    {
        if (_resolutionOptions.Count == 0) return 0;

        var targetArea = width * height;
        var nearestIndex = 0;
        var nearestDiff = int.MaxValue;
        for (var i = 0; i < _resolutionOptions.Count; i++)
        {
            var candidate = _resolutionOptions[i];
            var diff = Mathf.Abs(candidate.x * candidate.y - targetArea);
            if (diff >= nearestDiff) continue;
            nearestDiff = diff;
            nearestIndex = i;
        }

        return nearestIndex;
    }

    private static string NormalizeLanguageCode(string languageCode)
    {
        if (string.IsNullOrWhiteSpace(languageCode)) return "zh";

        var normalized = languageCode.Trim().ToLowerInvariant();
        if (normalized.StartsWith("zh")) return "zh";
        if (normalized.StartsWith("en")) return "en";
        return "zh";
    }

    private static string FormatLanguage(string languageCode)
    {
        return NormalizeLanguageCode(languageCode) switch
        {
            "en" => "English (en)",
            _ => "Chinese (zh)"
        };
    }

    private static void ApplyLanguage(string languageCode)
    {
        var code = NormalizeLanguageCode(languageCode);
        Localization.language = code;

        var uiManager = UILocalizationManager.instance;
        if (uiManager != null)
            uiManager.currentLanguage = code;

        PlayerPrefs.SetString("Language", code);
        PlayerPrefs.Save();
    }

    private static void ApplyResolution(int width, int height, bool fullScreen)
    {
        width = Mathf.Max(640, width);
        height = Mathf.Max(360, height);

        if (Screen.width == width && Screen.height == height && Screen.fullScreen == fullScreen)
            return;

        Screen.SetResolution(width, height, fullScreen);
    }

    private void BindButtons()
    {
        if (_bound) return;
        _bound = true;
        EnsureLanguageStepperButtons();
        EnsureMetaUnlockButton();

        Bind(languagePrevBtn, OnLanguagePrevClicked);
        Bind(languageNextBtn, OnLanguageNextClicked);
        Bind(languageBtn, OnLanguageClicked);
        Bind(resolutionPrevBtn, OnResolutionPrevClicked);
        Bind(resolutionNextBtn, OnResolutionNextClicked);
        Bind(fullscreenBtn, OnFullscreenClicked);
        Bind(musicDownBtn, OnMusicDownClicked);
        Bind(musicUpBtn, OnMusicUpClicked);
        Bind(sfxDownBtn, OnSfxDownClicked);
        Bind(sfxUpBtn, OnSfxUpClicked);
        Bind(muteBtn, OnMuteClicked);
        Bind(autoSaveBtn, OnAutoSaveClicked);
        Bind(closeBtn, OnCloseClicked);
        Bind(metaUnlockBtn, OnMetaUnlockClicked);
    }

    private void UnbindButtons()
    {
        if (!_bound) return;
        _bound = false;

        Unbind(languagePrevBtn, OnLanguagePrevClicked);
        Unbind(languageNextBtn, OnLanguageNextClicked);
        Unbind(languageBtn, OnLanguageClicked);
        Unbind(resolutionPrevBtn, OnResolutionPrevClicked);
        Unbind(resolutionNextBtn, OnResolutionNextClicked);
        Unbind(fullscreenBtn, OnFullscreenClicked);
        Unbind(musicDownBtn, OnMusicDownClicked);
        Unbind(musicUpBtn, OnMusicUpClicked);
        Unbind(sfxDownBtn, OnSfxDownClicked);
        Unbind(sfxUpBtn, OnSfxUpClicked);
        Unbind(muteBtn, OnMuteClicked);
        Unbind(autoSaveBtn, OnAutoSaveClicked);
        Unbind(closeBtn, OnCloseClicked);
        Unbind(metaUnlockBtn, OnMetaUnlockClicked);
    }

    private TMP_Text FindFallbackTemplateText()
    {
        var selfTemplate = GetComponentInChildren<TextMeshProUGUI>(true);
        if (selfTemplate != null) return selfTemplate;

        var canvas = GetComponentInParent<Canvas>();
        return canvas != null ? canvas.GetComponentInChildren<TextMeshProUGUI>(true) : null;
    }

    private void BuildRuntimeUiIfNeeded(TMP_Text template)
    {
        if (HasAllBindings()) return;

        var rootRect = transform as RectTransform;
        if (rootRect != null)
        {
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.pivot = new Vector2(0.5f, 0.5f);
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;
        }

        if (GetComponent<CanvasRenderer>() == null)
            gameObject.AddComponent<CanvasRenderer>();
        var rootImage = GetComponent<Image>();
        if (rootImage == null) rootImage = gameObject.AddComponent<Image>();
        rootImage.color = Color.clear;
        rootImage.raycastTarget = false;

        var backdropRect = EnsureImagePanel(transform, "Backdrop",
                                            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                                            Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.62f));
        backdrop = backdropRect.GetComponent<Image>();

        var windowRect = EnsureImagePanel(transform, "Window",
                                          new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                                          Vector2.zero, new Vector2(900f, 560f), new Color(0.08f, 0.11f, 0.16f, 0.96f));
        windowRoot = windowRect;

        titleText = EnsureTmpText(windowRect, "Title", template, 34f, TextAlignmentOptions.Center,
                                  new Vector2(0.06f, 0.88f), new Vector2(0.94f, 0.97f), new Vector2(0.5f, 0.5f),
                                  Vector2.zero, Vector2.zero, "Game Settings");
        summaryText = EnsureTmpText(windowRect, "Summary", template, 20f, TextAlignmentOptions.MidlineLeft,
                                    new Vector2(0.06f, 0.04f), new Vector2(0.70f, 0.12f), new Vector2(0.5f, 0.5f),
                                    Vector2.zero, Vector2.zero, "Changes apply immediately.");

        languageValueText = EnsureTmpText(windowRect, "LanguageValueText", template, 22f, TextAlignmentOptions.MidlineLeft,
                                          new Vector2(0.06f, 0.74f), new Vector2(0.66f, 0.82f), new Vector2(0.5f, 0.5f),
                                          Vector2.zero, Vector2.zero, "Language: Chinese (zh)");
        resolutionValueText = EnsureTmpText(windowRect, "ResolutionValueText", template, 22f, TextAlignmentOptions.MidlineLeft,
                                            new Vector2(0.06f, 0.64f), new Vector2(0.66f, 0.72f), new Vector2(0.5f, 0.5f),
                                            Vector2.zero, Vector2.zero, "Resolution: 1920 x 1080");
        fullscreenValueText = EnsureTmpText(windowRect, "FullscreenValueText", template, 22f, TextAlignmentOptions.MidlineLeft,
                                            new Vector2(0.06f, 0.54f), new Vector2(0.66f, 0.62f), new Vector2(0.5f, 0.5f),
                                            Vector2.zero, Vector2.zero, "Display: Fullscreen");
        musicValueText = EnsureTmpText(windowRect, "MusicValueText", template, 22f, TextAlignmentOptions.MidlineLeft,
                                       new Vector2(0.06f, 0.44f), new Vector2(0.66f, 0.52f), new Vector2(0.5f, 0.5f),
                                       Vector2.zero, Vector2.zero, "Music Volume: 100%");
        sfxValueText = EnsureTmpText(windowRect, "SfxValueText", template, 22f, TextAlignmentOptions.MidlineLeft,
                                     new Vector2(0.06f, 0.34f), new Vector2(0.66f, 0.42f), new Vector2(0.5f, 0.5f),
                                     Vector2.zero, Vector2.zero, "SFX Volume: 100%");
        muteValueText = EnsureTmpText(windowRect, "MuteValueText", template, 22f, TextAlignmentOptions.MidlineLeft,
                                      new Vector2(0.06f, 0.24f), new Vector2(0.66f, 0.32f), new Vector2(0.5f, 0.5f),
                                      Vector2.zero, Vector2.zero, "Mute: OFF");
        autoSaveValueText = EnsureTmpText(windowRect, "AutoSaveValueText", template, 22f, TextAlignmentOptions.MidlineLeft,
                                          new Vector2(0.06f, 0.14f), new Vector2(0.66f, 0.22f), new Vector2(0.5f, 0.5f),
                                          Vector2.zero, Vector2.zero, "AutoSave: ON");

        languagePrevBtn = EnsureTitleBtn(windowRect, "LanguagePrevBtn", template, "<",
                                         new Vector2(0.70f, 0.74f), new Vector2(0.80f, 0.82f),
                                         new Color(0.24f, 0.24f, 0.24f, 0.92f));
        languageNextBtn = EnsureTitleBtn(windowRect, "LanguageNextBtn", template, ">",
                                         new Vector2(0.82f, 0.74f), new Vector2(0.92f, 0.82f),
                                         new Color(0.24f, 0.24f, 0.24f, 0.92f));
        resolutionPrevBtn = EnsureTitleBtn(windowRect, "ResolutionPrevBtn", template, "<",
                                           new Vector2(0.70f, 0.64f), new Vector2(0.80f, 0.72f),
                                           new Color(0.24f, 0.24f, 0.24f, 0.92f));
        resolutionNextBtn = EnsureTitleBtn(windowRect, "ResolutionNextBtn", template, ">",
                                           new Vector2(0.82f, 0.64f), new Vector2(0.92f, 0.72f),
                                           new Color(0.24f, 0.24f, 0.24f, 0.92f));
        fullscreenBtn = EnsureTitleBtn(windowRect, "FullscreenBtn", template, "Toggle",
                                       new Vector2(0.70f, 0.54f), new Vector2(0.92f, 0.62f),
                                       new Color(0.24f, 0.40f, 0.34f, 0.92f));
        musicDownBtn = EnsureTitleBtn(windowRect, "MusicDownBtn", template, "-",
                                      new Vector2(0.70f, 0.44f), new Vector2(0.80f, 0.52f),
                                      new Color(0.24f, 0.24f, 0.24f, 0.92f));
        musicUpBtn = EnsureTitleBtn(windowRect, "MusicUpBtn", template, "+",
                                    new Vector2(0.82f, 0.44f), new Vector2(0.92f, 0.52f),
                                    new Color(0.24f, 0.24f, 0.24f, 0.92f));
        sfxDownBtn = EnsureTitleBtn(windowRect, "SfxDownBtn", template, "-",
                                    new Vector2(0.70f, 0.34f), new Vector2(0.80f, 0.42f),
                                    new Color(0.24f, 0.24f, 0.24f, 0.92f));
        sfxUpBtn = EnsureTitleBtn(windowRect, "SfxUpBtn", template, "+",
                                  new Vector2(0.82f, 0.34f), new Vector2(0.92f, 0.42f),
                                  new Color(0.24f, 0.24f, 0.24f, 0.92f));
        muteBtn = EnsureTitleBtn(windowRect, "MuteBtn", template, "Toggle",
                                 new Vector2(0.70f, 0.24f), new Vector2(0.92f, 0.32f),
                                 new Color(0.34f, 0.28f, 0.52f, 0.92f));
        autoSaveBtn = EnsureTitleBtn(windowRect, "AutoSaveBtn", template, "Toggle",
                                     new Vector2(0.70f, 0.14f), new Vector2(0.92f, 0.22f),
                                     new Color(0.30f, 0.36f, 0.22f, 0.92f));
        closeBtn = EnsureTitleBtn(windowRect, "CloseBtn", template, "Back",
                                  new Vector2(0.74f, 0.04f), new Vector2(0.92f, 0.12f),
                                  new Color(0.44f, 0.24f, 0.24f, 0.92f));
        metaUnlockBtn = EnsureTitleBtn(windowRect, "MetaUnlockBtn", template, "Meta Unlock",
                                       new Vector2(0.50f, 0.04f), new Vector2(0.68f, 0.12f),
                                       new Color(0.24f, 0.36f, 0.50f, 0.92f));

        _loggedMissingBindings = false;
    }

    private void EnsureLanguageStepperButtons()
    {
        if (windowRoot == null) return;

        TMP_Text template = titleText;
        template ??= summaryText;
        template ??= languageValueText;
        template ??= FindFallbackTemplateText();

        languagePrevBtn = EnsureTitleBtn(windowRoot, "LanguagePrevBtn", template, "<",
                                         new Vector2(0.70f, 0.74f), new Vector2(0.80f, 0.82f),
                                         new Color(0.24f, 0.24f, 0.24f, 0.92f));
        languageNextBtn = EnsureTitleBtn(windowRoot, "LanguageNextBtn", template, ">",
                                         new Vector2(0.82f, 0.74f), new Vector2(0.92f, 0.82f),
                                         new Color(0.24f, 0.24f, 0.24f, 0.92f));

        if (languageBtn != null && languageBtn != languagePrevBtn && languageBtn != languageNextBtn)
            languageBtn.gameObject.SetActive(false);
    }

    private void EnsureMetaUnlockButton()
    {
        if (metaUnlockBtn != null) return;
        if (windowRoot == null) return;

        TMP_Text template = titleText;
        template ??= summaryText;
        template ??= FindFallbackTemplateText();
        metaUnlockBtn = EnsureTitleBtn(windowRoot, "MetaUnlockBtn", template, "Meta Unlock",
                                       new Vector2(0.50f, 0.04f), new Vector2(0.68f, 0.12f),
                                       new Color(0.24f, 0.36f, 0.50f, 0.92f));
    }

    private bool CanOpenMetaUnlockScene()
    {
        var sceneFlow = _flow ?? GlobalUIManager?.SceneFlow;
        if (sceneFlow == null) return true;
        return sceneFlow.CurrentScene != AppScene.Game;
    }

    private static RectTransform EnsureRect(Transform parent, string name)
    {
        var existing = parent.Find(name) as RectTransform;
        if (existing != null) return existing;

        var go = new GameObject(name, typeof(RectTransform));
        var rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.localScale = Vector3.one;
        return rect;
    }

    private static RectTransform EnsureImagePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
                                                  Vector2 anchoredPosition, Vector2 sizeDelta, Color color)
    {
        var rect = EnsureRect(parent, name);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = sizeDelta;

        if (rect.GetComponent<CanvasRenderer>() == null)
            rect.gameObject.AddComponent<CanvasRenderer>();
        var image = rect.GetComponent<Image>();
        if (image == null) image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        return rect;
    }

    private static TMP_Text EnsureTmpText(Transform parent, string name, TMP_Text template, float fontSize, TextAlignmentOptions alignment,
                                          Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 offsetMin, Vector2 offsetMax,
                                          string defaultText)
    {
        var rect = EnsureRect(parent, name);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;

        if (rect.GetComponent<CanvasRenderer>() == null)
            rect.gameObject.AddComponent<CanvasRenderer>();
        var text = rect.GetComponent<TextMeshProUGUI>();
        if (text == null) text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.enableWordWrapping = true;
        text.raycastTarget = false;
        if (template != null)
        {
            text.font = template.font;
            text.fontSharedMaterial = template.fontSharedMaterial;
            text.color = template.color;
        }
        else
        {
            text.color = Color.white;
        }

        if (string.IsNullOrWhiteSpace(text.text))
            text.text = defaultText;
        return text;
    }

    private static TitleBtn EnsureTitleBtn(Transform parent, string name, TMP_Text template, string label, Vector2 anchorMin,
                                           Vector2 anchorMax, Color color)
    {
        var rect = EnsureImagePanel(parent, name, anchorMin, anchorMax, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, color);
        var button = rect.GetComponent<Button>();
        if (button == null) button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = rect.GetComponent<Image>();

        var titleBtn = rect.GetComponent<TitleBtn>();
        if (titleBtn == null) titleBtn = rect.gameObject.AddComponent<TitleBtn>();
        titleBtn.self = button;
        titleBtn.Text = EnsureButtonText(rect, template, label);
        return titleBtn;
    }

    private static TMP_Text EnsureButtonText(RectTransform buttonRect, TMP_Text template, string text)
    {
        var textRect = buttonRect.Find("Text") as RectTransform;
        if (textRect == null)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            textRect = go.GetComponent<RectTransform>();
            textRect.SetParent(buttonRect, false);
        }

        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(4f, 2f);
        textRect.offsetMax = new Vector2(-4f, -2f);

        if (textRect.GetComponent<CanvasRenderer>() == null)
            textRect.gameObject.AddComponent<CanvasRenderer>();
        var tmp = textRect.GetComponent<TextMeshProUGUI>();
        if (tmp == null) tmp = textRect.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = 22f;
        tmp.alignment = TextAlignmentOptions.Midline;
        tmp.enableWordWrapping = false;
        tmp.raycastTarget = false;
        if (template != null)
        {
            tmp.font = template.font;
            tmp.fontSharedMaterial = template.fontSharedMaterial;
            tmp.color = template.color;
        }
        else
        {
            tmp.color = Color.white;
        }

        return tmp;
    }

    private bool HasAllBindings()
    {
        return backdrop != null &&
               windowRoot != null &&
               titleText != null &&
               summaryText != null &&
               languageValueText != null &&
               resolutionValueText != null &&
               fullscreenValueText != null &&
               musicValueText != null &&
               sfxValueText != null &&
               muteValueText != null &&
               autoSaveValueText != null &&
               languagePrevBtn != null &&
               languageNextBtn != null &&
               resolutionPrevBtn != null &&
               resolutionNextBtn != null &&
               fullscreenBtn != null &&
               musicDownBtn != null &&
               musicUpBtn != null &&
               sfxDownBtn != null &&
               sfxUpBtn != null &&
               muteBtn != null &&
               autoSaveBtn != null &&
               closeBtn != null;
    }

    private bool EnsureBindings()
    {
        EnsureLanguageStepperButtons();
        EnsureMetaUnlockButton();
        if (HasAllBindings())
        {
            _loggedMissingBindings = false;
            return true;
        }

        if (!_loggedMissingBindings)
        {
            _loggedMissingBindings = true;
            Debug.LogWarning("[StartSettingsPanel] Missing prefab bindings. Fallback runtime UI build is being used.");
        }

        BuildRuntimeUiIfNeeded(FindFallbackTemplateText());
        EnsureLanguageStepperButtons();
        EnsureMetaUnlockButton();
        if (HasAllBindings())
        {
            _loggedMissingBindings = false;
            return true;
        }

        Debug.LogError("[StartSettingsPanel] Missing bindings after runtime build fallback.");
        return false;
    }

    private static void SetButtonLabel(TitleBtn button, string label)
    {
        if (button?.Text == null) return;
        button.Text.text = label;
    }

    private static void Bind(TitleBtn button, UnityAction action)
    {
        if (button?.self == null) return;
        button.self.onClick.RemoveListener(action);
        button.self.onClick.AddListener(action);
    }

    private static void Unbind(TitleBtn button, UnityAction action)
    {
        if (button?.self == null) return;
        button.self.onClick.RemoveListener(action);
    }
}
