using PokemonBDSP.Domain.ValueObjects;

namespace PokemonBDSP.Domain.Data
{
    public sealed record Nature(
        string Id,
        string Name, 
        Stat? Increased,
        Stat? Decreased
    );
    public static class NatureLookup
    {
        public static double GetModifier(Nature nature, Stat stat)
        {
            if (nature.Increased == stat && nature.Decreased == stat) return 1.0;
            if (nature.Increased == stat) return 1.1;
            if (nature.Decreased == stat) return 0.9;
            return 1.0;
        }
    }
}
