public class OBJ : MonoBase
{
    protected EventCenter GlobalEventCenter => DataStream.I.EventCenter;
    public    EventCenter Event = new();


    protected virtual void EventListener()
    {
    }
}   
