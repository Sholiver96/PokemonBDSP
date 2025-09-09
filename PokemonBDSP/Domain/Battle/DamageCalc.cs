using PokemonBDSP.Domain.Battle.Runtime;
using PokemonBDSP.Domain.Data;
using PokemonBDSP.Domain.ValueObjects;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PokemonBDSP.Domain.Battle
{
    public static class DamageCalc
    {
        // Simplified Gen IV-like formula without crit, burn, items, abilities, weather:
        // damage = (((2*L/5 + 2) * Power * A/D) / 50 + 2) * Modifiers
        // Modifiers (v1): STAB and type effectiveness only
        public static int ComputeDamage(BattleContext ctx, BattlePokemon atk, BattlePokemon def, Move move, int power)
        {
            bool isPhysical = move.Category == MoveCategory.Physical;
            int level = atk.Level;
            int A = isPhysical ? atk.GetBattleAttack() : atk.GetBattleSpAttack();
            int D = isPhysical ? def.GetBattleDefense() : def.GetBattleSpDefense();
            int basePart = ((2 * level) / 5) + 2;
            int raw = (basePart * power * A) / Math.Max(1, D);
            raw = (raw / 50) + 2;
            double stab = atk.HasType(move.Type) ? 1.5 : 1.0;
            double type = TypeChart.Effectiveness(move.Type, def.Species.Types);
            double rand = 0.85 + ctx.Rng.NextDouble() * 0.15; // 0.85–1.00
            double modifiers = stab * type * rand;
            // Future hooks:
            // modifiers *= AbilityModifier(...);
            // modifiers *= ItemModifier(...);
            // modifiers *= WeatherModifier(...);
            // modifiers *= ScreenModifier(...);
            double result = raw * modifiers;
            return (int)Math.Floor(result);
        }
    }
}
