public class OBJ : Mono
{
    protected EventCenter GlobalEventCenter => DataStream.I.EventCenter;
    public    EventCenter Event = new();


    protected virtual void EventListener()
    {
    }
}   