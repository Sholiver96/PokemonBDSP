using PokemonBDSP.Domain.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PokemonBDSP.Infrastructure.Dex
{
    public static class DexValidator
    {
        public static void Validate(IPokedexRepository dex)
        {
            foreach (var pokemon in dex.Species.Values)
            {
                if (pokemon.Types.Length is < 1 or > 2) 
                    throw new Exception($"{pokemon.Id}: must have 1 or 2 types");

                foreach (var ability in pokemon.Abilities)
                    if (!dex.Abilities.ContainsKey(ability)) 
                        throw new Exception($"{pokemon.Id}: ability '{ability}' not found.");
                if (!string.IsNullOrEmpty(pokemon.HiddenAbility) && !dex.Abilities.ContainsKey(pokemon.HiddenAbility)) 
                    throw new Exception($"{pokemon.Id}: hidden ability '{pokemon.HiddenAbility}' not found.");

                foreach (var move in pokemon.Learnset.LevelUp)
                    if (!dex.Moves.ContainsKey(move.MoveId))
                        throw new Exception($"{pokemon.Id}: level-up move '{move.MoveId}' not found.");
                foreach (var move in pokemon.Learnset.Machines)
                    if (!dex.Moves.ContainsKey(move))
                        throw new Exception($"{pokemon.Id}: machine move '{move}' not found.");
                foreach (var move in pokemon.Learnset.EggMoves)
                    if (!dex.Moves.ContainsKey(move))
                        throw new Exception($"{pokemon.Id}: egg move '{move}' not found.");
            }
        }
    }
}
