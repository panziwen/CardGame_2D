public class OBJ : Mono
{
    protected EventCenter _GlobalEventCenter => DataStream.I.EventCenter;
    public    EventCenter SelfEventCenter = new();


    protected virtual void EventListener()
    {
    }
}