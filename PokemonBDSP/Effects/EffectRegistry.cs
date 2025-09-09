namespace PokemonBDSP.Effects
{
    public sealed class EffectRegistry
    {
        private readonly Dictionary<string, IMoveEffect> _effects = new(StringComparer.OrdinalIgnoreCase);
        public void Register(string id, IMoveEffect effect) => _effects[id] = effect;
        public IMoveEffect? Resolve(string? id) => id is null ? null : _effects.GetValueOrDefault(id);
    }
}
