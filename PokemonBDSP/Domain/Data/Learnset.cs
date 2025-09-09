namespace PokemonBDSP.Domain.Data
{
    public sealed record Learnset(
        List<LevelUpMove> LevelUp,
        List<string> Machines,    // TM/HM/TR IDs if you include them
        List<string> EggMoves
    );
    public sealed record LevelUpMove(int Level, string MoveId);
}
