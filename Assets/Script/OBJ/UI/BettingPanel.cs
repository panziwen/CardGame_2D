using UnityEngine;

public class BettingPanel : BaseUI
{
    [SerializeField] private BaseBtn Check;
    [SerializeField] private BaseBtn Call;
    [SerializeField] private BaseBtn Raise;
    [SerializeField] private BaseBtn Fold;
    [SerializeField] private BaseBtn AllIn;

    protected override void Init()
    {
        base.Init();
        Check.self.onClick.AddListener(CheckEvent);
        Call.self.onClick.AddListener(CallEvent);
        Raise.self.onClick.AddListener(RaiseEvent);
        Fold.self.onClick.AddListener(FoldEvent);
        AllIn.self.onClick.AddListener(AllInEvent);
    }

    private void CheckEvent()
    {
    }

    private void CallEvent()
    {
    }

    private void RaiseEvent()
    {
    }

    private void FoldEvent()
    {
    }

    private void AllInEvent()
    {
    }
}