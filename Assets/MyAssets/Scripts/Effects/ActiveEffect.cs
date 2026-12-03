public class ActiveEffect
{
    public EffectDataSO Data;
    public int RemainingTurns;
    public int StackCount = 1;
    public int TurnsActive;
    // Buffs granted to a party member after they acted this round skip the end-of-round tick, so they last into their next turn
    public bool SkipNextTick;
}