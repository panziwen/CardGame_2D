using System;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class Face : Mono
{
    public  SpriteRenderer spriteRenderer;
    public  CardCell       parent;
    public  TMP_Text       number;
    public  Image          suits;
    public  Image          cardIcon;
    public  Image          infoBG;
    public  TMP_Text       info;
    private bool           _isFaceUp = true;
    public  GameObject     cardInformation;

    [Button]
    protected override void FirstInit()
    {
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        if (parent == null)
        {
            parent = gameObject.transform.parent.GetComponent<CardCell>();
        }
    }

    public void CardInit()
    {
        FlipCard();
        number.text = $"{parent.Package.Number}";
        suits.sprite = parent.Package.Suits switch
        {
            // Suits.Spade   => expr,
            // Suits.Heart   => expr,
            // Suits.Diamond => expr,
            // Suits.Club    => expr,
            _ => null,
        };
        cardIcon.sprite = null;
        info.text       = $"测试{TempTest()}{parent.Package.Number}";
        return;

        string TempTest()
        {
            return parent.Package.Suits switch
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
        _isFaceUp = !_isFaceUp;
        if (_isFaceUp)
        {
            Show();
            spriteRenderer.sprite = parent.frontSprite;
        }
        else
        {
            Hide();
            spriteRenderer.sprite = parent.backSprite;
        }
    }

    public void SetFace(bool isFaceUp)
    {
        _isFaceUp = isFaceUp;
        if (_isFaceUp)
        {
            Show();
            spriteRenderer.sprite = parent.frontSprite;
        }
        else
        {
            Hide();
            spriteRenderer.sprite = parent.backSprite;
        }
    }

    public void Show()
    {
        cardInformation.SetActive(true);
    }

    public void Hide()
    {
        cardInformation.SetActive(false);
    }
}