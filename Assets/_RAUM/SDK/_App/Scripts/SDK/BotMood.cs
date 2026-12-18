namespace Raum.Sdk
{
    /// <summary>
    /// The mood of something a Bot says. Set per text in the Bot's list; the Bot reports it with On Mood Changed and a
    /// Bot Body with a Mood parameter in its Animator receives it as a number (Neutral = 0, Friendly = 1, ...).
    /// </summary>
    public enum BotMood
    {
        Neutral = 0,
        Friendly = 1,
        Sad = 2,
        Annoyed = 3,
        Excited = 4
    }
}
