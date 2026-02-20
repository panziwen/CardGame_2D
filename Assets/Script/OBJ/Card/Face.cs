using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Face : MonoBase
{
    protected EventCenter GlobalEventCenter => DataStream.TryGetExisting(out var ds) ? ds?.EventCenter : null;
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
        _isFlipping = false;
        Hide();
        bg.sprite = parent.backSprite;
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
        info.text       = $"Test {TempTest()}{parent.Attribute.Number}";
        return;

        string TempTest()
        {
            return parent.Attribute.Suit switch
            {
                Suits.Spade   => "S",
                Suits.Heart   => "H",
                Suits.Diamond => "D",
                Suits.Club    => "C",
                _             => ""
            };
        }
    }

    public void FlipCardOne()
    {
        OBJAnimationUtil.FlipAni(parent, () =>
        {
            if (!Application.isPlaying || CardCell.IsApplicationQuitting)
                return;
            if (parent == null) return;
            var eventCenter = GlobalEventCenter;
            if (eventCenter == null) return;
            eventCenter.TableAfterDealCheck.Invoke();
        });
    }


    public void ShowAndHide()
    {
        if (IsFaceUp)
        {
            Show();
            if (bg != null)
                bg.sprite = parent.frontSprite;
        }
        else
        {
            Hide();
            if (bg != null)
                bg.sprite = parent.backSprite;
        }
    }

    private void Show()
    {
        if (cardInformation != null)
            cardInformation.SetActive(true);
    }

    private void Hide()
    {
        if (cardInformation != null)
            cardInformation.SetActive(false);
    }
}
