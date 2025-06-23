public class MagicCard : Skill
{
    protected override void Effect()
    {
        base.Effect();
    }

    protected override void Init()
    {
        if (EventCenter != null)
        {
            EventCenter.OnMagicCardPlayed.AddListener(Effect);
            EventCenter.OnMagicCardPlayedEnd.AddListener(UnLoad);
        }
    }

    protected override void UnLoad()
    {
        base.UnLoad();
    }
}