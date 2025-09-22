using UnityEngine;

public class BettingRaise : BaseUI
{
    private                  Character     self;
    private                  BettingSystem _bettingSystem;
    [SerializeField] private TitleBtn      Add;
    [SerializeField] private TitleBtn      Sub;
    [SerializeField] private TitleBtn      Confirm;
    [SerializeField] private TitleBtn      Back;
    private                  CurGameData   _curGameData;
    private                  int           _minBet;
    private                  int           _curBet;

    protected override void Init()
    {
        base.Init();
        Add.self.onClick.RemoveListener(AddEvent);
        Sub.self.onClick.RemoveListener(SubEvent);
        Confirm.self.onClick.RemoveListener(ConfirmEvent);
        Back.self.onClick.RemoveListener(BackEvent);
        Add.self.onClick.AddListener(AddEvent);
        Sub.self.onClick.AddListener(SubEvent);
        Confirm.self.onClick.AddListener(ConfirmEvent);
        Back.self.onClick.AddListener(BackEvent);
    }

    public void SetBet(CurGameData curGameData)
    {
        _curGameData = curGameData;
    }

    private void AddEvent()
    {
        //node
    }

    private void SubEvent()
    {
        //node
    }

    private void ConfirmEvent()
    {
    }

    private void BackEvent()
    {
        ClosePanel();
        GlobalUIManager.ShowPanel(SceneInterfacePanel.BettingPanel);
    }

    private void ClosePanel()
    {
        GlobalUIManager.Close(SceneInterfacePanel.BettingRaise);
        GlobalUIManager.Close(SceneInterfacePanel.BettingPanel);
    }
}