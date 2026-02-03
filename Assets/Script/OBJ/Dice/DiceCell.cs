using System;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;
using DG.Tweening;

public class DiceCell : OBJ
{
    public  SpriteRenderer spriteRenderer;
    public  Image          valueBg;
    public  TMP_Text       value;
    private DiceFace       _curFace = new();
    private DiceAttribute  _diceAttribute;
    public  Draggable2D    draggable2D;
    public  BelongTo       owner;

    public void Init(DiceAttribute attribute)
    {
        _diceAttribute = attribute;
        owner          = _diceAttribute.Owner.IsPlayer ? BelongTo.Player : BelongTo.Npc;
        gameObject.SetActive(false);
        Roll();
    }

    private void Roll()
    {
        transform.DORotate(new Vector3(0f, 0f, 360f), GameOperation.I.DiceRollTime, RotateMode.FastBeyond360)
                 .SetEase(Ease.Linear)
                 .OnComplete(SetDiceVale);
    }

    private void SetDiceVale()
    {
        _curFace = _diceAttribute.GetValue();
        _curFace.DiceRollEnd();
        Debug.Log($"当前骰子为{_diceAttribute.Sides}面骰子");
        Debug.Log($"触发骰子第{_curFace.FaceValue}面");
    }

    protected override void FirstInit()
    {
        if (!spriteRenderer) spriteRenderer.GetComponent<SpriteRenderer>();
    }

    private void Refresh()
    {
        var data = _diceAttribute.GetValue();
        if (data != null)
            value.text = data.FaceValue.ToString();
        else
            value.text = 0.ToString();
    }
}