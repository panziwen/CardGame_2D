public class OBJ : Mono
{
    protected EventCenter GlobalEventCenter => DataStream.I.EventCenter;
    public    EventCenter SelfEventCenter = new();


    protected virtual void EventListener()
    {
    }
}