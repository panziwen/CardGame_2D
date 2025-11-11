public abstract class BaseSystem
{
    public             GlobalUIManager GlobalUIManager   => GlobalUIManager.I;
    public             EventCenter     GlobalEventCenter => DataStream.I.EventCenter;
    protected abstract void            EventListener();

    // public virtual void Init()
    // {
    // }
}