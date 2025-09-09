using PokemonBDSP.Domain.Battle;
using PokemonBDSP.Domain.Battle.Controllers;

namespace BattleAiTraining.Controller
{
    public sealed class FixedMoveController : IController
    {
        private readonly int _preferredSlot;       // 0..3
        private readonly bool _fallbackToFirstValid;
        // preferredSlot: 0..3 for moves 1..4 in UI
        // fallbackToFirstValid: if true, choose the first valid move when the preferred is invalid
        public FixedMoveController(int preferredSlot, bool fallbackToFirstValid = true)
        {
            if (preferredSlot is < 0 or > 3)
                throw new ArgumentOutOfRangeException(nameof(preferredSlot), "Expected 0..3");
            _preferredSlot = preferredSlot;
            _fallbackToFirstValid = fallbackToFirstValid;
        }
        public Task<ActionChoice> ChooseActionAsync(BattleContext ctx, Side side, CancellationToken ct = default)
        {
            var self = side.Active;
            bool PreferredIsValid()
                => _preferredSlot < self.Moves.Length
                   && self.Moves[_preferredSlot] != null
                   && self.GetPP(_preferredSlot) > 0;
            int actionIdx;
            if (PreferredIsValid())
            {
                actionIdx = _preferredSlot;
                ctx.Info($"{side.Name} (Fixed) selects preferred: {self.Moves[actionIdx].Name}");
            }
            else if (_fallbackToFirstValid)
            {
                var firstValid = Enumerable.Range(0, Math.Min(4, self.Moves.Length))
                    .FirstOrDefault(i => self.Moves[i] != null && self.GetPP(i) > 0, -1);
                if (firstValid >= 0)
                {
                    actionIdx = firstValid;
                    ctx.Info($"{side.Name} (Fixed) fallback selects: {self.Moves[actionIdx].Name}");
                }
                else
                {
                    // No valid moves at all
                    actionIdx = _preferredSlot; // pick preferred anyway; engine will handle PP check/log
                    ctx.Info($"{side.Name} (Fixed) no valid moves — attempting slot {actionIdx + 1} (may fail).");
                }
            }
            else
            {
                // No fallback requested; stick with preferred even if invalid
                actionIdx = _preferredSlot;
                ctx.Info($"{side.Name} (Fixed) preferred invalid, but fallback disabled — attempting {self.Moves[actionIdx]?.Name ?? "Empty"}.");
            }
            return Task.FromResult(new ActionChoice(actionIdx, 0));
        }
    }
}
