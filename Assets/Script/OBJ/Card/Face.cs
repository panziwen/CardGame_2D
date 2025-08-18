using System.Runtime.CompilerServices;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Face : Mono
{
    public  Image       bg;
    public  CardCell    parent;
    public  TMP_Text    number;
    public  Image       suits;
    public  Image       cardIcon;
    public  Image       infoBG;
    public  TMP_Text    info;
    private bool        _isFaceUp;
    public  GameObject  cardInformation;
    public  GameManager GM => GameManager.I;

    public bool IsFaceUp
    {
        get => _isFaceUp;
        set => _isFaceUp = value;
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
        number.text = $"{parent.Package.Number}";
        suits.sprite = parent.Package.Suit switch
        {
            Suits.Spade   => GM.AllGameUseDataSet.Spade,
            Suits.Heart   => GM.AllGameUseDataSet.Heart,
            Suits.Diamond => GM.AllGameUseDataSet.Diamond,
            Suits.Club    => GM.AllGameUseDataSet.Club,
            _             => null
        };
        cardIcon.sprite = null;
        info.text       = $"测试{TempTest()}{parent.Package.Number}";
        if (parent.parent == BelongTo.Npc)
        {
            parent.gameObject.transform.localEulerAngles = new Vector3(0, 1800, 0);
        }

        return;

        string TempTest()
        {
            return parent.Package.Suit switch
            {
                Suits.Spade   => "♠",
                Suits.Heart   => "♥",
                Suits.Diamond => "♦",
                Suits.Club    => "♣",
                _             => ""
            };
        }
    }

    public void FlipCard()
    {
        RefreshCardFont();
    }

    private void RefreshCardFont()
    {
        OBJAnimationUtil.FlipAniInLine(parent, ShowAndHide);
        // OBJAnimationUtil.FlipAni(parent, () =>
        // {
        //     if (IsFaceUp)
        //     {
        //         Show();
        //         bg.sprite = parent.frontSprite;
        //     }
        //     else
        //     {
        //         Hide();
        //         bg.sprite = parent.backSprite;
        //     }
        // });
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


    [BoxGroup("测试"), Button]
    protected void FlipAni()
    {
        RefreshCardFont();
    }

    [BoxGroup("测试"), Button]
    public void Testdeal1(Vector2 start, Vector2 end)
    {
        OBJAnimationUtil.SendCardUI(parent, start, end);
    }

    [BoxGroup("测试"), Button]
    public void Testdeal2(Vector2 start, Vector2 end)
    {
        OBJAnimationUtil.SendCardWorld(parent, start, end);
    }

    [BoxGroup("测试"), Button]
    public void Testdeal3(Vector2 start, Vector2 end)
    {
        OBJAnimationUtil.SendCardLocal(parent, start, end);
    }
}