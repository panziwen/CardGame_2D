using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class CharacterSelectBtn : BaseBtn
{
    private                  CharacterData _curData;
    [SerializeField] private Image         image;

    public void Init(CharacterData data)
    {
        _curData     = data;
        Text.text    = _curData.f_CharacterName;
        image.sprite = ToolBag.GetPlayerImage(_curData.f_CID);
    }

    public void AddListener(UnityAction action)
    {
        self.onClick.RemoveAllListeners();
        self.onClick.AddListener(action);
    }

    public void RemoveAddListener()
    {
        self.onClick.RemoveAllListeners();
    }
}