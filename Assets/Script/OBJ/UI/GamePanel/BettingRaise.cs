using UnityEngine;

public class BettingRaise : BaseUI
{
    private                  Character     self;
    private                  BettingSystem _bettingSystem;
    [SerializeField] private TitleBtn      Add;
    [SerializeField] private TitleBtn      Sub;
    [SerializeField] private TitleBtn      Confirm;
    [SerializeField] private TitleBtn      Back;
    private                  int           _bet;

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
        //node
    }

    private void BackEvent()
    {
        ClosePanel();
    }

    private void ClosePanel()
    {
        GlobalUIManager.Close(SceneInterfacePanel.BettingRaise);
        GlobalUIManager.Close(SceneInterfacePanel.BettingPanel);
    }
}