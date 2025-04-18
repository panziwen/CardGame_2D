using System;
using UnityEngine;

public class Mono : MonoBehaviour
{
    private void Start()
    {
        FirstInit();
        Init();
        LastInit();
    }

    private void FixedUpdate()
    {
        Effect();
    }

    protected virtual void FirstInit()
    {
    }

    protected virtual void Init()
    {
    }

    protected virtual void LastInit()
    {
    }

    protected virtual void Effect()
    {
    }
}