using PokemonBDSP.Domain.ValueObjects;

namespace PokemonBDSP.Domain.Data
{
    public sealed record Species(
        int Dex,
        string Id,
        string Name,
        PokeType[] Types,         // length 1 or 2
        StatBlock BaseStats,
        string[] Abilities,       // regular abilities
        string? HiddenAbility,    // optional
        EVYield EVYield,
        double WeightKg,
        Learnset Learnset
    );
}
