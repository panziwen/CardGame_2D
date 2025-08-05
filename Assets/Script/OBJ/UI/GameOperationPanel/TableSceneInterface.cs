using System.Collections.Generic;

public class TableSceneInterface : BaseUI
{
    private List<CharacterTable> allCharacterTable = new();

    public override void OnSceneEnter(SceneFlowController sceneFlowController)
    {
        base.OnSceneEnter(sceneFlowController);
        // DrawCard.self.onClick.AddListener(DrawCardEvent);
        // RollDice.self.onClick.AddListener(RollDiceEvent);

        var allNpc = DBTool.AllUnlockedNpcData;
        if (allNpc.Count <= 0) return;
        foreach (var data in allNpc)
        {
            if (data == null) continue;
            var characterTable =
                Instantiate(GlobalUIManager.allGameUseDataSet.CharacterTableBase, transform, true);
            characterTable.Init(data);
            characterTable.Connect(GameFlow, GlobalUIManager.EventCenter);
            if (allCharacterTable.Contains(characterTable) == false)
            {
                allCharacterTable.Add(characterTable);
            }
        }
    }

    public override void OnSceneExit()
    {
        base.OnSceneExit();
    }
}