using PokemonBDSP.Domain.Battle;
using PokemonBDSP.Domain.Battle.Controllers;

namespace BattleAiTraining.Controller
{
    public sealed class RandomController : IController
    {
        public Task<ActionChoice> ChooseActionAsync(BattleContext ctx, Side side, CancellationToken ct = default)
        {
            var self = side.Active;
            // Collect valid move indices (non-null and PP > 0)
            var valid = Enumerable.Range(0, Math.Min(4, self.Moves.Length))
                .Where(i => self.Moves[i] != null && self.GetPP(i) > 0)
                .ToArray();
            int actionIdx;
            if (valid.Length == 0)
            {
                // No valid moves: pick slot 0 as a last resort (engine will handle it)
                actionIdx = 0;
                ctx.Info($"{side.Name} (Random) has no valid PP — selecting slot 1 as fallback.");
            }
            else
            {
                // Use the environment RNG for determinism
                int pick = ctx.Rng.NextInt(0, valid.Length);
                actionIdx = valid[pick];
                ctx.Info($"{side.Name} (Random) selects: {self.Moves[actionIdx].Name}");
            }
            return Task.FromResult(new ActionChoice(actionIdx, 0));
        }
    }
}
