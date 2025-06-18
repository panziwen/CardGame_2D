using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class DiceCell : OBJ
{
    public  SpriteRenderer spriteRenderer;
    public  Image          valueBg;
    public  TMP_Text       value;
    private DicePackage    _dicePackage;
    private DiceFace       _curFace = new DiceFace();

    public void Init(DicePackage package)
    {
        _dicePackage = package;
        gameObject.SetActive(false);
        Roll();
    }

    private void Roll()
    {
        //node 播放动画
        //node 动画结束后
        SetDiceVale();
    }

    private void SetDiceVale()
    {
        _curFace = _dicePackage.GetValue();
        _curFace.SkillInit();
    }

    protected override void FirstInit()
    {
        if (!spriteRenderer) spriteRenderer.GetComponent<SpriteRenderer>();
    }

    private void Refresh()
    {
        var data = _dicePackage.GetValue();
        if (data != null)
            value.text = data.FaceValue.ToString();
        else
            value.text = 0.ToString();
    }
}