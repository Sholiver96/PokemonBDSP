using PokemonBDSP.Domain.Battle.Controllers;
using PokemonBDSP.Domain.Battle.Runtime;
using PokemonBDSP.Domain.Data;
using PokemonBDSP.Domain.ValueObjects;

namespace PokemonBDSP.Domain.Battle
{
    public sealed class TurnEngine
    {
        public async Task<bool> ExecuteTurnAsync(BattleContext ctx, CancellationToken ct = default)
        {
            if (ctx.SideA.IsFainted || ctx.SideB.IsFainted) return true;
            ctx.NextTurn();
            // 1) Pre-turn hooks — no-ops for now
            PreTurn(ctx);
            // 2) Collect actions SEQUENTIALLY (prevents concurrent forward on shared net)
            var actA = await ctx.SideA.Controller.ChooseActionAsync(ctx, ctx.SideA, ct);
            // If something in PreTurn ever KO’d a mon, you could early out; for now continue.
            var actB = await ctx.SideB.Controller.ChooseActionAsync(ctx, ctx.SideB, ct);
            // 3) Determine order by priority, then speed, then random tie-break
            var order = SortActionOrder(ctx, (ctx.SideA, actA), (ctx.SideB, actB));
            // 4) Execute actions in order
            foreach (var (side, action) in order)
            {
                if (side.IsFainted) continue; // fainted before acting
                var user = side.Active;
                var foe = ctx.OpponentOf(side).Active;
                var move = user.Moves[action.MoveSlotIndex];
                // Validate PP
                if (user.GetPP(action.MoveSlotIndex) <= 0)
                {
                    ctx.Info($"{side.Name}'s {user.Species.Name} has no PP left for {move.Name}!");
                    continue;
                }
                OnActionStart(ctx, side, action);
                // Spend PP and accuracy roll
                SpendPP(user, action.MoveSlotIndex, 1);
                bool hits = CheckHit(ctx, user, foe, move);
                if (!hits)
                {
                    ctx.Miss(user, move.Name);
                    continue;
                }
                // Damage (simplified)
                if (move.Power is { } power)
                {
                    int dmg = DamageCalc.ComputeDamage(ctx, user, foe, move, power);
                    dmg = Math.Max(1, dmg);
                    foe.CurrentHP = Math.Max(0, foe.CurrentHP - dmg);
                    ctx.Hit(user, move.Name, dmg);
                    OnDamageDealt(ctx, user, foe, move, dmg);
                    MoveEffectRunner.ApplyOnHitSecondary(ctx, side, user, foe, move);
                    if (foe.CurrentHP == 0)
                    {
                        ctx.Faint(foe);
                        OnFaint(ctx, foe, user);
                        // For v1: end remaining actions if a faint occurs
                        break;
                    }
                }
                else
                {
                    // Status/other not implemented
                    ctx.Info($"{side.Name}'s {user.Species.Name} used {move.Name}.");
                    MoveEffectRunner.ApplyOnHitSecondary(ctx, side, user, foe, move);
                }
            }
            // 5) End turn hooks — no-ops for now
            EndTurn(ctx);
            // 6) Determine if battle is over
            return ctx.SideA.IsFainted || ctx.SideB.IsFainted;
        }

        private static bool CheckHit(BattleContext ctx, BattlePokemon user, BattlePokemon target, Move move)
        {
            if (move.Accuracy is null) return true;
            double baseAcc = move.Accuracy.Value / 100.0;
            // Apply accuracy/evasion stages
            double accMult = StageFormulas.AccEvaMultiplier(user.Stages.Get(Stat.Accuracy));
            double evaMult = StageFormulas.AccEvaMultiplier(target.Stages.Get(Stat.Evasion));
            double finalAcc = baseAcc * (accMult / evaMult);
            // Clamp to [0, 0.995] to keep some misses if you want; or [0,1]
            finalAcc = Math.Clamp(finalAcc, 0.0, 0.999);
            return ctx.Rng.NextDouble() < finalAcc;
        }

        private static (Side side, ActionChoice action)[] SortActionOrder(
            BattleContext ctx,
            (Side side, ActionChoice action) a,
            (Side side, ActionChoice action) b)
        {
            var moveA = a.side.Active.Moves[a.action.MoveSlotIndex];
            var moveB = b.side.Active.Moves[b.action.MoveSlotIndex];
            int priA = moveA.Priority;
            int priB = moveB.Priority;
            if (priA != priB) return priA > priB ? new[] { a, b } : new[] { b, a };
            int speA = a.side.Active.GetBattleSpeed();
            int speB = b.side.Active.GetBattleSpeed();
            if (speA != speB) return speA > speB ? new[] { a, b } : new[] { b, a };
            // Speed tie
            return ctx.Rng.NextInt(0, 2) == 0 ? new[] { a, b } : new[] { b, a };
        }
        private static void SpendPP(BattlePokemon user, int slot, int amount)
        {
            user.SetPP(slot, Math.Max(0, user.GetPP(slot) - amount));
        }
        private static void PreTurn(BattleContext ctx) { }
        private static void OnActionStart(BattleContext ctx, Side actingSide, ActionChoice choice) { }
        private static void OnDamageDealt(BattleContext ctx, BattlePokemon user, BattlePokemon target, Move move, int damage) { }
        private static void OnFaint(BattleContext ctx, BattlePokemon fainted, BattlePokemon opponent) { }
        private static void EndTurn(BattleContext ctx) { }
    }
}
