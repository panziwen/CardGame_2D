#if UNITY_EDITOR
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UObj = UnityEngine.Object;

public static class UIProductionPrefabInstaller
{
    private const string MenuPath = "Tools/CardGame/UI/Apply Production UI Wiring";
    private const string SessionAutoKey = "UIProductionPrefabInstaller.AutoApplied.20260222.SettingsMergeV2";

    [InitializeOnLoadMethod]
    private static void AutoApplyOncePerSession()
    {
        if (SessionState.GetBool(SessionAutoKey, false)) return;
        SessionState.SetBool(SessionAutoKey, true);

        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode) return;
            ApplyProductionUIWiring();
        };
    }

    [MenuItem(MenuPath)]
    public static void ApplyProductionUIWiring()
    {
        var logs = new List<string>();

        PatchPrefab("Assets/Resources/Prefab/UI/GameSceneInterface.prefab", root =>
        {
            PatchWorldHud(root, logs);
            PatchWorldMetaUnlock(root, logs);
            PatchStartDebugEntry(root, logs);
            PatchStartSettingsPanel(root, logs);
            PatchTurnIndicator(root, logs);
            PatchMagicJokerDetail(root, logs);
            PatchMagicJokerActionPanel(root, logs);
            PatchInGameSettingsPanel(root, logs);
            PatchSkillToast(root, logs);
        }, logs);

        PatchPrefab("Assets/Resources/Prefab/UI/ContinueGame.prefab", root => { PatchRoundResult(root, logs); }, logs);
        PatchPrefab("Assets/Resources/Prefab/UI/BettingPanel.prefab", root => { PatchBettingHint(root, logs); }, logs);
        PatchPrefab("Assets/Resources/Prefab/UI/BettingRaise.prefab", root => { PatchRaiseHint(root, logs); }, logs);
        PatchPrefab("Assets/Resources/Prefab/UI/DicePanel.prefab", root => { PatchDiceDetail(root, logs); }, logs);
        PatchPrefab("Assets/Resources/Prefab/UI/CharacterIcon.prefab", root => { PatchCharacterIconStatusBadge(root, logs); }, logs);
        PatchPrefab("Assets/Resources/Prefab/OBJ/CharacterTable/CharacterTableBase.prefab",
                    root => { PatchTableCardDetail(root, logs); }, logs);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[UIInstaller] Completed.\n" + string.Join("\n", logs));
    }

    private static void PatchPrefab(string path, System.Action<GameObject> patch, List<string> logs)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
        {
            logs.Add($"[Skip] Missing prefab: {path}");
            return;
        }

        var root = PrefabUtility.LoadPrefabContents(path);
        if (root == null)
        {
            logs.Add($"[Skip] Cannot open prefab: {path}");
            return;
        }

        try
        {
            patch(root);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            logs.Add($"[OK] Patched: {path}");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void PatchWorldHud(GameObject root, List<string> logs)
    {
        var ui = root.GetComponentInChildren<GameSceneInterfaceNotInGame>(true);
        if (ui == null)
        {
            logs.Add("[Warn] GameSceneInterfaceNotInGame not found.");
            return;
        }

        var template = FindTemplateText(root.transform);
        var hudRoot = EnsureRect(ui.transform, "WorldTopProgressHUD", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                                 new Vector2(0f, -10f), new Vector2(0f, 64f));

        var chapter = EnsureTmpText(hudRoot, "ChapterText", template, 22f, TextAlignmentOptions.MidlineLeft,
                                    new Vector2(0f, 0f), new Vector2(0.22f, 1f), new Vector2(0f, 0.5f),
                                    new Vector2(10f, 0f), new Vector2(-4f, 0f), "Chapter 1");
        var chips = EnsureTmpText(hudRoot, "ChipsText", template, 22f, TextAlignmentOptions.MidlineLeft,
                                  new Vector2(0.22f, 0f), new Vector2(0.40f, 1f), new Vector2(0f, 0.5f),
                                  new Vector2(6f, 0f), new Vector2(-4f, 0f), "Chips 0");
        var bossPoint = EnsureTmpText(hudRoot, "BossPointText", template, 22f, TextAlignmentOptions.MidlineLeft,
                                      new Vector2(0.40f, 0f), new Vector2(0.60f, 1f), new Vector2(0f, 0.5f),
                                      new Vector2(6f, 0f), new Vector2(-4f, 0f), "Boss 0/100");
        var bossState = EnsureTmpText(hudRoot, "BossStateText", template, 22f, TextAlignmentOptions.MidlineLeft,
                                      new Vector2(0.60f, 0f), new Vector2(0.80f, 1f), new Vector2(0f, 0.5f),
                                      new Vector2(6f, 0f), new Vector2(-4f, 0f), "Boss: Locked");
        var lowSec = EnsureTmpText(hudRoot, "LowSecurityText", template, 22f, TextAlignmentOptions.MidlineLeft,
                                   new Vector2(0.80f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0.5f),
                                   new Vector2(6f, 0f), new Vector2(-10f, 0f), "Penalty: None");

        var summary = EnsureTmpText(ui.transform, "WorldSummaryText", template, 20f, TextAlignmentOptions.MidlineLeft,
                                    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                                    new Vector2(0f, -48f), new Vector2(0f, 30f), "");

        var popup = EnsureImagePanel(ui.transform, "BankruptcyResultPopup", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                                     new Vector2(0.5f, 0.5f), new Vector2(0f, 180f), new Vector2(760f, 180f),
                                     new Color(0f, 0f, 0f, 0.76f));
        popup.gameObject.SetActive(false);
        var popupText = EnsureTmpText(popup, "BankruptcyResultText", template, 28f, TextAlignmentOptions.Midline,
                                      Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                                      Vector2.zero, new Vector2(-40f, -30f), "Bankruptcy Resolution");

        var chapterRewardPopup = EnsureImagePanel(ui.transform, "ChapterRewardPopup", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                                                  new Vector2(0.5f, 0.5f), new Vector2(0f, 36f), new Vector2(820f, 180f),
                                                  new Color(0f, 0f, 0f, 0.76f));
        chapterRewardPopup.gameObject.SetActive(false);
        var chapterRewardText = EnsureTmpText(chapterRewardPopup, "ChapterRewardText", template, 26f, TextAlignmentOptions.MidlineLeft,
                                              Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                                              new Vector2(20f, 20f), new Vector2(-20f, -20f), "Meta Rewards");

        SetSerializedRefs(ui, new Dictionary<string, UObj>
        {
            { "chapterText", chapter },
            { "chipsText", chips },
            { "bossPointText", bossPoint },
            { "bossStateText", bossState },
            { "lowSecurityText", lowSec },
            { "worldSummaryText", summary },
            { "bankruptPopupRoot", popup.gameObject },
            { "bankruptPopupText", popupText },
            { "chapterRewardPopupRoot", chapterRewardPopup.gameObject },
            { "chapterRewardPopupText", chapterRewardText }
        });
    }

    private static void PatchWorldMetaUnlock(GameObject root, List<string> logs)
    {
        var ui = root.GetComponentInChildren<GameSceneInterfaceNotInGame>(true);
        if (ui == null)
        {
            logs.Add("[Warn] GameSceneInterfaceNotInGame not found for meta unlock panel.");
            return;
        }

        var template = FindTemplateText(root.transform);
        var panel = EnsureImagePanel(ui.transform, "MetaUnlockPanel", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                                     new Vector2(14f, 14f), new Vector2(760f, 236f), new Color(0f, 0f, 0f, 0.62f));
        var currency = EnsureTmpText(panel, "MetaCurrencyText", template, 22f, TextAlignmentOptions.TopLeft,
                                     new Vector2(0f, 0.78f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                                     new Vector2(12f, -8f), new Vector2(-12f, 0f), "RP - | BossToken -");
        var stats = EnsureTmpText(panel, "MetaUnlockStatsText", template, 20f, TextAlignmentOptions.TopLeft,
                                  new Vector2(0f, 0.60f), new Vector2(1f, 0.78f), new Vector2(0f, 1f),
                                  new Vector2(12f, -6f), new Vector2(-12f, 0f), "Unlock -");
        var next = EnsureTmpText(panel, "NextUnlockHintText", template, 18f, TextAlignmentOptions.TopLeft,
                                 new Vector2(0f, 0.20f), new Vector2(0.68f, 0.60f), new Vector2(0f, 1f),
                                 new Vector2(12f, -4f), new Vector2(-8f, 0f), "No unlock data.");
        var reward = EnsureTmpText(panel, "MetaRewardText", template, 18f, TextAlignmentOptions.TopLeft,
                                   new Vector2(0.68f, 0.20f), new Vector2(1f, 0.60f), new Vector2(0f, 1f),
                                   new Vector2(10f, -4f), new Vector2(-10f, 0f), "Recent reward: -");
        var summary = EnsureTmpText(panel, "MetaSummaryText", template, 20f, TextAlignmentOptions.TopLeft,
                                    new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                                    new Vector2(12f, 12f), new Vector2(-12f, -12f), string.Empty);
        summary.gameObject.SetActive(false);

        var unlockPlayerBtn = EnsureTitleBtn(panel, "UnlockPlayerBtn", template, "Unlock Player",
                                             new Vector2(0f, 0f), new Vector2(0.18f, 0.18f),
                                             new Color(0.24f, 0.36f, 0.50f, 0.92f));
        var unlockNpcBtn = EnsureTitleBtn(panel, "UnlockNpcBtn", template, "Unlock NPC",
                                          new Vector2(0.19f, 0f), new Vector2(0.37f, 0.18f),
                                          new Color(0.24f, 0.40f, 0.34f, 0.92f));
        var unlockMagicBtn = EnsureTitleBtn(panel, "UnlockMagicBtn", template, "Unlock Magic",
                                            new Vector2(0.38f, 0f), new Vector2(0.56f, 0.18f),
                                            new Color(0.34f, 0.28f, 0.52f, 0.92f));
        var unlockDiceBtn = EnsureTitleBtn(panel, "UnlockDiceBtn", template, "Unlock Dice",
                                           new Vector2(0.57f, 0f), new Vector2(0.75f, 0.18f),
                                           new Color(0.52f, 0.34f, 0.22f, 0.92f));
        var autoUnlockBtn = EnsureTitleBtn(panel, "AutoUnlockBtn", template, "Auto Unlock",
                                           new Vector2(0.76f, 0f), new Vector2(0.88f, 0.18f),
                                           new Color(0.40f, 0.40f, 0.22f, 0.92f));
        var refreshMetaBtn = EnsureTitleBtn(panel, "RefreshMetaBtn", template, "Refresh",
                                            new Vector2(0.89f, 0f), new Vector2(1f, 0.18f),
                                            new Color(0.24f, 0.24f, 0.24f, 0.92f));
        var backFromMetaBtn = EnsureTitleBtn(panel, "BackFromMetaBtn", template, "Back",
                                             new Vector2(0.84f, 0.80f), new Vector2(0.98f, 0.96f),
                                             new Color(0.44f, 0.24f, 0.24f, 0.92f));

        SetSerializedRefs(ui, new Dictionary<string, UObj>
        {
            { "metaUnlockPanelRoot", panel },
            { "metaCurrencyText", currency },
            { "metaUnlockStatsText", stats },
            { "nextUnlockHintText", next },
            { "metaRewardText", reward },
            { "metaSummaryText", summary },
            { "unlockPlayerBtn", unlockPlayerBtn },
            { "unlockNpcBtn", unlockNpcBtn },
            { "unlockMagicBtn", unlockMagicBtn },
            { "unlockDiceBtn", unlockDiceBtn },
            { "autoUnlockBtn", autoUnlockBtn },
            { "refreshMetaBtn", refreshMetaBtn },
            { "backFromMetaBtn", backFromMetaBtn }
        });
    }

    private static void PatchStartDebugEntry(GameObject root, List<string> logs)
    {
        var ui = root.GetComponentInChildren<StartSceneInterface>(true);
        if (ui == null)
        {
            logs.Add("[Warn] StartSceneInterface not found for debug entry.");
            return;
        }

        var template = FindTemplateText(root.transform);
        var panel = EnsureImagePanel(ui.transform, "DebugEntryPanel", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                                     new Vector2(-16f, -16f), new Vector2(540f, 170f), new Color(0f, 0f, 0f, 0.55f));
        var status = EnsureTmpText(panel, "DebugStatusText", template, 18f, TextAlignmentOptions.TopLeft,
                                   new Vector2(0f, 0.44f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                                   new Vector2(12f, -8f), new Vector2(-12f, 0f), "Debug Entry");
        var autoPlayBtn = EnsureTitleBtn(panel, "DebugAutoPlayBtn", template, "AutoPlay",
                                         new Vector2(0f, 0f), new Vector2(0.33f, 0.34f),
                                         new Color(0.24f, 0.36f, 0.50f, 0.92f));
        var autoContinueBtn = EnsureTitleBtn(panel, "DebugAutoContinueBtn", template, "AutoRound",
                                             new Vector2(0.34f, 0f), new Vector2(0.67f, 0.34f),
                                             new Color(0.34f, 0.28f, 0.52f, 0.92f));
        var statsBtn = EnsureTitleBtn(panel, "DebugMetaStatsBtn", template, "Log Stats",
                                      new Vector2(0.68f, 0f), new Vector2(1f, 0.34f),
                                      new Color(0.24f, 0.40f, 0.34f, 0.92f));

        SetSerializedRefs(ui, new Dictionary<string, UObj>
        {
            { "debugEntryPanelRoot", panel },
            { "debugStatusText", status },
            { "btnDebugAutoPlay", autoPlayBtn },
            { "btnDebugAutoContinue", autoContinueBtn },
            { "btnDebugMetaStats", statsBtn }
        });
    }

    private static void PatchStartSettingsPanel(GameObject root, List<string> logs)
    {
        var ui = root.GetComponentInChildren<StartSceneInterface>(true);
        if (ui == null)
        {
            logs.Add("[Warn] StartSceneInterface not found for StartSettingsPanel.");
            return;
        }

        var template = FindTemplateText(root.transform);
        var panel = EnsureImagePanel(ui.transform, "StartSettingsPanel", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                                     Vector2.zero, Vector2.zero, Color.clear);
        var panelImage = panel.GetComponent<Image>();
        if (panelImage != null) panelImage.raycastTarget = false;
        panel.gameObject.SetActive(false);

        var panelScript = panel.GetComponent<StartSettingsPanel>();
        if (panelScript == null) panelScript = panel.gameObject.AddComponent<StartSettingsPanel>();

        var backdrop = EnsureImagePanel(panel, "Backdrop", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                                        Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.62f));
        var backdropImage = backdrop.GetComponent<Image>();
        if (backdropImage != null) backdropImage.raycastTarget = true;

        var window = EnsureImagePanel(panel, "Window", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                                      Vector2.zero, new Vector2(900f, 560f), new Color(0.08f, 0.11f, 0.16f, 0.96f));
        var windowImage = window.GetComponent<Image>();
        if (windowImage != null) windowImage.raycastTarget = true;

        var title = EnsureTmpText(window, "Title", template, 34f, TextAlignmentOptions.Center,
                                  new Vector2(0.06f, 0.88f), new Vector2(0.94f, 0.97f), new Vector2(0.5f, 0.5f),
                                  Vector2.zero, Vector2.zero, "Game Settings");
        var summary = EnsureTmpText(window, "Summary", template, 20f, TextAlignmentOptions.MidlineLeft,
                                    new Vector2(0.06f, 0.04f), new Vector2(0.70f, 0.12f), new Vector2(0.5f, 0.5f),
                                    Vector2.zero, Vector2.zero, "Changes apply immediately.");

        var languageValue = EnsureTmpText(window, "LanguageValueText", template, 22f, TextAlignmentOptions.MidlineLeft,
                                          new Vector2(0.06f, 0.74f), new Vector2(0.66f, 0.82f), new Vector2(0.5f, 0.5f),
                                          Vector2.zero, Vector2.zero, "Language: Chinese (zh)");
        var resolutionValue = EnsureTmpText(window, "ResolutionValueText", template, 22f, TextAlignmentOptions.MidlineLeft,
                                            new Vector2(0.06f, 0.64f), new Vector2(0.66f, 0.72f), new Vector2(0.5f, 0.5f),
                                            Vector2.zero, Vector2.zero, "Resolution: 1920 x 1080");
        var fullscreenValue = EnsureTmpText(window, "FullscreenValueText", template, 22f, TextAlignmentOptions.MidlineLeft,
                                            new Vector2(0.06f, 0.54f), new Vector2(0.66f, 0.62f), new Vector2(0.5f, 0.5f),
                                            Vector2.zero, Vector2.zero, "Display: Fullscreen");
        var musicValue = EnsureTmpText(window, "MusicValueText", template, 22f, TextAlignmentOptions.MidlineLeft,
                                       new Vector2(0.06f, 0.44f), new Vector2(0.66f, 0.52f), new Vector2(0.5f, 0.5f),
                                       Vector2.zero, Vector2.zero, "Music Volume: 100%");
        var sfxValue = EnsureTmpText(window, "SfxValueText", template, 22f, TextAlignmentOptions.MidlineLeft,
                                     new Vector2(0.06f, 0.34f), new Vector2(0.66f, 0.42f), new Vector2(0.5f, 0.5f),
                                     Vector2.zero, Vector2.zero, "SFX Volume: 100%");
        var muteValue = EnsureTmpText(window, "MuteValueText", template, 22f, TextAlignmentOptions.MidlineLeft,
                                      new Vector2(0.06f, 0.24f), new Vector2(0.66f, 0.32f), new Vector2(0.5f, 0.5f),
                                      Vector2.zero, Vector2.zero, "Mute: OFF");
        var autoSaveValue = EnsureTmpText(window, "AutoSaveValueText", template, 22f, TextAlignmentOptions.MidlineLeft,
                                          new Vector2(0.06f, 0.14f), new Vector2(0.66f, 0.22f), new Vector2(0.5f, 0.5f),
                                          Vector2.zero, Vector2.zero, "AutoSave: ON");

        var languageBtn = EnsureTitleBtn(window, "LanguageBtn", template, "Switch",
                                         new Vector2(0.70f, 0.74f), new Vector2(0.92f, 0.82f),
                                         new Color(0.24f, 0.36f, 0.50f, 0.92f));
        var languagePrevBtn = EnsureTitleBtn(window, "LanguagePrevBtn", template, "<",
                                             new Vector2(0.70f, 0.74f), new Vector2(0.80f, 0.82f),
                                             new Color(0.24f, 0.24f, 0.24f, 0.92f));
        var languageNextBtn = EnsureTitleBtn(window, "LanguageNextBtn", template, ">",
                                             new Vector2(0.82f, 0.74f), new Vector2(0.92f, 0.82f),
                                             new Color(0.24f, 0.24f, 0.24f, 0.92f));
        if (languageBtn != null)
            languageBtn.gameObject.SetActive(false);
        var resolutionPrevBtn = EnsureTitleBtn(window, "ResolutionPrevBtn", template, "<",
                                               new Vector2(0.70f, 0.64f), new Vector2(0.80f, 0.72f),
                                               new Color(0.24f, 0.24f, 0.24f, 0.92f));
        var resolutionNextBtn = EnsureTitleBtn(window, "ResolutionNextBtn", template, ">",
                                               new Vector2(0.82f, 0.64f), new Vector2(0.92f, 0.72f),
                                               new Color(0.24f, 0.24f, 0.24f, 0.92f));
        var fullscreenBtn = EnsureTitleBtn(window, "FullscreenBtn", template, "Toggle",
                                           new Vector2(0.70f, 0.54f), new Vector2(0.92f, 0.62f),
                                           new Color(0.24f, 0.40f, 0.34f, 0.92f));
        var musicDownBtn = EnsureTitleBtn(window, "MusicDownBtn", template, "-",
                                          new Vector2(0.70f, 0.44f), new Vector2(0.80f, 0.52f),
                                          new Color(0.24f, 0.24f, 0.24f, 0.92f));
        var musicUpBtn = EnsureTitleBtn(window, "MusicUpBtn", template, "+",
                                        new Vector2(0.82f, 0.44f), new Vector2(0.92f, 0.52f),
                                        new Color(0.24f, 0.24f, 0.24f, 0.92f));
        var sfxDownBtn = EnsureTitleBtn(window, "SfxDownBtn", template, "-",
                                        new Vector2(0.70f, 0.34f), new Vector2(0.80f, 0.42f),
                                        new Color(0.24f, 0.24f, 0.24f, 0.92f));
        var sfxUpBtn = EnsureTitleBtn(window, "SfxUpBtn", template, "+",
                                      new Vector2(0.82f, 0.34f), new Vector2(0.92f, 0.42f),
                                      new Color(0.24f, 0.24f, 0.24f, 0.92f));
        var muteBtn = EnsureTitleBtn(window, "MuteBtn", template, "Toggle",
                                     new Vector2(0.70f, 0.24f), new Vector2(0.92f, 0.32f),
                                     new Color(0.34f, 0.28f, 0.52f, 0.92f));
        var autoSaveBtn = EnsureTitleBtn(window, "AutoSaveBtn", template, "Toggle",
                                         new Vector2(0.70f, 0.14f), new Vector2(0.92f, 0.22f),
                                         new Color(0.30f, 0.36f, 0.22f, 0.92f));
        var closeBtn = EnsureTitleBtn(window, "CloseBtn", template, "Back",
                                      new Vector2(0.74f, 0.04f), new Vector2(0.92f, 0.12f),
                                      new Color(0.44f, 0.24f, 0.24f, 0.92f));
        var metaUnlockBtn = EnsureTitleBtn(window, "MetaUnlockBtn", template, "Meta Unlock",
                                           new Vector2(0.50f, 0.04f), new Vector2(0.68f, 0.12f),
                                           new Color(0.24f, 0.36f, 0.50f, 0.92f));

        SetSerializedRefs(panelScript, new Dictionary<string, UObj>
        {
            { "backdrop", backdropImage },
            { "windowRoot", window },
            { "titleText", title },
            { "summaryText", summary },
            { "languageValueText", languageValue },
            { "resolutionValueText", resolutionValue },
            { "fullscreenValueText", fullscreenValue },
            { "musicValueText", musicValue },
            { "sfxValueText", sfxValue },
            { "muteValueText", muteValue },
            { "autoSaveValueText", autoSaveValue },
            { "languageBtn", languageBtn },
            { "languagePrevBtn", languagePrevBtn },
            { "languageNextBtn", languageNextBtn },
            { "resolutionPrevBtn", resolutionPrevBtn },
            { "resolutionNextBtn", resolutionNextBtn },
            { "fullscreenBtn", fullscreenBtn },
            { "musicDownBtn", musicDownBtn },
            { "musicUpBtn", musicUpBtn },
            { "sfxDownBtn", sfxDownBtn },
            { "sfxUpBtn", sfxUpBtn },
            { "muteBtn", muteBtn },
            { "autoSaveBtn", autoSaveBtn },
            { "closeBtn", closeBtn },
            { "metaUnlockBtn", metaUnlockBtn }
        });

        SetSerializedRefs(ui, new Dictionary<string, UObj>
        {
            { "startSettingsPanel", panelScript }
        });

        SetSerializedStrings(ui, new Dictionary<string, string>
        {
            { "settingsOnText", "Settings" },
            { "settingsOffText", "Close Settings" }
        });
    }

    private static void PatchTurnIndicator(GameObject root, List<string> logs)
    {
        var ui = root.GetComponentInChildren<GameSceneInterfaceInGame>(true);
        if (ui == null)
        {
            logs.Add("[Warn] GameSceneInterfaceInGame not found.");
            return;
        }

        var template = FindTemplateText(root.transform);
        var indicatorRoot = EnsureRect(ui.transform, "TurnPhaseIndicator", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                                       new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(900f, 84f));

        var phase = EnsureTmpText(indicatorRoot, "TurnPhaseText", template, 22f, TextAlignmentOptions.Midline,
                                  new Vector2(0f, 0.66f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                                  Vector2.zero, new Vector2(-20f, -2f), "State: - / Phase: -");
        var actor = EnsureTmpText(indicatorRoot, "TurnActorText", template, 22f, TextAlignmentOptions.Midline,
                                  new Vector2(0f, 0.33f), new Vector2(1f, 0.66f), new Vector2(0.5f, 0.5f),
                                  Vector2.zero, new Vector2(-20f, -2f), "Actor: -");
        var summary = EnsureTmpText(indicatorRoot, "TurnHintSummaryText", template, 20f, TextAlignmentOptions.Midline,
                                    new Vector2(0f, 0f), new Vector2(1f, 0.33f), new Vector2(0.5f, 0.5f),
                                    Vector2.zero, new Vector2(-20f, -2f), "");

        SetSerializedRefs(ui, new Dictionary<string, UObj>
        {
            { "turnPhaseText", phase },
            { "turnActorText", actor },
            { "turnHintSummaryText", summary }
        });
    }

    private static void PatchSkillToast(GameObject root, List<string> logs)
    {
        var ui = root.GetComponentInChildren<BetDis>(true);
        if (ui == null)
        {
            logs.Add("[Warn] BetDis not found.");
            return;
        }

        var template = FindTemplateText(root.transform);
        var toastRoot = EnsureImagePanel(ui.transform, "SkillToastPanel", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                                         new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(980f, 56f),
                                         new Color(0f, 0f, 0f, 0.72f));
        toastRoot.gameObject.SetActive(false);
        var toastText = EnsureTmpText(toastRoot, "SkillToastText", template, 22f, TextAlignmentOptions.Midline,
                                      Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                                      new Vector2(16f, 8f), new Vector2(-16f, -8f), "");

        SetSerializedRefs(ui, new Dictionary<string, UObj>
        {
            { "skillToastRoot", toastRoot },
            { "skillToastText", toastText }
        });
    }

    private static void PatchMagicJokerDetail(GameObject root, List<string> logs)
    {
        var ui = root.GetComponentInChildren<GameSceneInterfaceInGame>(true);
        if (ui == null)
        {
            logs.Add("[Warn] GameSceneInterfaceInGame not found for magic panel.");
            return;
        }

        var template = FindTemplateText(root.transform);
        var panel = EnsureImagePanel(ui.transform, "MagicJokerDetailPanel", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                                     new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(980f, 84f),
                                     new Color(0f, 0f, 0f, 0.56f));
        var rule = EnsureTmpText(panel, "MagicRuleText", template, 20f, TextAlignmentOptions.MidlineLeft,
                                 new Vector2(0f, 0.5f), new Vector2(1f, 1f), new Vector2(0f, 0.5f),
                                 new Vector2(14f, 0f), new Vector2(-8f, -2f), "Magic/Joker: -");
        var reason = EnsureTmpText(panel, "MagicReasonText", template, 19f, TextAlignmentOptions.MidlineLeft,
                                   new Vector2(0f, 0f), new Vector2(1f, 0.5f), new Vector2(0f, 0.5f),
                                   new Vector2(14f, 0f), new Vector2(-8f, -2f), "Unavailable.");
        var summary = EnsureTmpText(ui.transform, "MagicSummaryText", template, 20f, TextAlignmentOptions.Midline,
                                    new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                                    new Vector2(0f, 24f), new Vector2(980f, 80f), "");
        summary.gameObject.SetActive(false);

        SetSerializedRefs(ui, new Dictionary<string, UObj>
        {
            { "magicRuleText", rule },
            { "magicReasonText", reason },
            { "magicSummaryText", summary }
        });
    }

    private static void PatchMagicJokerActionPanel(GameObject root, List<string> logs)
    {
        var inGameUi = root.GetComponentInChildren<GameSceneInterfaceInGame>(true);
        if (inGameUi == null)
        {
            logs.Add("[Warn] GameSceneInterfaceInGame not found for MagicJokerPanel.");
            return;
        }

        var manager = root.GetComponentInChildren<GlobalUIManager>(true);
        var template = FindTemplateText(root.transform);
        var panel = EnsureImagePanel(inGameUi.transform, "MagicJokerPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                                     new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(980f, 360f),
                                     new Color(0f, 0f, 0f, 0.74f));

        var panelScript = panel.GetComponent<MagicJokerPanel>();
        if (panelScript == null) panelScript = panel.gameObject.AddComponent<MagicJokerPanel>();
        panel.gameObject.SetActive(false);

        var list = EnsureTmpText(panel, "MagicListText", template, 20f, TextAlignmentOptions.TopLeft,
                                 new Vector2(0f, 0.26f), new Vector2(0.34f, 0.96f), new Vector2(0f, 1f),
                                 new Vector2(10f, -10f), new Vector2(-8f, 8f), "Magic Cards: none");
        var selected = EnsureTmpText(panel, "SelectedMagicText", template, 23f, TextAlignmentOptions.TopLeft,
                                     new Vector2(0.34f, 0.78f), new Vector2(0.98f, 0.96f), new Vector2(0f, 1f),
                                     new Vector2(10f, -10f), new Vector2(-8f, 8f), "Selected: none");
        var desc = EnsureTmpText(panel, "SelectedMagicDescText", template, 20f, TextAlignmentOptions.TopLeft,
                                 new Vector2(0.34f, 0.40f), new Vector2(0.98f, 0.78f), new Vector2(0f, 1f),
                                 new Vector2(10f, -4f), new Vector2(-8f, 8f), "No description.");
        var reason = EnsureTmpText(panel, "ReasonText", template, 20f, TextAlignmentOptions.MidlineLeft,
                                   new Vector2(0f, 0.18f), new Vector2(1f, 0.40f), new Vector2(0f, 0.5f),
                                   new Vector2(10f, 2f), new Vector2(-8f, -2f), "Unavailable.");
        var summary = EnsureTmpText(panel, "SummaryText", template, 20f, TextAlignmentOptions.TopLeft,
                                    new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                                    new Vector2(12f, 12f), new Vector2(-12f, -12f), "");
        summary.gameObject.SetActive(false);

        var prevBtn = EnsureTitleBtn(panel, "PrevMagicBtn", template, "Prev",
                                     new Vector2(0.02f, 0.02f), new Vector2(0.20f, 0.16f),
                                     new Color(0.30f, 0.30f, 0.30f, 0.92f));
        var nextBtn = EnsureTitleBtn(panel, "NextMagicBtn", template, "Next",
                                     new Vector2(0.22f, 0.02f), new Vector2(0.40f, 0.16f),
                                     new Color(0.30f, 0.30f, 0.30f, 0.92f));
        var useMagicBtn = EnsureTitleBtn(panel, "UseMagicBtn", template, "Use Magic",
                                         new Vector2(0.42f, 0.02f), new Vector2(0.60f, 0.16f),
                                         new Color(0.22f, 0.38f, 0.52f, 0.92f));
        var useSmallBtn = EnsureTitleBtn(panel, "UseSmallJokerBtn", template, "Small Joker",
                                         new Vector2(0.62f, 0.02f), new Vector2(0.80f, 0.16f),
                                         new Color(0.34f, 0.26f, 0.52f, 0.92f));
        var useBigBtn = EnsureTitleBtn(panel, "UseBigJokerBtn", template, "Big Joker",
                                       new Vector2(0.82f, 0.02f), new Vector2(0.98f, 0.16f),
                                       new Color(0.52f, 0.24f, 0.24f, 0.92f));
        var closeBtn = EnsureTitleBtn(panel, "CloseBtn", template, "X",
                                      new Vector2(0.92f, 0.90f), new Vector2(0.98f, 0.98f),
                                      new Color(0.24f, 0.24f, 0.24f, 0.92f));

        SetSerializedRefs(panelScript, new Dictionary<string, UObj>
        {
            { "panelRoot", panel },
            { "selectedMagicText", selected },
            { "selectedMagicDescText", desc },
            { "magicListText", list },
            { "reasonText", reason },
            { "summaryText", summary },
            { "prevMagicBtn", prevBtn },
            { "nextMagicBtn", nextBtn },
            { "useMagicBtn", useMagicBtn },
            { "useSmallJokerBtn", useSmallBtn },
            { "useBigJokerBtn", useBigBtn },
            { "closeBtn", closeBtn }
        });

        if (manager != null)
        {
            SetSerializedRefs(manager, new Dictionary<string, UObj>
            {
                { "magicJokerPanel", panelScript }
            });
        }
    }

    private static void PatchInGameSettingsPanel(GameObject root, List<string> logs)
    {
        var inGameUi = root.GetComponentInChildren<GameSceneInterfaceInGame>(true);
        if (inGameUi == null)
        {
            logs.Add("[Warn] GameSceneInterfaceInGame not found for InGameSettingsPanel.");
            return;
        }

        var manager = root.GetComponentInChildren<GlobalUIManager>(true);
        var template = FindTemplateText(root.transform);

        var panel = EnsureImagePanel(inGameUi.transform, "InGameSettingsPanel", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                                     Vector2.zero, Vector2.zero, Color.clear);
        var panelImage = panel.GetComponent<Image>();
        if (panelImage != null) panelImage.raycastTarget = false;
        panel.gameObject.SetActive(false);

        var panelScript = panel.GetComponent<InGameSettingsPanel>();
        if (panelScript == null) panelScript = panel.gameObject.AddComponent<InGameSettingsPanel>();

        var backdrop = EnsureImagePanel(panel, "Backdrop", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                                        Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.58f));
        var backdropImage = backdrop.GetComponent<Image>();
        if (backdropImage != null) backdropImage.raycastTarget = true;

        var window = EnsureImagePanel(panel, "Window", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                                      Vector2.zero, new Vector2(620f, 360f), new Color(0.08f, 0.11f, 0.16f, 0.95f));
        var windowImage = window.GetComponent<Image>();
        if (windowImage != null) windowImage.raycastTarget = true;

        var title = EnsureTmpText(window, "Title", template, 34f, TextAlignmentOptions.Center,
                                  new Vector2(0.06f, 0.82f), new Vector2(0.94f, 0.96f), new Vector2(0.5f, 0.5f),
                                  Vector2.zero, Vector2.zero, "In-Game Settings");
        var summary = EnsureTmpText(window, "Summary", template, 20f, TextAlignmentOptions.TopLeft,
                                    new Vector2(0.06f, 0.62f), new Vector2(0.94f, 0.80f), new Vector2(0.5f, 0.5f),
                                    Vector2.zero, Vector2.zero, "-");

        var resumeBtn = EnsureTitleBtn(window, "ResumeBtn", template, "Resume (Esc)",
                                       new Vector2(0.08f, 0.42f), new Vector2(0.46f, 0.58f),
                                       new Color(0.26f, 0.44f, 0.31f, 0.95f));
        var saveBtn = EnsureTitleBtn(window, "SaveBtn", template, "Save Now",
                                     new Vector2(0.54f, 0.42f), new Vector2(0.92f, 0.58f),
                                     new Color(0.24f, 0.42f, 0.52f, 0.95f));
        var autoSaveBtn = EnsureTitleBtn(window, "AutoSaveBtn", template, "System Settings",
                                         new Vector2(0.08f, 0.22f), new Vector2(0.46f, 0.38f),
                                         new Color(0.36f, 0.31f, 0.54f, 0.95f));
        var muteBtn = EnsureTitleBtn(window, "MuteBtn", template, "Exit To Title",
                                     new Vector2(0.54f, 0.22f), new Vector2(0.92f, 0.38f),
                                     new Color(0.44f, 0.33f, 0.26f, 0.95f));
        var exitWorldBtn = EnsureTitleBtn(window, "ExitWorldBtn", template, "Exit To World",
                                          new Vector2(0.08f, 0.04f), new Vector2(0.92f, 0.18f),
                                          new Color(0.56f, 0.22f, 0.22f, 0.95f));

        var systemSettingsPanelRoot = EnsureImagePanel(panel, "SystemSettingsPanel", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                                                       Vector2.zero, Vector2.zero, Color.clear);
        systemSettingsPanelRoot.gameObject.SetActive(false);
        var systemSettingsPanel = systemSettingsPanelRoot.GetComponent<StartSettingsPanel>();
        if (systemSettingsPanel == null) systemSettingsPanel = systemSettingsPanelRoot.gameObject.AddComponent<StartSettingsPanel>();

        SetSerializedRefs(panelScript, new Dictionary<string, UObj>
        {
            { "backdrop", backdropImage },
            { "windowRoot", window },
            { "titleText", title },
            { "summaryText", summary },
            { "resumeBtn", resumeBtn },
            { "saveBtn", saveBtn },
            { "autoSaveBtn", autoSaveBtn },
            { "muteBtn", muteBtn },
            { "exitWorldBtn", exitWorldBtn },
            { "systemSettingsPanel", systemSettingsPanel }
        });

        if (manager != null)
        {
            SetSerializedRefs(manager, new Dictionary<string, UObj>
            {
                { "settingsPanel", panelScript }
            });
        }
    }

    private static void PatchRoundResult(GameObject root, List<string> logs)
    {
        var ui = root.GetComponentInChildren<ContinuePanel>(true);
        if (ui == null)
        {
            logs.Add("[Warn] ContinuePanel not found.");
            return;
        }

        var template = FindTemplateText(root.transform);
        var panel = EnsureImagePanel(ui.transform, "RoundResultPanel", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                                     new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(760f, 140f),
                                     new Color(0f, 0f, 0f, 0.58f));

        var title = EnsureTmpText(panel, "RoundResultTitle", template, 30f, TextAlignmentOptions.Midline,
                                  new Vector2(0f, 0.66f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                                  new Vector2(16f, 4f), new Vector2(-16f, -2f), "Round Result");
        var body = EnsureTmpText(panel, "RoundResultBody", template, 23f, TextAlignmentOptions.Midline,
                                 new Vector2(0f, 0.33f), new Vector2(1f, 0.66f), new Vector2(0.5f, 0.5f),
                                 new Vector2(16f, 2f), new Vector2(-16f, -2f), "-");
        var meta = EnsureTmpText(panel, "RoundResultMeta", template, 20f, TextAlignmentOptions.Midline,
                                 new Vector2(0f, 0f), new Vector2(1f, 0.33f), new Vector2(0.5f, 0.5f),
                                 new Vector2(16f, 2f), new Vector2(-16f, -2f), "-");
        var summary = EnsureTmpText(ui.transform, "RoundResultSummaryText", template, 24f, TextAlignmentOptions.Midline,
                                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                                    new Vector2(0f, -40f), new Vector2(760f, 120f), "");
        summary.gameObject.SetActive(false);

        SetSerializedRefs(ui, new Dictionary<string, UObj>
        {
            { "roundResultTitle", title },
            { "roundResultBody", body },
            { "roundResultMeta", meta },
            { "roundResultSummary", summary }
        });
    }

    private static void PatchBettingHint(GameObject root, List<string> logs)
    {
        var ui = root.GetComponentInChildren<BettingPanel>(true);
        if (ui == null)
        {
            logs.Add("[Warn] BettingPanel script not found.");
            return;
        }

        var template = FindTemplateText(root.transform);
        var panel = EnsureImagePanel(ui.transform, "BettingHintPanel", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                                     new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(760f, 106f),
                                     new Color(0f, 0f, 0f, 0.52f));

        var toCall = EnsureTmpText(panel, "ToCallHintText", template, 22f, TextAlignmentOptions.MidlineLeft,
                                   new Vector2(0f, 0.52f), new Vector2(0.5f, 1f), new Vector2(0f, 0.5f),
                                   new Vector2(12f, 0f), new Vector2(-8f, -2f), "ToCall: -");
        var minRaise = EnsureTmpText(panel, "MinRaiseHintText", template, 22f, TextAlignmentOptions.MidlineLeft,
                                     new Vector2(0.5f, 0.52f), new Vector2(1f, 1f), new Vector2(0f, 0.5f),
                                     new Vector2(12f, 0f), new Vector2(-8f, -2f), "MinRaise: -");
        var reason = EnsureTmpText(panel, "UnavailableReasonText", template, 20f, TextAlignmentOptions.MidlineLeft,
                                   new Vector2(0f, 0f), new Vector2(1f, 0.52f), new Vector2(0f, 0.5f),
                                   new Vector2(12f, 0f), new Vector2(-8f, -2f), "Unavailable.");
        var summary = EnsureTmpText(ui.transform, "BettingHintSummaryText", template, 22f, TextAlignmentOptions.Midline,
                                    new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                                    new Vector2(0f, 24f), new Vector2(760f, 96f), "");
        summary.gameObject.SetActive(false);

        SetSerializedRefs(ui, new Dictionary<string, UObj>
        {
            { "toCallHintText", toCall },
            { "minRaiseHintText", minRaise },
            { "unavailableReasonText", reason },
            { "bettingHintSummaryText", summary }
        });
    }

    private static void PatchRaiseHint(GameObject root, List<string> logs)
    {
        var ui = root.GetComponentInChildren<BettingRaise>(true);
        if (ui == null)
        {
            logs.Add("[Warn] BettingRaise script not found.");
            return;
        }

        var template = FindTemplateText(root.transform);
        var panel = EnsureImagePanel(ui.transform, "RaiseHintPanel", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                                     new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(760f, 92f),
                                     new Color(0f, 0f, 0f, 0.52f));

        var rule = EnsureTmpText(panel, "RaiseRuleText", template, 22f, TextAlignmentOptions.MidlineLeft,
                                 new Vector2(0f, 0.5f), new Vector2(1f, 1f), new Vector2(0f, 0.5f),
                                 new Vector2(12f, 0f), new Vector2(-8f, -2f), "ToCall: - | MinRaise: - | MaxRaise: -");
        var reason = EnsureTmpText(panel, "RaiseReasonText", template, 20f, TextAlignmentOptions.MidlineLeft,
                                   new Vector2(0f, 0f), new Vector2(1f, 0.5f), new Vector2(0f, 0.5f),
                                   new Vector2(12f, 0f), new Vector2(-8f, -2f), "Unavailable.");
        var summary = EnsureTmpText(ui.transform, "RaiseHintSummaryText", template, 22f, TextAlignmentOptions.Midline,
                                    new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                                    new Vector2(0f, 18f), new Vector2(760f, 88f), "");
        summary.gameObject.SetActive(false);

        SetSerializedRefs(ui, new Dictionary<string, UObj>
        {
            { "raiseRuleText", rule },
            { "raiseReasonText", reason },
            { "raiseSummaryText", summary }
        });
    }

    private static void PatchDiceDetail(GameObject root, List<string> logs)
    {
        var ui = root.GetComponentInChildren<DicePanel>(true);
        if (ui == null)
        {
            logs.Add("[Warn] DicePanel script not found.");
            return;
        }

        var template = FindTemplateText(root.transform);
        var panel = EnsureImagePanel(ui.transform, "DiceMagicDetailPanel", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                                     new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(760f, 128f),
                                     new Color(0f, 0f, 0f, 0.56f));

        var detail = EnsureTmpText(panel, "DiceDetailText", template, 21f, TextAlignmentOptions.MidlineLeft,
                                   new Vector2(0f, 0.45f), new Vector2(1f, 1f), new Vector2(0f, 0.5f),
                                   new Vector2(12f, 2f), new Vector2(-8f, -2f), "Dice: <none>");
        var blocked = EnsureTmpText(panel, "DiceBlockedReasonText", template, 20f, TextAlignmentOptions.MidlineLeft,
                                    new Vector2(0f, 0f), new Vector2(1f, 0.45f), new Vector2(0f, 0.5f),
                                    new Vector2(12f, 2f), new Vector2(-8f, -2f), "");
        var summary = EnsureTmpText(ui.transform, "DiceSummaryText", template, 22f, TextAlignmentOptions.Midline,
                                    new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                                    new Vector2(0f, 24f), new Vector2(760f, 120f), "");
        summary.gameObject.SetActive(false);

        SetSerializedRefs(ui, new Dictionary<string, UObj>
        {
            { "diceDetailText", detail },
            { "diceBlockedReasonText", blocked },
            { "diceSummaryText", summary }
        });
    }

    private static void PatchTableCardDetail(GameObject root, List<string> logs)
    {
        var ui = root.GetComponentInChildren<CharacterTable>(true);
        if (ui == null)
        {
            logs.Add("[Warn] CharacterTable script not found.");
            return;
        }

        var template = FindTemplateText(root.transform);
        var stake = EnsureTmpText(ui.transform, "StakeText", template, 18f, TextAlignmentOptions.BottomLeft,
                                  new Vector2(0f, 0f), new Vector2(0.66f, 0f), new Vector2(0f, 0f),
                                  new Vector2(8f, 52f), new Vector2(-16f, 76f), "Stake: 100");
        var power = EnsureTmpText(ui.transform, "PowerText", template, 16f, TextAlignmentOptions.BottomLeft,
                                  new Vector2(0f, 0f), new Vector2(0.66f, 0f), new Vector2(0f, 0f),
                                  new Vector2(8f, 30f), new Vector2(-16f, 52f), "Power: 1");
        var reward = EnsureTmpText(ui.transform, "RewardText", template, 16f, TextAlignmentOptions.BottomRight,
                                   new Vector2(0.66f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                                   new Vector2(-8f, 30f), new Vector2(-12f, 52f), "x1.00");
        var lockText = EnsureTmpText(ui.transform, "LockText", template, 18f, TextAlignmentOptions.Center,
                                     new Vector2(0.08f, 0.5f), new Vector2(0.92f, 0.5f), new Vector2(0.5f, 0.5f),
                                     Vector2.zero, new Vector2(0f, 58f), "");
        var lockMask = EnsureImagePanel(ui.transform, "LockMask",
                                        Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                                        Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.35f));
        lockMask.gameObject.SetActive(false);

        ui.StakeText = stake;
        ui.PowerText = power;
        ui.RewardText = reward;
        ui.LockText = lockText;
        ui.LockMask = lockMask.gameObject;
        EditorUtility.SetDirty(ui);
    }

    private static void PatchCharacterIconStatusBadge(GameObject root, List<string> logs)
    {
        var ui = root.GetComponentInChildren<CharacterIcon>(true);
        if (ui == null)
        {
            logs.Add("[Warn] CharacterIcon script not found.");
            return;
        }

        var template = FindTemplateText(root.transform);
        var badge = EnsureTmpText(ui.transform, "StatusBadgeText", template, 19f, TextAlignmentOptions.Midline,
                                  new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                                  new Vector2(6f, 2f), new Vector2(-6f, 26f), "-");
        badge.color = new Color(1f, 0.87f, 0.45f, 1f);

        SetSerializedRefs(ui, new Dictionary<string, UObj>
        {
            { "statusBadge", badge }
        });
    }

    private static RectTransform EnsureRect(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
                                            Vector2 anchoredPos, Vector2 sizeDelta)
    {
        var child = FindOrCreateRect(parent, name);
        child.anchorMin = anchorMin;
        child.anchorMax = anchorMax;
        child.pivot = pivot;
        child.anchoredPosition = anchoredPos;
        child.sizeDelta = sizeDelta;
        return child;
    }

    private static RectTransform EnsureImagePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
                                                  Vector2 anchoredPos, Vector2 sizeDelta, Color color)
    {
        var rect = EnsureRect(parent, name, anchorMin, anchorMax, pivot, anchoredPos, sizeDelta);
        var image = rect.GetComponent<Image>();
        if (image == null) image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        return rect;
    }

    private static TMP_Text EnsureTmpText(Transform parent, string name, TMP_Text template, float fontSize,
                                          TextAlignmentOptions alignment, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
                                          Vector2 offsetMin, Vector2 offsetMax, string defaultText)
    {
        var rect = FindOrCreateRect(parent, name);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;

        if (rect.GetComponent<CanvasRenderer>() == null)
            rect.gameObject.AddComponent<CanvasRenderer>();

        var text = rect.GetComponent<TextMeshProUGUI>();
        if (text == null) text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        ApplyTextStyle(text, template, fontSize, alignment, defaultText);
        return text;
    }

    private static TitleBtn EnsureTitleBtn(Transform parent, string name, TMP_Text template, string label,
                                           Vector2 anchorMin, Vector2 anchorMax, Color color)
    {
        var rect = FindOrCreateRect(parent, name);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        if (rect.GetComponent<CanvasRenderer>() == null)
            rect.gameObject.AddComponent<CanvasRenderer>();
        var image = rect.GetComponent<Image>();
        if (image == null) image = rect.gameObject.AddComponent<Image>();
        image.color = color;

        var button = rect.GetComponent<Button>();
        if (button == null) button = rect.gameObject.AddComponent<Button>();

        var btn = rect.GetComponent<TitleBtn>();
        if (btn == null) btn = rect.gameObject.AddComponent<TitleBtn>();
        btn.self = button;
        btn.Text = EnsureButtonText(rect, template, label);
        return btn;
    }

    private static TMP_Text EnsureButtonText(RectTransform buttonRect, TMP_Text template, string label)
    {
        var textRect = buttonRect.Find("Text") as RectTransform;
        if (textRect == null)
        {
            var textGo = new GameObject("Text", typeof(RectTransform));
            textRect = textGo.GetComponent<RectTransform>();
            textRect.SetParent(buttonRect, false);
        }

        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(4f, 2f);
        textRect.offsetMax = new Vector2(-4f, -2f);

        if (textRect.GetComponent<CanvasRenderer>() == null)
            textRect.gameObject.AddComponent<CanvasRenderer>();
        var text = textRect.GetComponent<TextMeshProUGUI>();
        if (text == null) text = textRect.gameObject.AddComponent<TextMeshProUGUI>();
        ApplyTextStyle(text, template, 20f, TextAlignmentOptions.Midline, label);
        text.enableWordWrapping = false;
        return text;
    }

    private static void ApplyTextStyle(TMP_Text target, TMP_Text template, float fontSize, TextAlignmentOptions alignment,
                                       string defaultText)
    {
        if (template != null)
        {
            target.font = template.font;
            target.fontSharedMaterial = template.fontSharedMaterial;
            target.color = template.color;
        }
        else
        {
            target.color = Color.white;
        }

        target.text = defaultText;
        target.fontSize = fontSize;
        target.alignment = alignment;
        target.enableWordWrapping = true;
        target.raycastTarget = false;
    }

    private static RectTransform FindOrCreateRect(Transform parent, string name)
    {
        var existing = parent.Find(name);
        if (existing != null)
        {
            var rt = existing as RectTransform;
            if (rt != null) return rt;
        }

        var go = new GameObject(name, typeof(RectTransform));
        var rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.localScale = Vector3.one;
        return rect;
    }

    private static TMP_Text FindTemplateText(Transform root)
    {
        return root.GetComponentInChildren<TextMeshProUGUI>(true);
    }

    private static void SetSerializedRefs(UObj target, Dictionary<string, UObj> refs)
    {
        var so = new SerializedObject(target);
        var changed = false;

        foreach (var kv in refs)
        {
            var prop = so.FindProperty(kv.Key);
            if (prop == null) continue;
            if (prop.objectReferenceValue == kv.Value) continue;
            prop.objectReferenceValue = kv.Value;
            changed = true;
        }

        if (!changed) return;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(target);
    }

    private static void SetSerializedStrings(UObj target, Dictionary<string, string> values)
    {
        var so = new SerializedObject(target);
        var changed = false;

        foreach (var kv in values)
        {
            var prop = so.FindProperty(kv.Key);
            if (prop == null || prop.propertyType != SerializedPropertyType.String) continue;
            if (prop.stringValue == kv.Value) continue;
            prop.stringValue = kv.Value;
            changed = true;
        }

        if (!changed) return;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(target);
    }
}
#endif

