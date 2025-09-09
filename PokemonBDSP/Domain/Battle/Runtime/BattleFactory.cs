using PokemonBDSP.Domain.Data;
using PokemonBDSP.Infrastructure.Dex;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PokemonBDSP.Domain.Battle.Runtime
{
    public sealed class BattleFactory
    {
        private readonly IPokedexRepository _dex;
        public BattleFactory(IPokedexRepository dex) => _dex = dex;

        public BattlePokemon Create(TrainerPokemon build)
        {
            var species = _dex.Species[build.SpeciesId];
            var nature = _dex.Natures[build.NatureId];
            var ability = _dex.Abilities[build.AbilityId];
            Item? item = string.IsNullOrEmpty(build.ItemId) ? null : _dex.Items[build.ItemId];
            var moves = build.MoveIds.Select(a => _dex.Moves[a]).ToArray();

            return new BattlePokemon(species, build, nature, ability, item, moves);
        }
    }
}
