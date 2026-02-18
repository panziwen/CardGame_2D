using UnityEngine;

public class PersistentRoot : MonoBehaviour
{
    private static PersistentRoot _instance;

    private void Awake()
    {
        if (_instance != null)
        {
            Destroy(gameObject); // 已有一个，销毁重复的
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);
    }
}
