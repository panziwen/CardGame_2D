public class OBJ : Mono
{
    protected EventCenter _GlobalEventCenter;
    public    EventCenter SelfEventCenter = new();

    public void Init(EventCenter globalEventCenter)
    {
        _GlobalEventCenter = globalEventCenter;
    }

    protected virtual void EventListener()
    {
    }
}