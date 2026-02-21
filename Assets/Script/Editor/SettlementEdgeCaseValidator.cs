#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class SettlementEdgeCaseValidator
{
    [MenuItem("Tools/CardGame/Validate Settlement Edge Cases")]
    public static void Validate()
    {
        if (SettlementMath.RunSelfCheck(out var report))
            Debug.Log(report);
        else
            Debug.LogError(report);
    }
}
#endif
