using System;
using System.Collections.Generic;

public class CustomEvent
{
    private class HandlerEntry
    {
        public Action Handler;
        public int    Remaining; // -1 = 无限次数

        public HandlerEntry(Action handler, int times)
        {
            Handler   = handler;
            Remaining = times;
        }
    }

    private readonly List<HandlerEntry> _handlers = new();

    public void AddListener(Action h) => AddListener(h, -1);

    public void AddListener(Action h, int times)
    {
        if (h == null || (times == 0)) return;
        _handlers.Add(new HandlerEntry(h, times));
    }

    public void RemoveListener(Action h)
    {
        _handlers.RemoveAll(entry => entry.Handler == h);
    }

    public void Invoke()
    {
        for (int i = _handlers.Count - 1; i >= 0; i--)
        {
            var entry = _handlers[i];
            try
            {
                entry.Handler?.Invoke();
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogError(ex);
            }

            if (entry.Remaining > 0)
            {
                entry.Remaining--;
                if (entry.Remaining == 0)
                {
                    _handlers.RemoveAt(i);
                }
            }
        }
    }

    public void RemoveAllListeners() => _handlers.Clear();
}

public class CustomEvent<T>
{
    private event Action<T> _handlers;
    public void             AddListener(Action<T>    h)   => _handlers += h;
    public void             RemoveListener(Action<T> h)   => _handlers -= h;
    public void             Invoke(T                 arg) => _handlers?.Invoke(arg);
    public void             RemoveAllListeners()          => _handlers = null;
}