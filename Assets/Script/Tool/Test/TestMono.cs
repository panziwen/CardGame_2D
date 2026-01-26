using System.Collections;
using Proxima;
using Sirenix.OdinInspector;
using UnityEngine;

public class TestMono : BaseUI
{
    public  ProximaInspector ProximaInspector;
    private bool             inited;

    private void Awake()
    {
        inited = false;
        DontDestroyOnLoad(gameObject);
    }

    [Button]
    [BoxGroup("测试携程")]
    public void CoroutineTest()
    {
        CoroutineHost.I.Run(TestLoadTime());
    }

    public IEnumerator TestLoadTime()
    {
        yield return new WaitForSeconds(1);
        Debug.Log("协程测试");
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