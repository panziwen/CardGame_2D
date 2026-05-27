using System;
using System.Collections.Generic;
using System.Linq;

public class CharacterUnlockPanel : BaseUI
{
    public           CurUnlock           CurUnlock;
    public           List<NeedUnlock>    NeedUnlocks;
    private readonly List<CharacterData> CharacterDatas = new();
    private          MetaUnlockPanel     MetaUnlockPanel;

    public void Init(MetaUnlockPanel metaUnlockPanel)
    {
        MetaUnlockPanel = metaUnlockPanel;
        var allCharacterData = DBTool.AllCanUseCharacterData.FindAll(d => d.IsPlayer());
        if (CharacterDatas.Count == 0 || allCharacterData.Count != CharacterDatas.Count)
        {
            CharacterDatas.Clear();
            CharacterDatas.AddRange(allCharacterData);
        }

        MetaUnlockPanel.pageIndex.OnValueChangedHasValue -= ChangePage;
        MetaUnlockPanel.pageIndex.OnValueChangedHasValue += ChangePage;
        MetaUnlockPanel.pageIndex.OnValueChangedHasValue.Invoke(0);
        Show();
    }

    public int GetUnlockPageCount()
    {
        return CharacterDatas.Count / 4;
    }

    private void ChangePage(int value)
    {
        HideAllCell();
        if (CharacterDatas.Count > 0)
        {
            var pageNumber = value + 1;
            var pageSize   = 4;
            var startIndex = (pageNumber - 1) * pageSize;

            if (startIndex >= CharacterDatas.Count)
                return;

            var endIndex = Math.Min(startIndex                          + pageSize, CharacterDatas.Count);
            var pageData = CharacterDatas.GetRange(startIndex, endIndex - startIndex);

            if (pageData.Count > 0 && NeedUnlocks != null && NeedUnlocks.Count >= pageData.Count)
            {
                var index = 0;
                foreach (var cell in NeedUnlocks.TakeWhile(cell => index < pageData.Count && index < NeedUnlocks.Count))
                {
                    cell.Init(pageData[index], this);
                    cell.Show();
                    index++;
                }

                if (CurUnlock != null) CurUnlock.Init(pageData.FirstOrDefault());
            }
        }
    }

    private void HideAllCell()
    {
        foreach (var cell in NeedUnlocks) cell.Hide();
    }

    public void ChangeCurUnlock(CharacterData characterData)
    {
        CurUnlock.Init(characterData);
    }
}
