using TMPro;
using UnityEngine.UI;

public class NeedUnlock : BaseUI
{
    public  Image         CharacterIcon;
    public  TMP_Text      CharacterName;
    public  UnlockBtn     unlockBtn;
    private CharacterData CharacterData;

    public void Init(CharacterData characterData)
    {
        CharacterData      = characterData;
        CharacterName.text = CharacterData?.f_CharacterName;
        RefreshData();
    }

    private void RefreshData()
    {
        CharacterIcon.sprite = ToolBag.GetCharacterImage_ByID(CharacterData.f_CID);
        unlockBtn.SetText("Choose");
        var data = DataStream.I.MetaProgress.UnlockedCharacterCids.Find(d => d.Equals(CharacterData.f_CID));
        unlockBtn.ShowOrHideUnlockText(!string.IsNullOrWhiteSpace(data));
        if (!string.IsNullOrEmpty(data))
            unlockBtn.SetUnlockText("Unlock");
        else
            unlockBtn.SetUnlockText("Unlock");
    }
}
