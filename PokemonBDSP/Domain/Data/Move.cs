using PokemonBDSP.Domain.ValueObjects;

namespace PokemonBDSP.Domain.Data
{
    public sealed record Move(
        string Id,
        string Name,
        PokeType Type,
        MoveCategory Category,
        int? Power,          // null for “—”
        int? Accuracy,       // null for “—” (always hits/varies)
        int PP,
        int Priority,
        MoveTarget Target,
        MoveFlag Flags,
        string? EffectId,    // e.g., "lower_stat", "weather_ball", "drain"
        Dictionary<string, string>? EffectParams // flexible parameters for effect
    );
}
