using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class DiceCell : OBJ
{
    public  SpriteRenderer spriteRenderer;
    public  Image          valueBg;
    public  TMP_Text       value;
    private DiceFace       _curFace = new();
    private DicePackage    _dicePackage;
    public  Draggable2D    draggable2D;
    public  BelongTo       owner;

    public void Init(DicePackage package)
    {
        _dicePackage = package;
        owner        = _dicePackage.Owner.IsPlayer ? BelongTo.Player : BelongTo.Npc;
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
        _curFace.DiceRollEnd();
        Debug.Log($"当前骰子为{_dicePackage.Sides}面骰子");
        Debug.Log($"触发骰子第{_curFace.FaceValue}面");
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