namespace PokemonBDSP.Domain.ValueObjects
{
    public enum MoveCategory
    {
        Physical,
        Special,
        Status
    }
    public enum MoveTarget
    {
        Self,
        Opponent,
        AllAdjacentFoes,
        UserOrAlly,
        AllAdjacent,
        AllFoes,
        AllAllies,
        EntireField
    }
    [Flags]
    public enum MoveFlag
    {
        None = 0,
        Contact = 1 << 0,
        Sound = 1 << 1,
        Punch = 1 << 2,
        Projectile = 1 << 3,
        Bite = 1 << 4,
        Pulse = 1 << 5,
        Recoil = 1 << 6,
        Heal = 1 << 7,
        Dance = 1 << 8,
    }
}
