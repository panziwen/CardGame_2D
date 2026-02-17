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
        _curFace = _diceAttribute?.GetValue();
        Refresh();

        if (_curFace == null)
        {
            GlobalEventCenter.DiceSkillEffect.Invoke(null);
            return;
        }

        GlobalEventCenter.DiceSkillEffect.Invoke(_curFace.DiceRollEnd());
    }

    protected override void FirstInit()
    {
        if (!spriteRenderer) spriteRenderer.GetComponent<SpriteRenderer>();
    }

    private void Refresh()
    {
        if (_curFace != null)
            value.text = _curFace.FaceValue.ToString();
        else
            value.text = 0.ToString();
    }
}
