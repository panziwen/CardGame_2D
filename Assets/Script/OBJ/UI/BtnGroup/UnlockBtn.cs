using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public class UnlockBtn : BaseBtn
{
    public TMP_Text unlockText;

    public override void Connect(GameFlow gameFlow)
    {
        GameFlow = gameFlow;
    }

    protected override void FlashText()
    {
        UITextTweenFx.Pulse(unlockText, 0.08f, Mathf.Max(0.1f,           clickDuration));
        UITextTweenFx.Flash(unlockText, clickFlashColor, Mathf.Max(0.1f, clickDuration * 0.95f));
    }

    public void ShowOrHideUnlockText(bool show)
    {
        unlockText.gameObject.SetActive(show);
    }

    public void SetUnlockText(string str)
    {
        unlockText.text = str.Trans();
    }
}
