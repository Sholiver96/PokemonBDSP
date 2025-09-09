namespace PokemonBDSP.Domain.Battle.Controllers
{
    public sealed class ConsoleController : IController
    {
        public async Task<ActionChoice> ChooseActionAsync(BattleContext ctx, Side side, CancellationToken ct = default)
        {
            var self = side.Active;
            var opp = side == ctx.SideA ? ctx.SideB.Active : ctx.SideA.Active;
            Console.WriteLine($"Turn {ctx.TurnNumber + 1} — {side.Name} to choose");
            Console.WriteLine($"{side.Name}: {self.Species.Name} Lv{self.Level} HP {self.CurrentHP}/{self.MaxHP}");
            Console.WriteLine($"Opp: {opp.Species.Name} Lv{opp.Level} HP {opp.CurrentHP}/{opp.MaxHP}");
            Console.WriteLine("Moves:");
            for (int i = 0; i < self.Moves.Length; i++)
            {
                var mv = self.Moves[i];
                int pp = self.GetPP(i);
                Console.WriteLine($"{i + 1}. {mv.Name} [{mv.Type}] Pow:{mv.Power?.ToString() ?? "—"} Acc:{mv.Accuracy?.ToString() ?? "—"} PP:{pp}");
            }
            int choice = -1;
            while (choice is < 1 or > 4 || self.GetPP(choice - 1) <= 0 || self.Moves[choice - 1] == null)
            {
                Console.Write("Choose a move (1-4): ");
                var line = Console.ReadLine();
                if (int.TryParse(line, out var c)) choice = c;
            }
            await Task.Yield();
            return new ActionChoice(choice - 1, 0);
        }
    }
}
