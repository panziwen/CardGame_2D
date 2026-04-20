using TMPro;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class CurUnlock : BaseUI
{
    private CharacterData CharacterData;
    public  Image         CharacterIcon;
    public  Image         img1;
    public  Image         img2;
    public  TMP_Text      CharacterID;
    public  TMP_Text      CharacterSkill;
    public  TMP_Text      CharacterName;
    public  UnlockBtn     unlockBtn;

    public void Init(CharacterData characterData)
    {
        CharacterData = characterData;
        RefreshData();
    }

    private void RefreshData()
    {
        CharacterIcon.sprite = ToolBag.GetCharacterImage_ByID(CharacterData.f_CID);
        CharacterName.text   = CharacterData.f_CharacterName.Trans();
        CharacterID.text     = CharacterData.f_ID.Trans();
        CharacterSkill.text  = CharacterData.f_PositiveEffect.Trans();
        unlockBtn.SetText("Unlock");
    }
}
