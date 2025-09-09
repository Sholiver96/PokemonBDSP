using PokemonBDSP.Domain.ValueObjects;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PokemonBDSP.Domain.Battle.Runtime
{
    public sealed record TrainerPokemon(
        string SpeciesId,
        int Level,
        StatBlock IVs,
        StatBlock EVs,
        string NatureId,
        string AbilityId,
        string? ItemId,
        string[] MoveIds
    );
}

