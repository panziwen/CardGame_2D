using UnityEngine;

public static class RuntimeLog
{
    public static void Debug(string message)
    {
        if (GameManager.IsDebugMode)
            UnityEngine.Debug.Log(message);
    }

    public static void Debug(string message, Object context)
    {
        if (GameManager.IsDebugMode)
            UnityEngine.Debug.Log(message, context);
    }
}
