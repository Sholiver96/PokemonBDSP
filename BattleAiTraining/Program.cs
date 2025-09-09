using BattleAiTraining;
using BattleAiTraining.Controller;
using PokemonBDSP.Domain.Battle;
using PokemonBDSP.Domain.Battle.Controllers;
using PokemonBDSP.Domain.Battle.RNG;
using PokemonBDSP.Domain.Battle.Runtime;
using PokemonBDSP.Domain.ValueObjects;
using PokemonBDSP.Infrastructure.Dex;
using TorchSharp;
using TorchSharp.Modules;
using static TorchSharp.torch;

class Program
{
    // Choose opponent for Side B by changing this enum:
    enum OpponentMode { Fixed, Random, Self, OtherTraining }
    // Set your preferred mode here:
    private const OpponentMode ModeB = OpponentMode.Random;
    // Examples:
    // private const OpponentMode ModeB = OpponentMode.Fixed;
    // private const OpponentMode ModeB = OpponentMode.Self;
    // private const OpponentMode ModeB = OpponentMode.OtherTraining;
    public static async Task Main()
    {
        var device = torch.cuda.is_available() ? torch.CUDA : torch.CPU;
        Console.WriteLine($"Using device: {device.type}");
        var policyA = Nets.CreatePolicyNet(100, 64).to(device);
        var trainerA = new ReinforceTrainer(policyA, device, lr: 1e-3, gamma: 0.99);
        Sequential? policyB = null;
        ReinforceTrainer? trainerB = null;
        if (ModeB == OpponentMode.OtherTraining)
        {
            policyB = Nets.CreatePolicyNet(100, 64).to(device);
            trainerB = new ReinforceTrainer(policyB, device, lr: 1e-3, gamma: 0.99);
        }
        Func<(BattleContext ctx, Side sideA, Side sideB)> createEnv = CreateEnvironment;
        Func<TrainingPolicyController> makeCtrlA = () => new TrainingPolicyController(policyA, device, seed: 111);
        Func<IController> makeOpponent = ModeB switch
        {
            OpponentMode.Fixed => () => new FixedMoveController(preferredSlot: 1, fallbackToFirstValid: true),
            OpponentMode.Random => () => new RandomController(),
            OpponentMode.Self => () => new TorchEvalController(policyA, device), // opponent uses policyA but is not trained
            OpponentMode.OtherTraining => () => new TrainingPolicyController(policyB!, device, seed: 333), // opponent is its own trainable policy
            _ => () => new RandomController()
        };
        int iterations = 30;
        int episodesPerIter = 10;
        for (int iter = 1; iter <= iterations; iter++)
        {
            double avgLossA;
            double avgLossB = 0.0;
            if (ModeB == OpponentMode.OtherTraining)
            {
                // Train A vs B (B has its own policy), then train B vs A
                avgLossA = await trainerA.TrainOneBatchVsOpponent(
                    createLearnerCtrlA: makeCtrlA,
                    createOpponentCtrlB: makeOpponent,      // B controller
                    createEnv: createEnv,
                    episodes: episodesPerIter
                );
                avgLossB = await trainerB!.TrainOneBatchVsOpponent(
                    createLearnerCtrlA: () => new TrainingPolicyController(policyB!, device, seed: 222),
                    createOpponentCtrlB: () => new TorchEvalController(policyA, device),
                    createEnv: createEnv,
                    episodes: episodesPerIter
                );
            }
            else
            {
                // Train A vs non-learning opponent (Random, Fixed, or Self using policyA)
                avgLossA = await trainerA.TrainOneBatchVsOpponent(
                    createLearnerCtrlA: makeCtrlA,
                    createOpponentCtrlB: makeOpponent,
                    createEnv: createEnv,
                    episodes: episodesPerIter
                );
            }
            Console.WriteLine(
                ModeB == OpponentMode.OtherTraining
                    ? $"Iter {iter}/{iterations} — Avg policyA loss: {avgLossA:F4}, policyB loss: {avgLossB:F4}"
                    : $"Iter {iter}/{iterations} — Avg policyA loss: {avgLossA:F4}"
            );
        }
        Console.WriteLine("Training complete. Running evaluation...\n");
        await RunEvaluation(policyA, policyB, device);
    }
    // Builds a fresh 1v1 environment with early species/moves (you can customize per mode).
    private static (BattleContext ctx, Side sideA, Side sideB) CreateEnvironment()
    {
        var dex = JsonDexRepository.LoadFromFolder("data");
        var factory = new BattleFactory(dex);
        var aBuild = new TrainerPokemon(
            SpeciesId: "turtwig", Level: 100,
            IVs: new StatBlock(31, 31, 31, 31, 31, 31),
            EVs: new StatBlock(0, 0, 0, 0, 0, 0),
            NatureId: "adamant", AbilityId: "overgrow", ItemId: null,
            MoveIds: new[] { "swords-dance", "tackle" }
        );
        var bBuild = new TrainerPokemon(
            SpeciesId: "chimchar", Level: 100,
            IVs: new StatBlock(31, 31, 31, 31, 31, 31),
            EVs: new StatBlock(0, 0, 0, 0, 0, 0),
            NatureId: "adamant", AbilityId: "overgrow", ItemId: null,
            MoveIds: new[] { "scratch" }
        );
        var aMon = factory.Create(aBuild);
        var bMon = factory.Create(bBuild);
        // temporary dummy controllers to satisfy ctor; trainer injects per-episode
        var dummy = new DummyController();
        var sideA = new Side("Train A", aMon, dummy);
        var sideB = new Side("Train B", bMon, dummy);
        var ctx = new BattleContext(sideA, sideB, new DeterministicRng(seed: 123));
        return (ctx, sideA, sideB);
    }
    // Optional: If you want A/B to both be policy controllers per episode (e.g., for ModeB.OtherTraining),
    // you can keep a unified environment creator here. For simplicity, it shares the same species/moves.
    private static (BattleContext ctx, Side sideA, Side sideB) CreateEnvironmentForSharedControllers(Device device, Sequential policyA, Sequential policyB)
        => CreateEnvironment();
    // After training, evaluate learned policyA against your chosen mode for B
    private static async Task RunEvaluation(Sequential policyA, Sequential? policyB, Device device)
    {
        var dex = JsonDexRepository.LoadFromFolder("data");
        var factory = new BattleFactory(dex);
        var aBuild = new TrainerPokemon(
            SpeciesId: "turtwig", Level: 100,
            IVs: new StatBlock(31, 31, 31, 31, 31, 31),
            EVs: new StatBlock(0, 0, 0, 0, 0, 0),
            NatureId: "adamant", AbilityId: "overgrow", ItemId: null,
            MoveIds: new[] { "swords-dance", "tackle" }
        );
        var bBuild = new TrainerPokemon(
            SpeciesId: "chimchar", Level: 100,
            IVs: new StatBlock(31, 31, 31, 31, 31, 31),
            EVs: new StatBlock(0, 0, 0, 0, 0, 0),
            NatureId: "adamant", AbilityId: "overgrow", ItemId: null,
            MoveIds: new[] { "scratch" }
        );
        var aMon = factory.Create(aBuild);
        var bMon = factory.Create(bBuild);
        // Side A always uses policyA in eval
        var ctrlA = new TorchEvalController(policyA, device);
        // Side B controller based on mode
        IController ctrlB = ModeB switch
        {
            OpponentMode.Fixed => new FixedMoveController(preferredSlot: 1, fallbackToFirstValid: true),
            OpponentMode.Random => new RandomController(),
            OpponentMode.Self => new TorchEvalController(policyA, device),
            OpponentMode.OtherTraining => new TorchEvalController(policyB!, device),
            _ => new RandomController()
        };
        var sideA = new Side("Eval A", aMon, ctrlA);
        var sideB = new Side("Eval B", bMon, ctrlB);
        var ctx = new BattleContext(sideA, sideB, new DeterministicRng(seed: 999));
        var engine = new TurnEngine();
        var rtA = new RewardTracker(aMon.CurrentHP, bMon.CurrentHP);
        var rtB = new RewardTracker(bMon.CurrentHP, aMon.CurrentHP);
        double cumA = 0, cumB = 0;
        Console.WriteLine($"Evaluation start — ModeB: {ModeB}");
        while (true)
        {
            bool over = await engine.ExecuteTurnAsync(ctx);
            double rA = rtA.PerTurnReward(aMon.CurrentHP, aMon.MaxHP, bMon.CurrentHP, bMon.MaxHP);
            double rB = rtB.PerTurnReward(bMon.CurrentHP, bMon.MaxHP, aMon.CurrentHP, aMon.MaxHP);
            cumA += rA; cumB += rB;
            ctx.Info($"[Eval Rewards] Turn {ctx.TurnNumber}: A={rA:F3} (cum={cumA:F3}), B={rB:F3} (cum={cumB:F3})");
            ctx.Log.PrintAndClear();
            if (over)
            {
                bool aWon = sideB.IsFainted && !sideA.IsFainted;
                bool bWon = sideA.IsFainted && !sideB.IsFainted;
                double rTA = RewardTracker.TerminalReward(aWon, aMon.CurrentHP, aMon.MaxHP, bMon.CurrentHP, bMon.MaxHP);
                double rTB = RewardTracker.TerminalReward(bWon, bMon.CurrentHP, bMon.MaxHP, aMon.CurrentHP, aMon.MaxHP);
                cumA += rTA; cumB += rTB;
                Console.WriteLine($"[Eval Terminal] A rT={rTA:F3} (total={cumA:F3}), B rT={rTB:F3} (total={cumB:F3})");
                Console.WriteLine("Evaluation complete.");
                Console.WriteLine($"Final HP — A: {aMon.CurrentHP}/{aMon.MaxHP}, B: {bMon.CurrentHP}/{bMon.MaxHP}");
                break;
            }
        }
    }
    // Dummy controller used only in CreateEnvironment before trainer injects per-episode controllers
    private sealed class DummyController : IController
    {
        public Task<ActionChoice> ChooseActionAsync(BattleContext ctx, Side side, System.Threading.CancellationToken ct = default)
            => Task.FromResult(new ActionChoice(0, 0));
    }
}