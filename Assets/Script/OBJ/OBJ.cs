public class OBJ : Mono
{
    public    EventCenter SelfEventCenter = new EventCenter();
    protected EventCenter _GlobalEventCenter;

    public void Init(EventCenter globalEventCenter)
    {
        _GlobalEventCenter = globalEventCenter;
    }

    protected virtual void EventListener()
    {
    }
}