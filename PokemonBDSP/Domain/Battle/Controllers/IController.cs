using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PokemonBDSP.Domain.Battle.Controllers
{
    public interface IController
    {
        // Return the action for this turn. For now: choose a move (0..3).
        Task<ActionChoice> ChooseActionAsync(BattleContext ctx, Side side, CancellationToken ct = default);
    }
    public sealed record ActionChoice(int MoveSlotIndex /* 0..3 */, int? TargetIndex = 0);
}
