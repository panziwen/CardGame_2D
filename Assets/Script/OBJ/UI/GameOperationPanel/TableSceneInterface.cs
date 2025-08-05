using System.Collections.Generic;
using UnityEngine;

public class TableSceneInterface : BaseUI
{
    private List<CharacterTableParent> allCharacterTable = new();

    public override void OnSceneEnter(SceneFlowController sceneFlowController)
    {
        base.OnSceneEnter(sceneFlowController);
        var allNpc = DBTool.AllUnlockedNpcData;
        var curNpc = allNpc.RandomList().Take_safe(GlobalUIManager.allGameUseDataSet.CreateNpcCount);
        if (curNpc is not { Count: > 0 }) return;
        foreach (var data in curNpc)
        {
            if (data == null) continue;
            var characterTable = Instantiate(GlobalUIManager.allGameUseDataSet.CharacterTableBase, Vector3.zero,
                                             Quaternion.identity);
            characterTable.Connect(data, GameFlow, GlobalUIManager.EventCenter);
            if (allCharacterTable.Contains(characterTable) == false)
            {
                allCharacterTable.Add(characterTable);
            }
        }
    }

    public override void OnSceneExit()
    {
        base.OnSceneExit();
        foreach (var o in allCharacterTable)
        {
            Destroy(o.gameObject);
        }

        allCharacterTable.Clear();
    }
}