public class OBJ : MonoBase
{
    public EventCenter Event = new();
    protected EventCenter GlobalEventCenter
    {
        get
        {
            if (DataStream.TryGetExisting(out var ds) && ds?.EventCenter != null)
                return ds.EventCenter;
            return Event;
        }
    }


    protected virtual void EventListener()
    {
    }
}   
