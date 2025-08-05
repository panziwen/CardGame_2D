public abstract class BaseSystem
{
    public             GlobalUIManager GlobalUIManager => GlobalUIManager.I;
    protected abstract void            EventListener();

    // public virtual void Init()
    // {
    // }
}