using PokemonBDSP.Domain.Battle.RNG;
using PokemonBDSP.Domain.Battle.Runtime;

namespace PokemonBDSP.Domain.Battle
{
    public sealed class BattleContext
    {
        public Side SideA { get; }
        public Side SideB { get; }
        public IRng Rng { get; }
        public BattleLog Log { get; } = new();
        public int TurnNumber { get; private set; } = 0;
        public double ShapingA { get; private set; }
        public double ShapingB { get; private set; }
        // Future: Weather/Terrain/Screens/Spikes, etc.
        // public FieldState Field { get; } = new();
        public BattleContext(Side a, Side b, IRng rng)
        {
            SideA = a;
            SideB = b;
            Rng = rng;
            TurnNumber = 0;
        }
        public void NextTurn() => TurnNumber++;
        public Side OpponentOf(Side s) => ReferenceEquals(s, SideA) ? SideB : SideA;
        // Convenience logging helpers
        public void Info(string message) => Log.Add(message);
        public void Miss(BattlePokemon user, string moveName)
            => Log.Add($"{OwnerOf(user).Name}'s {user.Species.Name} used {moveName}, but it missed!");
        public void Hit(BattlePokemon user, string moveName, int damage)
            => Log.Add($"{OwnerOf(user).Name}'s {user.Species.Name} used {moveName}! It dealt {damage} damage.");
        public void Faint(BattlePokemon mon)
            => Log.Add($"{OwnerOf(mon).Name}'s {mon.Species.Name} fainted!");
        // Utility: find which side owns this Pokémon
        public Side OwnerOf(BattlePokemon mon)
        {
            if (ReferenceEquals(SideA.Active, mon)) return SideA;
            if (ReferenceEquals(SideB.Active, mon)) return SideB;
            throw new InvalidOperationException("BattlePokemon does not belong to this context.");
        }
        public void AddShaping(Side side, double value)
        {
            if (ReferenceEquals(side, SideA)) ShapingA += value;
            else if (ReferenceEquals(side, SideB)) ShapingB += value;
        }
        public (double a, double b) ConsumeShaping()
        {
            var a = ShapingA;
            var b = ShapingB;
            ShapingA = 0.0;
            ShapingB = 0.0;
            return (a, b);
        }
    }
}
