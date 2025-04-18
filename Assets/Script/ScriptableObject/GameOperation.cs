using System;
using System.Collections.Generic;
using System.Linq;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.Tilemaps;

[Serializable]
[CreateAssetMenu(fileName = "GameOperation", menuName = "DataAssetGeneration/GameOperation", order = 0)]
public class GameOperation : ScriptableObject
{
    private static GameOperation _instance;

    public static GameOperation I
    {
        get
        {
            if (_instance == null) _instance = Resources.Load<GameOperation>("DataSet/GameOperation");

            return _instance;
        }
    }

    public int Operations = 5;
}