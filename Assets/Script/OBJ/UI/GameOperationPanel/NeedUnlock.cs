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
        unlockBtn.ShowOrHideUnlockText(CharacterData.f_Unlocked);
        if (CharacterData.f_Unlocked)
            unlockBtn.SetUnlockText("Unlock");
        else
            unlockBtn.SetUnlockText("Unlock");
    }
}
