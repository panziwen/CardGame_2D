using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class CharacterSelectInterface : BaseUI
{
    [SerializeField] private List<CharacterSelectBtn> AllCharacter = new();

    public override void OnSceneEnter(SceneFlowController sceneFlowController)
    {
        base.OnSceneEnter(sceneFlowController);
        CleanupButtons();

        var dataSet = GlobalUIManager?.allGameUseDataSet;
        if (dataSet == null && GameManager.TryGetExisting(out var manager) && manager != null)
            dataSet = manager.allGameUseDataSet;
        if (dataSet == null || dataSet.CharacterSelectBase == null)
        {
            Debug.LogError("[CharacterSelectInterface] Missing AllGameUseDataSet or CharacterSelectBase prefab.");
            return;
        }

        if (GlobalUIManager != null && GlobalUIManager.allGameUseDataSet == null)
            GlobalUIManager.allGameUseDataSet = dataSet;

        var allPlayer = DBTool.AllUnlockedPlayerData;
        if (allPlayer == null || allPlayer.Count <= 0)
        {
            Debug.LogWarning("[CharacterSelectInterface] No unlocked player character data.");
            return;
        }

        foreach (var data in allPlayer)
        {
            if (data == null) continue;
            var characterBtn = Instantiate(dataSet.CharacterSelectBase, transform, false);
            if (characterBtn == null) continue;
            characterBtn.Connect(GameFlow);
            characterBtn.Init(data);
            if (AllCharacter.Contains(characterBtn) == false)
                AllCharacter.Add(characterBtn);
        }

        LayoutCharacterButtons();
        UIRuntimeTheme.ApplyPanelTheme(transform);
    }

    public override void OnSceneExit()
    {
        base.OnSceneExit();
        CleanupButtons();
    }

    private void CleanupButtons()
    {
        foreach (var o in AllCharacter)
        {
            if (o == null) continue;
            o.RemoveAddListener();
            Destroy(o.gameObject);
        }

        AllCharacter.Clear();
    }

    private void LayoutCharacterButtons()
    {
        if (AllCharacter == null || AllCharacter.Count == 0) return;

        var rootRect = transform as RectTransform;
        if (rootRect == null)
        {
            LayoutFallbackByLocalPosition();
            return;
        }

        var items = AllCharacter.Where(b => b != null).ToList();
        if (items.Count == 0) return;

        var referenceRect = items[0].transform as RectTransform;
        var itemW = Mathf.Max(280f, referenceRect != null ? referenceRect.rect.width : 330f);
        var itemH = Mathf.Max(360f, referenceRect != null ? referenceRect.rect.height : 445f);

        var rect = rootRect.rect;
        const float loadoutReserveWidth = 620f;
        var availableW = Mathf.Max(520f, rect.width - 220f - loadoutReserveWidth);
        var availableH = Mathf.Max(500f, rect.height - 240f);

        const float gapX = 56f;
        const float gapY = 64f;

        var count = items.Count;
        var cols = Mathf.Clamp(Mathf.CeilToInt(Mathf.Sqrt(count)), 1, 4);
        var rows = Mathf.CeilToInt((float)count / cols);

        while (cols > 1 && (cols * itemW + (cols - 1) * gapX) > availableW)
        {
            cols--;
            rows = Mathf.CeilToInt((float)count / cols);
        }

        while ((rows * itemH + (rows - 1) * gapY) > availableH && cols < count)
        {
            cols++;
            rows = Mathf.CeilToInt((float)count / cols);
        }

        var totalW = cols * itemW + (cols - 1) * gapX;
        var totalH = rows * itemH + (rows - 1) * gapY;
        var centerOffsetX = -loadoutReserveWidth * 0.5f;
        var startX = centerOffsetX - totalW * 0.5f + itemW * 0.5f;
        var startY = totalH * 0.5f - itemH * 0.5f - 12f;

        for (var i = 0; i < count; i++)
        {
            var btn = items[i];
            var rt = btn.transform as RectTransform;
            if (rt == null) continue;

            var row = i / cols;
            var col = i % cols;

            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.localScale = Vector3.one;
            rt.anchoredPosition = new Vector2(startX + col * (itemW + gapX), startY - row * (itemH + gapY));
        }
    }

    private void LayoutFallbackByLocalPosition()
    {
        var items = AllCharacter.Where(b => b != null).ToList();
        if (items.Count == 0) return;

        const float stepX = 380f;
        const float stepY = 500f;
        const float loadoutReserveWidth = 620f;
        var count = items.Count;
        var cols = Mathf.Clamp(Mathf.CeilToInt(Mathf.Sqrt(count)), 1, 4);

        for (var i = 0; i < count; i++)
        {
            var row = i / cols;
            var col = i % cols;
            var x = (col - (cols - 1) * 0.5f) * stepX - loadoutReserveWidth * 0.5f;
            var y = ((Mathf.CeilToInt((float)count / cols) - 1) * 0.5f - row) * stepY;
            items[i].transform.localPosition = new Vector3(x, y, 0f);
            items[i].transform.localScale = Vector3.one;
        }
    }
}
