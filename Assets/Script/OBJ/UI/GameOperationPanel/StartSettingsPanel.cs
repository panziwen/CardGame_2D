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
    private const           float      VolumeStep      = 0.1f;
    private static readonly Language[] LanguageOptions = { Language.Chinese, Language.English };

    [Header("Layout")] [SerializeField] private Image backdrop;

    [SerializeField] private RectTransform windowRoot;
    [SerializeField] private TMP_Text      titleText;
    [SerializeField] private TMP_Text      summaryText;

    [Header("Values")] [SerializeField] private TMP_Text languageValueText;

    [SerializeField] private TMP_Text resolutionValueText;
    [SerializeField] private TMP_Text fullscreenValueText;
    [SerializeField] private TMP_Text musicValueText;
    [SerializeField] private TMP_Text sfxValueText;
    [SerializeField] private TMP_Text muteValueText;
    [SerializeField] private TMP_Text autoSaveValueText;

    [Header("Buttons")] [SerializeField] private TitleBtn languageBtn;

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

    private readonly List<Vector2Int> _resolutionOptions = new();
    private          bool             _bound;
    private          bool             _loggedMissingBindings;
    private          int              _resolutionIndex;

    private void Awake()
    {
        Hide();
    }

    private void OnDestroy()
    {
        UnbindButtons();
    }

    public static StartSettingsPanel EnsureRuntimePanel(Transform parent, TMP_Text template = null)
    {
        if (parent == null) return null;

        var panel = parent.GetComponentInChildren<StartSettingsPanel>(true);
        if (panel == null)
            Debug.LogError("[StartSettingsPanel] Missing prefab instance under parent. Runtime UI creation is disabled.");
        else
            panel.Hide();
        return panel;
    }

    public override void Show()
    {
        if (!EnsureBindings()) return;
        base.Show();
        BindButtons();
        ApplySavedSettingsToRuntime();
        RefreshView();
        PlayOpenTransition();
    }

    public override void Hide()
    {
        base.Hide();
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
            titleText.text          = "Game Settings";
            titleText.raycastTarget = false;
        }

        if (summaryText != null)
        {
            summaryText.text          = "Changes apply immediately.";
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

        SetButtonLabel(languagePrevBtn,   "<");
        SetButtonLabel(languageNextBtn,   ">");
        SetButtonLabel(resolutionPrevBtn, "<");
        SetButtonLabel(resolutionNextBtn, ">");
        SetButtonLabel(fullscreenBtn,     "Toggle");
        SetButtonLabel(musicDownBtn,      "-");
        SetButtonLabel(musicUpBtn,        "+");
        SetButtonLabel(sfxDownBtn,        "-");
        SetButtonLabel(sfxUpBtn,          "+");
        SetButtonLabel(muteBtn,           "Toggle");
        SetButtonLabel(autoSaveBtn,       "Toggle");
        SetButtonLabel(closeBtn,          "Back");
        SetButtonLabel(metaUnlockBtn,     "Meta Unlock");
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

        var index            = Array.IndexOf(LanguageOptions, setting.LanguageCode);
        if (index < 0) index = 0;

        index += delta;
        while (index < 0) index += LanguageOptions.Length;
        index                %= LanguageOptions.Length;
        setting.LanguageCode =  LanguageOptions[index];

        ApplyRuntime(setting);
        SaveSystemSever.I?.MarkDirty();
        RefreshView();
    }

    private void OnResolutionPrevClicked()
    {
        var setting = EnsureAndNormalizeSetting();
        if (setting                  == null) return;
        if (_resolutionOptions.Count == 0) return;

        _resolutionIndex--;
        if (_resolutionIndex < 0)
            _resolutionIndex = _resolutionOptions.Count - 1;

        ApplyResolutionSelection(setting);
    }

    private void OnResolutionNextClicked()
    {
        var setting = EnsureAndNormalizeSetting();
        if (setting                  == null) return;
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
        PlayCloseTransition();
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
        setting.ResolutionWidth  = selected.x;
        setting.ResolutionHeight = selected.y;
        ApplyRuntime(setting);
        SaveSystemSever.I?.MarkDirty();
        RefreshView();
    }

    private void ApplyRuntime(SaveSystemClass.GameSettingSaveData setting)
    {
        if (setting == null) return;

        setting.EnsureValid();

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

        var normalizedMusic = Mathf.Clamp01(setting.MusicVolume);
        if (!Mathf.Approximately(normalizedMusic, setting.MusicVolume))
        {
            setting.MusicVolume = normalizedMusic;
            changed             = true;
        }

        var normalizedSfx = Mathf.Clamp01(setting.SfxVolume);
        if (!Mathf.Approximately(normalizedSfx, setting.SfxVolume))
        {
            setting.SfxVolume = normalizedSfx;
            changed           = true;
        }

        if (_resolutionOptions.Count > 0)
            if (!TryFindResolutionIndex(setting.ResolutionWidth, setting.ResolutionHeight, out _resolutionIndex))
            {
                _resolutionIndex = FindNearestResolutionIndex(setting.ResolutionWidth, setting.ResolutionHeight);
                var nearest = _resolutionOptions[_resolutionIndex];
                if (setting.ResolutionWidth != nearest.x || setting.ResolutionHeight != nearest.y)
                {
                    setting.ResolutionWidth  = nearest.x;
                    setting.ResolutionHeight = nearest.y;
                    changed                  = true;
                }
            }

        return changed;
    }

    private void BuildResolutionOptions()
    {
        _resolutionOptions.Clear();
        var seen        = new HashSet<long>();
        var resolutions = Screen.resolutions;
        for (var i = 0; i < resolutions.Length; i++)
        {
            var width  = resolutions[i].width;
            var height = resolutions[i].height;
            var key    = ((long)width << 32) | (uint)height;
            if (!seen.Add(key)) continue;
            _resolutionOptions.Add(new Vector2Int(width, height));
        }

        if (_resolutionOptions.Count == 0)
            _resolutionOptions.Add(new Vector2Int(Mathf.Max(640, Screen.width), Mathf.Max(360, Screen.height)));

        _resolutionOptions.Sort((a, b) =>
        {
            var areaA       = a.x * a.y;
            var areaB       = b.x * b.y;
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

        var targetArea   = width * height;
        var nearestIndex = 0;
        var nearestDiff  = int.MaxValue;
        for (var i = 0; i < _resolutionOptions.Count; i++)
        {
            var candidate = _resolutionOptions[i];
            var diff      = Mathf.Abs(candidate.x * candidate.y - targetArea);
            if (diff >= nearestDiff) continue;
            nearestDiff  = diff;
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

    private static string ToLanguageCode(Language language)
    {
        return language switch
        {
            Language.English => "en",
            _                => "zh"
        };
    }

    private static string FormatLanguage(Language languageCode)
    {
        return languageCode switch
        {
            Language.English => "English (en)",
            _                => "Chinese (zh)"
        };
    }

    private static void ApplyLanguage(Language language)
    {
        var code = ToLanguageCode(language);
        Localization.language = code;

        var uiManager = UILocalizationManager.instance;
        if (uiManager != null)
            uiManager.currentLanguage = code;

        PlayerPrefs.SetString("Language", code);
        PlayerPrefs.Save();
    }

    private static void ApplyResolution(int width, int height, bool fullScreen)
    {
        width  = Mathf.Max(640, width);
        height = Mathf.Max(360, height);

        if (Screen.width == width && Screen.height == height && Screen.fullScreen == fullScreen)
            return;

        Screen.SetResolution(width, height, fullScreen);
    }

    private void PlayOpenTransition()
    {
        // Transition visuals are prefab-authored only.
    }

    private void PlayCloseTransition()
    {
        Hide();
    }

    private void BindButtons()
    {
        if (_bound) return;
        _bound = true;

        if (HasLanguageArrowBindings())
        {
            Bind(languagePrevBtn, OnLanguagePrevClicked);
            Bind(languageNextBtn, OnLanguageNextClicked);
        }
        else
        {
            Bind(languageBtn, OnLanguageClicked);
        }

        Bind(resolutionPrevBtn, OnResolutionPrevClicked);
        Bind(resolutionNextBtn, OnResolutionNextClicked);
        Bind(fullscreenBtn,     OnFullscreenClicked);
        Bind(musicDownBtn,      OnMusicDownClicked);
        Bind(musicUpBtn,        OnMusicUpClicked);
        Bind(sfxDownBtn,        OnSfxDownClicked);
        Bind(sfxUpBtn,          OnSfxUpClicked);
        Bind(muteBtn,           OnMuteClicked);
        Bind(autoSaveBtn,       OnAutoSaveClicked);
        Bind(closeBtn,          OnCloseClicked);
        Bind(metaUnlockBtn,     OnMetaUnlockClicked);
    }

    private void UnbindButtons()
    {
        if (!_bound) return;
        _bound = false;

        if (HasLanguageArrowBindings())
        {
            Unbind(languagePrevBtn, OnLanguagePrevClicked);
            Unbind(languageNextBtn, OnLanguageNextClicked);
        }
        else
        {
            Unbind(languageBtn, OnLanguageClicked);
        }

        Unbind(resolutionPrevBtn, OnResolutionPrevClicked);
        Unbind(resolutionNextBtn, OnResolutionNextClicked);
        Unbind(fullscreenBtn,     OnFullscreenClicked);
        Unbind(musicDownBtn,      OnMusicDownClicked);
        Unbind(musicUpBtn,        OnMusicUpClicked);
        Unbind(sfxDownBtn,        OnSfxDownClicked);
        Unbind(sfxUpBtn,          OnSfxUpClicked);
        Unbind(muteBtn,           OnMuteClicked);
        Unbind(autoSaveBtn,       OnAutoSaveClicked);
        Unbind(closeBtn,          OnCloseClicked);
        Unbind(metaUnlockBtn,     OnMetaUnlockClicked);
    }

    private bool CanOpenMetaUnlockScene()
    {
        var sceneFlow = _flow ?? GlobalUIManager?.SceneFlow;
        if (sceneFlow                 == null) return true;
        return sceneFlow.CurrentScene != AppScene.Game;
    }

    private bool HasAllBindings()
    {
        return windowRoot          != null &&
               languageValueText   != null &&
               resolutionValueText != null &&
               fullscreenValueText != null &&
               musicValueText      != null &&
               sfxValueText        != null &&
               muteValueText       != null &&
               autoSaveValueText   != null &&
               HasLanguageBinding()        &&
               resolutionPrevBtn != null   &&
               resolutionNextBtn != null   &&
               fullscreenBtn     != null   &&
               musicDownBtn      != null   &&
               musicUpBtn        != null   &&
               sfxDownBtn        != null   &&
               sfxUpBtn          != null   &&
               muteBtn           != null   &&
               autoSaveBtn       != null   &&
               closeBtn          != null;
    }

    private bool HasLanguageArrowBindings()
    {
        return languagePrevBtn != null && languageNextBtn != null;
    }

    private bool HasLanguageBinding()
    {
        return HasLanguageArrowBindings() || languageBtn != null;
    }

    private bool EnsureBindings()
    {
        AutoResolveBindings();
        if (HasAllBindings())
        {
            _loggedMissingBindings = false;
            return true;
        }

        if (!_loggedMissingBindings)
        {
            _loggedMissingBindings = true;
            Debug.LogError("[StartSettingsPanel] Missing prefab bindings. Runtime UI creation/layout is disabled, please wire references in prefab. Missing=" +
                           BuildMissingBindingSummary());
        }

        return false;
    }

    private string BuildMissingBindingSummary()
    {
        var missing = new List<string>(16);
        if (windowRoot          == null) missing.Add(nameof(windowRoot));
        if (languageValueText   == null) missing.Add(nameof(languageValueText));
        if (resolutionValueText == null) missing.Add(nameof(resolutionValueText));
        if (fullscreenValueText == null) missing.Add(nameof(fullscreenValueText));
        if (musicValueText      == null) missing.Add(nameof(musicValueText));
        if (sfxValueText        == null) missing.Add(nameof(sfxValueText));
        if (muteValueText       == null) missing.Add(nameof(muteValueText));
        if (autoSaveValueText   == null) missing.Add(nameof(autoSaveValueText));
        if (!HasLanguageBinding()) missing.Add("language binding");
        if (resolutionPrevBtn == null) missing.Add(nameof(resolutionPrevBtn));
        if (resolutionNextBtn == null) missing.Add(nameof(resolutionNextBtn));
        if (fullscreenBtn     == null) missing.Add(nameof(fullscreenBtn));
        if (musicDownBtn      == null) missing.Add(nameof(musicDownBtn));
        if (musicUpBtn        == null) missing.Add(nameof(musicUpBtn));
        if (sfxDownBtn        == null) missing.Add(nameof(sfxDownBtn));
        if (sfxUpBtn          == null) missing.Add(nameof(sfxUpBtn));
        if (muteBtn           == null) missing.Add(nameof(muteBtn));
        if (autoSaveBtn       == null) missing.Add(nameof(autoSaveBtn));
        if (closeBtn          == null) missing.Add(nameof(closeBtn));
        return missing.Count == 0 ? "<none>" : string.Join(", ", missing);
    }

    private void AutoResolveBindings()
    {
        backdrop ??= FindByName<Image>("Backdrop");
        if (windowRoot == null)
            windowRoot = FindByName<RectTransform>("Window");
        windowRoot ??= transform as RectTransform;

        titleText   ??= FindByName<TMP_Text>("Title");
        summaryText ??= FindByName<TMP_Text>("Summary");

        languageValueText   ??= FindByName<TMP_Text>("LanguageValueText");
        resolutionValueText ??= FindByName<TMP_Text>("ResolutionValueText");
        fullscreenValueText ??= FindByName<TMP_Text>("FullscreenValueText");
        musicValueText      ??= FindByName<TMP_Text>("MusicValueText");
        sfxValueText        ??= FindByName<TMP_Text>("SfxValueText");
        muteValueText       ??= FindByName<TMP_Text>("MuteValueText");
        autoSaveValueText   ??= FindByName<TMP_Text>("AutoSaveValueText");

        languageBtn       ??= FindByName<TitleBtn>("LanguageBtn");
        languagePrevBtn   ??= FindByName<TitleBtn>("LanguagePrevBtn");
        languageNextBtn   ??= FindByName<TitleBtn>("LanguageNextBtn");
        resolutionPrevBtn ??= FindByName<TitleBtn>("ResolutionPrevBtn");
        resolutionNextBtn ??= FindByName<TitleBtn>("ResolutionNextBtn");
        fullscreenBtn     ??= FindByName<TitleBtn>("FullscreenBtn");
        musicDownBtn      ??= FindByName<TitleBtn>("MusicDownBtn");
        musicUpBtn        ??= FindByName<TitleBtn>("MusicUpBtn");
        sfxDownBtn        ??= FindByName<TitleBtn>("SfxDownBtn");
        sfxUpBtn          ??= FindByName<TitleBtn>("SfxUpBtn");
        muteBtn           ??= FindByName<TitleBtn>("MuteBtn");
        autoSaveBtn       ??= FindByName<TitleBtn>("AutoSaveBtn");
        closeBtn          ??= FindByName<TitleBtn>("CloseBtn");
        metaUnlockBtn     ??= FindByName<TitleBtn>("MetaUnlockBtn");

        NormalizeTitleBtn(languageBtn);
        NormalizeTitleBtn(languagePrevBtn);
        NormalizeTitleBtn(languageNextBtn);
        NormalizeTitleBtn(resolutionPrevBtn);
        NormalizeTitleBtn(resolutionNextBtn);
        NormalizeTitleBtn(fullscreenBtn);
        NormalizeTitleBtn(musicDownBtn);
        NormalizeTitleBtn(musicUpBtn);
        NormalizeTitleBtn(sfxDownBtn);
        NormalizeTitleBtn(sfxUpBtn);
        NormalizeTitleBtn(muteBtn);
        NormalizeTitleBtn(autoSaveBtn);
        NormalizeTitleBtn(closeBtn);
        NormalizeTitleBtn(metaUnlockBtn);

        // Fallback matching for legacy prefab naming.
        AutoResolveTextByHints();
        AutoResolveButtonByHints();
    }

    private T FindByName<T>(string objectName) where T : Component
    {
        if (string.IsNullOrWhiteSpace(objectName)) return null;
        var all = GetComponentsInChildren<Transform>(true);
        for (var i = 0; i < all.Length; i++)
        {
            var tr = all[i];
            if (tr == null) continue;
            if (!string.Equals(tr.name, objectName, StringComparison.Ordinal)) continue;
            return tr.GetComponent<T>();
        }

        return null;
    }

    private static void NormalizeTitleBtn(TitleBtn button)
    {
        if (button == null) return;
        button.self ??= button.GetComponent<Button>();
        button.Text ??= button.GetComponentInChildren<TMP_Text>(true);
    }

    private void AutoResolveTextByHints()
    {
        var texts = GetComponentsInChildren<TMP_Text>(true);
        for (var i = 0; i < texts.Length; i++)
        {
            var t = texts[i];
            if (t == null) continue;

            var name    = t.name.ToLowerInvariant();
            var content = (t.text ?? string.Empty).ToLowerInvariant();
            var key     = $"{name} {content}";

            if (titleText == null && key.Contains("game settings"))
            {
                titleText = t;
                continue;
            }

            if (summaryText == null && (key.Contains("changes apply") || key.Contains("immediately")))
            {
                summaryText = t;
                continue;
            }

            if (languageValueText == null && key.Contains("language"))
            {
                languageValueText = t;
                continue;
            }

            if (resolutionValueText == null && key.Contains("resolution"))
            {
                resolutionValueText = t;
                continue;
            }

            if (fullscreenValueText == null && (key.Contains("display") || key.Contains("fullscreen")))
            {
                fullscreenValueText = t;
                continue;
            }

            if (musicValueText == null && key.Contains("music"))
            {
                musicValueText = t;
                continue;
            }

            if (sfxValueText == null && (key.Contains("sfx") || key.Contains("sound effect")))
            {
                sfxValueText = t;
                continue;
            }

            if (muteValueText == null && key.Contains("mute"))
            {
                muteValueText = t;
                continue;
            }

            if (autoSaveValueText == null && key.Contains("autosave")) autoSaveValueText = t;
        }
    }

    private void AutoResolveButtonByHints()
    {
        var buttons = GetComponentsInChildren<TitleBtn>(true);
        for (var i = 0; i < buttons.Length; i++)
        {
            var b = buttons[i];
            if (b == null) continue;
            NormalizeTitleBtn(b);

            var name  = b.name.ToLowerInvariant();
            var label = (b.Text != null ? b.Text.text : string.Empty).ToLowerInvariant();
            var key   = $"{name} {label}";

            if (languagePrevBtn == null && (key.Contains("languageprev") || (key.Contains("language") && label == "<")))
            {
                languagePrevBtn = b;
                continue;
            }

            if (languageNextBtn == null && (key.Contains("languagenext") || (key.Contains("language") && label == ">")))
            {
                languageNextBtn = b;
                continue;
            }

            if (resolutionPrevBtn == null &&
                (key.Contains("resolutionprev") || (key.Contains("resolution") && label == "<")))
            {
                resolutionPrevBtn = b;
                continue;
            }

            if (resolutionNextBtn == null &&
                (key.Contains("resolutionnext") || (key.Contains("resolution") && label == ">")))
            {
                resolutionNextBtn = b;
                continue;
            }

            if (fullscreenBtn == null &&
                (key.Contains("fullscreen") || (key.Contains("display") && key.Contains("toggle"))))
            {
                fullscreenBtn = b;
                continue;
            }

            if (musicDownBtn == null && key.Contains("music") && label == "-")
            {
                musicDownBtn = b;
                continue;
            }

            if (musicUpBtn == null && key.Contains("music") && label == "+")
            {
                musicUpBtn = b;
                continue;
            }

            if (sfxDownBtn == null && key.Contains("sfx") && label == "-")
            {
                sfxDownBtn = b;
                continue;
            }

            if (sfxUpBtn == null && key.Contains("sfx") && label == "+")
            {
                sfxUpBtn = b;
                continue;
            }

            if (muteBtn == null && key.Contains("mute"))
            {
                muteBtn = b;
                continue;
            }

            if (autoSaveBtn == null && key.Contains("autosave"))
            {
                autoSaveBtn = b;
                continue;
            }

            if (closeBtn == null && (key.Contains("close") || key.Contains("back")))
            {
                closeBtn = b;
                continue;
            }

            if (metaUnlockBtn == null && key.Contains("meta")) metaUnlockBtn = b;
        }
    }

    private static void SetButtonLabel(TitleBtn button, string label)
    {
        if (button?.Text == null) return;
        button.Text.text = label.Trans();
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
