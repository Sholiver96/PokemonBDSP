namespace PokemonBDSP.Domain.ValueObjects
{
    public enum Stat
    {
        HP,
        Attack,
        Defense,
        SpAttack,
        SpDefense,
        Speed,
        Accuracy,
        Evasion
    }
    public readonly record struct StatBlock(int HP, int Attack, int Defense, int SpAttack, int SpDefense, int Speed);
    public readonly record struct EVYield(int HP, int Attack, int Defense, int SpAttack, int SpDefense, int Speed);

}
