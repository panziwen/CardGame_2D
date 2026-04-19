using TMPro;
using UnityEngine.UI;

public class CurUnlock : BaseUI
{
    private CharacterData CharacterData;
    public  Image         CharacterIcon;
    public  Image         img1;
    public  Image         img2;
    public  TMP_Text      txt1;
    public  TMP_Text      txt2;
    public  TMP_Text      txt3;
    public  UnlockBtn     unlockBtn;

    public void Init(CharacterData characterData)
    {
        CharacterData = characterData;
        RefreshData();
    }

    private void RefreshData()
    {
        CharacterIcon.sprite = ToolBag.GetCharacterImage_ByID(CharacterData.f_CID);
        txt3.text            = CharacterData.f_CharacterName.Trans();
        txt1.text            = CharacterData.f_ID.Trans();
        txt2.text            = CharacterData.f_PositiveEffect.Trans();
        unlockBtn.SetText("Unlock");
    }
}
