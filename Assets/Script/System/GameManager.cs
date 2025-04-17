using System;
using UnityEngine;

public class GameManager : Mono
{
    public static GameManager I;

    public DiceSystem DiceSystem = new();
    public CardSystem CardSystem = new();

    public SceneInterface sceneInterface;

    private void Awake()
    {
        场景初始化();
    }


    public void 场景初始化()
    {
        单例初始化();
    }

    private void 单例初始化()
    {
        if (I == null)
        {
            I = this;
        }
        else
        {
            if (I != this) Destroy(gameObject);
        }

        DontDestroyOnLoad(gameObject);
    }
}