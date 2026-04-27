using UnityEngine;
using UnityEngine.UI;

public class CharacterSelectBtn : BaseBtn
{
    [SerializeField] private Image         image;
    private                  CharacterData _curData;
    public                   Image         SelectedImage;
    protected                Vector3       _select = Vector3.one;
    private                  bool          clicked = false;

    public void Init(CharacterData data)
    {
        _curData     = data;
        Text.text    = _curData.f_CharacterName;
        image.sprite = ToolBag.GetCharacterImage_ByID(_curData.f_CID);
        SelectedImage.gameObject.SetActive(false);
        AddListener();
    }

    private void AddListener()
    {
        self.onClick.RemoveAllListeners();
        self.onClick.AddListener(OnClickSelectCharacter);
    }

    private void OnClickSelectCharacter()
    {
        if (_curData == null) return;

        var ds = DataStream.I;
        if (ds != null && ds.Player != null)
            Destroy(ds.Player.gameObject);

        CharacterUtility.CreateCharacter(_curData, _curData.IsPlayer());

        var panel = GlobalUIManager.gamePanel_NotInGame;
        if (panel != null)
        {
            panel.NotifyPreBattleCharacterSelected();
            if (panel.preBattleLoadoutPanelRoot != null)
            {
                panel.preBattleLoadoutPanelRoot.gameObject.SetActive(true);
                OBJAnimationUtil.PlayUiScale(panel.preBattleLoadoutPanelRoot.transform, Vector3.one, 0.3f);
            }
        }
    }

    public void RemoveAddListener()
    {
        self.onClick.RemoveAllListeners();
    }

    public override void Connect(GameFlow gameFlow)
    {
        GameFlow = gameFlow;
    }

    protected override void OnPEnter()
    {
        SelectedImage.gameObject.SetActive(true);
    }

    protected override void OnPExit()
    {
        if (clicked) return;
        SelectedImage.gameObject.SetActive(false);
    }

    protected override void OnPUp()
    {
        CacheBaseScaleIfNeeded();
        _isPressed = false;
        var target = _isHovering ? _select * hoverScale : _select;
        OBJAnimationUtil.PlayUiScale(SelectedImage.transform, target, releaseDuration);
        //
    }

    protected override void OnPDown()
    {
        CacheBaseScaleIfNeeded();
        _isPressed = true;
        OBJAnimationUtil.PlayUiPress(SelectedImage.transform, _select, pressScale, pressDuration);
    }

    protected override void OnPClick()
    {
        // base.OnPClick();
        clicked = true;
        if (_baseScaleCached) return;
        _select          = SelectedImage.transform.localScale;
        _baseScaleCached = true;
        var clickBase = _isHovering ? _select * hoverScale : _select;
        OBJAnimationUtil.PlayUiClickBounce(SelectedImage.transform, clickBase, clickPunch, clickDuration);
        if (!enableTextClickFx || Text == null) return;
        FlashText();
    }
}
