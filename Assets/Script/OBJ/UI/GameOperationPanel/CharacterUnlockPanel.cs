using System.Collections.Generic;
using System.Linq;

public class CharacterUnlockPanel : BaseUI
{
    private List<CharacterData> CharacterDatas = new List<CharacterData>();
    public  CurUnlock           CurUnlock;
    public  List<NeedUnlock>    NeedUnlocks;
    private MetaUnlockPanel     MetaUnlockPanel;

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
            int pageNumber = value + 1;
            int pageSize   = 4;
            int startIndex = (pageNumber - 1) * pageSize;

            if (startIndex >= CharacterDatas.Count)
                return;

            int endIndex = System.Math.Min(startIndex                   + pageSize, CharacterDatas.Count);
            var pageData = CharacterDatas.GetRange(startIndex, endIndex - startIndex);

            if (pageData.Count > 0 && NeedUnlocks != null && NeedUnlocks.Count >= pageData.Count)
            {
                var index = 0;
                foreach (var cell in NeedUnlocks.TakeWhile(cell => index < pageData.Count && index < NeedUnlocks.Count))
                {
                    cell.Init(pageData[index]);
                    cell.Show();
                    index++;
                }

                if (CurUnlock != null)
                {
                    CurUnlock.Init(pageData.FirstOrDefault());
                }
            }
        }
    }

    private void HideAllCell()
    {
        foreach (var cell in NeedUnlocks)
        {
            cell.Hide();
        }
    }
}
