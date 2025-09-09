using PokemonBDSP.Domain.Battle;
using PokemonBDSP.Domain.Battle.Runtime;
using PokemonBDSP.Domain.Data;

namespace PokemonBDSP.Effects
{
    public interface IMoveEffect
    {
        void Apply(BattleContext ctx, BattlePokemon user, BattlePokemon target, Move move);
    }
}
