# Backup 2026-06-01

Source: Assets/Script/Tool/Test/TestMono.cs
Reason: before script optimization pass 2

```csharp
using System.Collections;
using Proxima;
using Sirenix.OdinInspector;
using UnityEngine;

public class TestMono : BaseUI
{
    public ProximaInspector ProximaInspector;

    [Button]
    [BoxGroup("Coroutine Test")]
    public void CoroutineTest()
    {
        CoroutineHost.I.Run(TestLoadTime());
    }

    public IEnumerator TestLoadTime()
    {
        yield return new WaitForSeconds(1);
        Debug.Log("Coroutine test.");
    }

    [Button]
    public void SaveData()
    {
        SaveSystemSever.I.Save();
    }

    [Button]
    public void LoadData()
    {
        SaveSystemSever.I.Load();
    }
}

```
