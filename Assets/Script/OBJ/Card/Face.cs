using System.Runtime.CompilerServices;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Face : Mono
{
    protected EventCenter GlobalEventCenter => DataStream.I.EventCenter;
    public    Image       bg;
    public    CardCell    parent;
    public    TMP_Text    number;
    public    Image       suits;
    public    Image       cardIcon;
    public    Image       infoBG;
    public    TMP_Text    info;
    private   bool        _isFaceUp;
    private   bool        _isFlipping;
    public    GameObject  cardInformation;
    public    GameManager GM => GameManager.I;

    public bool IsFaceUp
    {
        get => _isFaceUp;
        set => _isFaceUp = value;
    }

    public bool IsFlipping
    {
        get => _isFlipping;
        set => _isFlipping = value;
    }

    [Button]
    protected override void FirstInit()
    {
        if (parent == null) parent = gameObject.transform.parent.GetComponent<CardCell>();
    }

    public void CardInit()
    {
        _isFaceUp = false;
        Hide();
        number.text = $"{parent.Attribute.Number}";
        suits.sprite = parent.Attribute.Suit switch
        {
            Suits.Spade   => GM.allGameUseDataSet.Spade,
            Suits.Heart   => GM.allGameUseDataSet.Heart,
            Suits.Diamond => GM.allGameUseDataSet.Diamond,
            Suits.Club    => GM.allGameUseDataSet.Club,
            _             => null
        };
        cardIcon.sprite = null;
        info.text       = $"测试{TempTest()}{parent.Attribute.Number}";
        if (parent.owner == BelongTo.Npc)
        {
            parent.gameObject.transform.localEulerAngles = new Vector3(0, 1800, 0);
        }

        return;

        string TempTest()
        {
            return parent.Attribute.Suit switch
            {
                Suits.Spade   => "♠",
                Suits.Heart   => "♥",
                Suits.Diamond => "♦",
                Suits.Club    => "♣",
                _             => ""
            };
        }
    }

    // public void FlipCardInLine()
    // {
    //     OBJAnimationUtil.FlipAniInLine(parent, ShowAndHide);
    // }

    public void FlipCardOne(bool lastCard)
    {
        if (lastCard)
        {
            OBJAnimationUtil.FlipAni(parent, () =>
            {
                ShowAndHide();
                GlobalEventCenter.TableCheckNextState.Invoke();
            });
        }
        else
        {
            OBJAnimationUtil.FlipAni(parent, ShowAndHide);
        }
    }


    public void ShowAndHide()
    {
        if (IsFaceUp)
        {
            Show();
            bg.sprite = parent.frontSprite;
        }
        else
        {
            Hide();
            bg.sprite = parent.backSprite;
        }
    }

    private void Show()
    {
        cardInformation.SetActive(true);
    }

    private void Hide()
    {
        cardInformation.SetActive(false);
    }
}