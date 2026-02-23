public abstract class BaseSystem
{
    private static readonly EventCenter FallbackEventCenter = new();
    public             GlobalUIManager GlobalUIManager   => GlobalUIManager.I;
    public             EventCenter     GlobalEventCenter
    {
        get
        {
            if (DataStream.TryGetExisting(out var ds) && ds?.EventCenter != null)
                return ds.EventCenter;
            return FallbackEventCenter;
        }
    }
    protected abstract void            EventListener();
}
