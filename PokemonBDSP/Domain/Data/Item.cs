namespace PokemonBDSP.Domain.Data
{
    public sealed record Item(
        string Id,
        string Name,
        string? EffectId,
        Dictionary<string, string>? EffectParams,
        string? Summary
    );
}
