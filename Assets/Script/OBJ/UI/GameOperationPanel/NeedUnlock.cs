using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class NeedUnlock : BaseUI
{
    public  Image                CharacterIcon;
    public  TMP_Text             CharacterName;
    public  UnlockBtn            unlockBtn;
    private CharacterData        CharacterData;
    private CharacterUnlockPanel parent;

    public void Init(CharacterData characterData, CharacterUnlockPanel _p)
    {
        CharacterData      = characterData;
        parent             = _p;
        RefreshData();
        unlockBtn.self.onClick.RemoveAllListeners();
        unlockBtn.self.onClick.AddListener(ChangeCurUnlock);
    }

    private void RefreshData()
    {
        CharacterIcon.sprite = ToolBag.GetCharacterImage_ByID(CharacterData.f_CID);
        unlockBtn.SetText("Choose");
        var isUnlock = DataStream.I.MetaProgress.CheckUnlocked(CharacterData.f_CID);
        CharacterName.text = CharacterData?.f_CharacterName;
        unlockBtn.ShowOrHideUnlockText(!isUnlock);
        CharacterIcon.color = Color.white;
        if (!isUnlock)
        {
            CharacterName.text = "???";
            unlockBtn.SetUnlockText("Locking");
            CharacterIcon.color = Color.black;
        }
    }

    private void ChangeCurUnlock()
    {
        if (parent != null)
        {
            parent.ChangeCurUnlock(CharacterData);
        }
    }
}
