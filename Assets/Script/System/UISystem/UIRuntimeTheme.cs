using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static class UIRuntimeTheme
{
    public static readonly Color OverlayColor       = new(0f, 0f, 0f, 0.62f);
    public static readonly Color PanelColor         = new(0.08f, 0.11f, 0.16f, 0.96f);
    public static readonly Color ButtonPrimaryColor = new(0.24f, 0.36f, 0.50f, 0.92f);
    public static readonly Color ButtonSuccessColor = new(0.24f, 0.40f, 0.34f, 0.92f);
    public static readonly Color ButtonNeutralColor = new(0.24f, 0.24f, 0.24f, 0.92f);
    public static readonly Color ButtonDangerColor  = new(0.44f, 0.24f, 0.24f, 0.92f);
    public static readonly Color TextColor          = new(0.96f, 0.96f, 0.96f, 1f);

    private static readonly string[] BackdropKeys =
    {
        "backdrop", "overlay", "mask", "shadow", "dim", "fade"
    };

    private static readonly string[] PanelKeys =
    {
        "panel", "window", "hud", "root", "bg", "background", "board", "popup", "betdis"
    };

    private static readonly string[] PreserveSpriteKeys =
    {
        "icon", "avatar", "portrait", "head", "face", "character", "logo", "progress", "fill"
    };

    private static readonly string[] PrimaryButtonKeys =
    {
        "start", "new", "continue", "save", "setting", "system", "unlock", "refresh", "apply"
    };

    private static readonly string[] SuccessButtonKeys =
    {
        "resume", "confirm", "ok", "auto", "next", "enter", "play"
    };

    private static readonly string[] DangerButtonKeys =
    {
        "close", "back", "quit", "exit", "cancel"
    };

    public static void ApplyPanelTheme(Transform panelRoot, bool clearLegacyBackgroundSprites = true)
    {
        if (panelRoot == null) return;
        StyleButtons(panelRoot, clearLegacyBackgroundSprites);
        StyleBackgroundImages(panelRoot, clearLegacyBackgroundSprites);
        StyleTexts(panelRoot);
    }

    public static void ApplyGlobalBackground(Image image, bool clearLegacyBackgroundSprites = true)
    {
        if (image == null) return;
        if (clearLegacyBackgroundSprites)
            ClearSprite(image);
        image.color         = PanelColor;
        image.raycastTarget = false;
    }

    private static void StyleButtons(Transform panelRoot, bool clearLegacyBackgroundSprites)
    {
        var titleButtons = panelRoot.GetComponentsInChildren<TitleBtn>(true);
        for (var i = 0; i < titleButtons.Length; i++)
        {
            var titleBtn = titleButtons[i];
            if (titleBtn == null) continue;

            var buttonImage = ResolveButtonImage(titleBtn);
            var hasLabel    = titleBtn.Text != null && !string.IsNullOrWhiteSpace(titleBtn.Text.text);
            if (buttonImage != null && hasLabel)
            {
                if (clearLegacyBackgroundSprites)
                    ClearSprite(buttonImage);
                buttonImage.color = ResolveButtonColor(titleBtn);
            }

            if (titleBtn.Text != null)
                titleBtn.Text.color = TextColor;

            if (titleBtn.self != null)
            {
                if (buttonImage != null && titleBtn.self.targetGraphic == null)
                    titleBtn.self.targetGraphic = buttonImage;

                var colors = titleBtn.self.colors;
                colors.normalColor      = Color.white;
                colors.highlightedColor = new Color(1f,    1f,    1f,    0.94f);
                colors.pressedColor     = new Color(0.84f, 0.84f, 0.84f, 0.92f);
                colors.selectedColor    = colors.highlightedColor;
                colors.disabledColor    = new Color(0.60f, 0.60f, 0.60f, 0.62f);
                titleBtn.self.colors    = colors;
            }
        }
    }

    private static void StyleBackgroundImages(Transform panelRoot, bool clearLegacyBackgroundSprites)
    {
        var images = panelRoot.GetComponentsInChildren<Image>(true);
        for (var i = 0; i < images.Length; i++)
        {
            var image = images[i];
            if (image == null) continue;
            if (IsButtonGraphic(image)) continue;
            if (ShouldPreserveSprite(image)) continue;

            var key        = GetObjectKey(image.gameObject);
            var isBackdrop = ContainsAny(key, BackdropKeys);
            var isPanel    = image.transform == panelRoot || ContainsAny(key, PanelKeys);

            if (clearLegacyBackgroundSprites && (isBackdrop || isPanel))
                ClearSprite(image);

            if (isBackdrop)
                image.color = OverlayColor;
            else if (isPanel)
                image.color = PanelColor;
        }
    }

    private static void StyleTexts(Transform panelRoot)
    {
        var texts = panelRoot.GetComponentsInChildren<TMP_Text>(true);
        for (var i = 0; i < texts.Length; i++)
        {
            var text = texts[i];
            if (text == null) continue;
            if (text.color.a <= 0.001f)
                text.color = TextColor;
        }
    }

    private static Image ResolveButtonImage(TitleBtn titleBtn)
    {
        if (titleBtn == null) return null;
        if (titleBtn.self != null && titleBtn.self.targetGraphic is Image targetImage)
            return targetImage;
        return titleBtn.GetComponent<Image>();
    }

    private static bool IsButtonGraphic(Image image)
    {
        if (image == null) return false;

        var button = image.GetComponent<Button>();
        if (button != null) return true;

        var parentButton = image.GetComponentInParent<Button>(true);
        if (parentButton == null) return false;
        return parentButton.targetGraphic == image || image.transform == parentButton.transform;
    }

    private static bool ShouldPreserveSprite(Image image)
    {
        if (image      == null) return true;
        if (image.type == Image.Type.Filled) return true;

        var tr = image.transform;
        if (IsStartPanelBg(image, tr)) return true;
        if (tr.GetComponentInParent<CharacterIcon>(true)        != null) return true;
        if (tr.GetComponentInParent<CharacterSelectBtn>(true)   != null) return true;
        if (tr.GetComponentInParent<CharacterTableParent>(true) != null) return true;
        if (tr.GetComponentInParent<DiceBtn>(true)              != null) return true;
        if (tr.GetComponentInParent<CardParent>(true)           != null) return true;
        if (tr.GetComponentInParent<CardBox>(true)              != null) return true;
        if (tr.GetComponentInParent<CardCell>(true)             != null) return true;
        var key = GetObjectKey(image.gameObject);
        return ContainsAny(key, PreserveSpriteKeys);
    }

    private static bool IsStartPanelBg(Image image, Transform tr)
    {
        if (image == null || tr == null) return false;
        if (!string.Equals(image.gameObject.name, "BG", StringComparison.OrdinalIgnoreCase))
            return false;
        return tr.GetComponentInParent<StartSceneInterface>(true) != null;
    }

    private static Color ResolveButtonColor(TitleBtn button)
    {
        var key = GetObjectKey(button != null ? button.gameObject : null);
        if (button?.Text != null)
            key = $"{key} {button.Text.text}".ToLowerInvariant();

        if (ContainsAny(key, DangerButtonKeys)) return ButtonDangerColor;
        if (ContainsAny(key, SuccessButtonKeys)) return ButtonSuccessColor;
        if (ContainsAny(key, PrimaryButtonKeys)) return ButtonPrimaryColor;
        return ButtonNeutralColor;
    }

    private static void ClearSprite(Image image)
    {
        if (image == null) return;
        image.sprite         = null;
        image.overrideSprite = null;
        image.type           = Image.Type.Simple;
        image.preserveAspect = false;
    }

    private static string GetObjectKey(GameObject obj)
    {
        return obj == null ? string.Empty : obj.name.ToLowerInvariant();
    }

    private static bool ContainsAny(string source, string[] keys)
    {
        if (string.IsNullOrWhiteSpace(source) || keys == null) return false;
        for (var i = 0; i < keys.Length; i++)
        {
            var key = keys[i];
            if (string.IsNullOrWhiteSpace(key)) continue;
            if (source.IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
        }

        return false;
    }
}
