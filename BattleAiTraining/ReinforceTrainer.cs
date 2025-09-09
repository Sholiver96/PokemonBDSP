using BattleAiTraining.Controller;
using PokemonBDSP.Domain.Battle;
using PokemonBDSP.Domain.Battle.Controllers;
using PokemonBDSP.Domain.Battle.RNG;
using TorchSharp;
using TorchSharp.Modules;
using static TorchSharp.torch;

namespace BattleAiTraining
{
    /// <summary>
    /// Minimal on-policy episode buffer for REINFORCE.
    /// Stores only log-probs (graph-connected), rewards, and dones.
    /// </summary>
    public sealed class EpisodeBuffer
    {
        public readonly List<Tensor> LogProbs = new();   // [1] per step, on model device
        public readonly List<double> Rewards = new();   // scalar per step (CPU)
        public readonly List<bool> Dones = new();   // terminal flags

        public void AddStep(Tensor logProb, double reward, bool done)
        {
            // Own a copy of the log-prob (graph tensor) to avoid accidental reuse
            LogProbs.Add(logProb.clone());
            Rewards.Add(reward);
            Dones.Add(done);
        }

        public void Clear()
        {
            foreach (var t in LogProbs) t.Dispose();
            LogProbs.Clear();
            Rewards.Clear();
            Dones.Clear();
        }
    }

    /// <summary>
    /// REINFORCE trainer for TorchSharp 0.105.1.
    /// - Single backward per episode.
    /// - Averages per-step loss to avoid length bias.
    /// - Running baseline EMA to reduce variance (no per-episode standardization).
    /// </summary>
    public sealed class ReinforceTrainer
    {
        private readonly Device _device;
        private readonly double _gamma;
        private readonly torch.optim.Optimizer _optimizer;

        // Running baseline (EMA of episode mean returns)
        private double _baselineMean = 0.0;
        private readonly double _baselineBeta; // e.g., 0.98 = heavy smoothing

        public ReinforceTrainer(Sequential policy, Device device, double lr = 1e-3, double gamma = 0.99, double baselineBeta = 0.98)
        {
            _device = device ?? throw new ArgumentNullException(nameof(device));
            _gamma = gamma;
            _baselineBeta = Math.Clamp(baselineBeta, 0.0, 0.999);
            _optimizer = torch.optim.Adam(policy.parameters(), lr: lr);
        }

        /// <summary>
        /// Train Side A's policy against any opponent controller (Random/Fixed/Self/Eval).
        /// Only Side A contributes log-probs and gets updated.
        /// createEnv must produce a fresh BattleContext and Sides per episode.
        /// </summary>
        public async Task<double> TrainOneBatchVsOpponent(
            Func<TrainingPolicyController> createLearnerCtrlA,
            Func<IController> createOpponentCtrlB,
            Func<(BattleContext ctx, Side sideA, Side sideB)> createEnv,
            int episodes)
        {
            double avgLoss = 0.0;

            for (int ep = 0; ep < episodes; ep++)
            {
                var bufferA = new EpisodeBuffer();

                var (ctx, baseA, baseB) = createEnv();
                var ctrlA = createLearnerCtrlA();
                var oppB = createOpponentCtrlB();

                // Inject controllers for this episode
                var sideA = new Side(baseA.Name, baseA.Active, ctrlA);
                var sideB = new Side(baseB.Name, baseB.Active, oppB);
                ctx = new BattleContext(sideA, sideB, new DeterministicRng(seed: 5000 + ep));

                // Reward tracker from A's perspective
                var rtA = new RewardTracker(sideA.Active.CurrentHP, sideB.Active.CurrentHP);

                var engine = new TurnEngine();

                while (true)
                {
                    bool over = await engine.ExecuteTurnAsync(ctx);

                    if (ctrlA.LastLogProb is not null)
                    {
                        // Per-turn reward (you may have shaping added to context; consume here if you added it)
                        double rA = rtA.PerTurnReward(
                            sideA.Active.CurrentHP, sideA.Active.MaxHP,
                            sideB.Active.CurrentHP, sideB.Active.MaxHP);

                        // If you use shaping, do:
                        var (shapeA, _) = ctx.ConsumeShaping();
                        rA += shapeA;

                        bufferA.AddStep(ctrlA.LastLogProb, rA, over);
                    }

                    ctx.Log.PrintAndClear();

                    if (over)
                    {
                        bool aWon = sideB.IsFainted && !sideA.IsFainted;

                        double rTA = RewardTracker.TerminalReward(
                            youWon: aWon,
                            finalSelfHP: sideA.Active.CurrentHP, maxSelfHP: sideA.Active.MaxHP,
                            finalOppHP: sideB.Active.CurrentHP, maxOppHP: sideB.Active.MaxHP);

                        if (bufferA.Rewards.Count > 0)
                            bufferA.Rewards[^1] += rTA;

                        break;
                    }
                }

                // Single backward per episode
                _optimizer.zero_grad();
                var lossA = BuildReinforceLoss(bufferA);
                var totalLoss = lossA ?? torch.zeros(new long[] { 1 }, device: _device, dtype: ScalarType.Float32);

                var lossScalar = totalLoss.item<float>();
                totalLoss.backward();
                _optimizer.step();

                avgLoss += lossScalar;

                lossA?.Dispose();
                totalLoss.Dispose();
                bufferA.Clear();
            }

            return avgLoss / Math.Max(1, episodes);
        }

        /// <summary>
        /// Train when both sides use TrainingPolicyController (e.g., self-play or dual training).
        /// Aggregates both agents’ losses and applies one optimizer step per episode.
        /// If your setup shares a single policy across both controllers, this trains that shared policy;
        /// if they use distinct policies, create two trainers instead and call TrainOneBatchVsOpponent for each.
        /// </summary>
        public async Task<double> TrainOneBatchAsync(
            Func<TrainingPolicyController> createControllerA,
            Func<TrainingPolicyController> createControllerB,
            Func<(BattleContext ctx, Side sideA, Side sideB)> createEnv,
            int episodes)
        {
            double avgLoss = 0.0;

            for (int ep = 0; ep < episodes; ep++)
            {
                var bufferA = new EpisodeBuffer();
                var bufferB = new EpisodeBuffer();

                var (ctx, baseA, baseB) = createEnv();
                var ctrlA = createControllerA();
                var ctrlB = createControllerB();

                var sideA = new Side(baseA.Name, baseA.Active, ctrlA);
                var sideB = new Side(baseB.Name, baseB.Active, ctrlB);
                ctx = new BattleContext(sideA, sideB, new DeterministicRng(seed: 6000 + ep));

                var rtA = new RewardTracker(sideA.Active.CurrentHP, sideB.Active.CurrentHP);
                var rtB = new RewardTracker(sideB.Active.CurrentHP, sideA.Active.CurrentHP);

                var engine = new TurnEngine();

                while (true)
                {
                    bool over = await engine.ExecuteTurnAsync(ctx);

                    if (ctrlA.LastLogProb is not null)
                    {
                        double rA = rtA.PerTurnReward(
                            sideA.Active.CurrentHP, sideA.Active.MaxHP,
                            sideB.Active.CurrentHP, sideB.Active.MaxHP);

                        // If shaping is used:
                        var (shapeA, shapeB) = ctx.ConsumeShaping();
                        rA += shapeA;

                        bufferA.AddStep(ctrlA.LastLogProb, rA, over);
                    }

                    if (ctrlB.LastLogProb is not null)
                    {
                        double rB = rtB.PerTurnReward(
                            sideB.Active.CurrentHP, sideB.Active.MaxHP,
                            sideA.Active.CurrentHP, sideA.Active.MaxHP);

                        // If shaping is used:
                        var (shapeA, shapeB) = ctx.ConsumeShaping();
                        rB += shapeB;

                        bufferB.AddStep(ctrlB.LastLogProb, rB, over);
                    }

                    ctx.Log.PrintAndClear();

                    if (over)
                    {
                        bool aWon = sideB.IsFainted && !sideA.IsFainted;
                        bool bWon = sideA.IsFainted && !sideB.IsFainted;

                        double rTA = RewardTracker.TerminalReward(
                            youWon: aWon,
                            finalSelfHP: sideA.Active.CurrentHP, maxSelfHP: sideA.Active.MaxHP,
                            finalOppHP: sideB.Active.CurrentHP, maxOppHP: sideB.Active.MaxHP);

                        double rTB = RewardTracker.TerminalReward(
                            youWon: bWon,
                            finalSelfHP: sideB.Active.CurrentHP, maxSelfHP: sideB.Active.MaxHP,
                            finalOppHP: sideA.Active.CurrentHP, maxOppHP: sideA.Active.MaxHP);

                        if (bufferA.Rewards.Count > 0) bufferA.Rewards[^1] += rTA;
                        if (bufferB.Rewards.Count > 0) bufferB.Rewards[^1] += rTB;

                        break;
                    }
                }

                // Aggregate both sides’ losses into a single scalar; single backward/step
                _optimizer.zero_grad();

                var lossA = BuildReinforceLoss(bufferA);
                var lossB = BuildReinforceLoss(bufferB);

                Tensor totalLoss;
                if (lossA is null && lossB is null)
                    totalLoss = torch.zeros(new long[] { 1 }, device: _device, dtype: ScalarType.Float32);
                else if (lossA is null)
                    totalLoss = lossB!;
                else if (lossB is null)
                    totalLoss = lossA!;
                else
                    totalLoss = lossA + lossB; // out-of-place addition

                var lossScalar = totalLoss.item<float>();
                totalLoss.backward();
                _optimizer.step();

                avgLoss += lossScalar;

                lossA?.Dispose();
                lossB?.Dispose();
                totalLoss.Dispose();
                bufferA.Clear();
                bufferB.Clear();
            }

            return avgLoss / Math.Max(1, episodes);
        }

        /// <summary>
        /// Build REINFORCE loss for one episode: mean_t [-logpi_t * (Gt - baseline)].
        /// - Uses discounted returns Gt with gamma.
        /// - Updates running baseline with episode mean return (EMA).
        /// - Averages per-step losses (no length bias).
        /// </summary>
        private Tensor? BuildReinforceLoss(EpisodeBuffer buffer)
        {
            int T = buffer.LogProbs.Count;
            if (T == 0) return null;

            // 1) Discounted returns (CPU)
            var returns = new double[T];
            double G = 0.0;
            for (int t = T - 1; t >= 0; t--)
            {
                G = buffer.Rewards[t] + _gamma * G;
                returns[t] = G;
                if (buffer.Dones[t]) G = 0.0; // for multi-episode streams; harmless here
            }

            // 2) Update running baseline (EMA) using episode mean return
            double epMean = 0.0;
            for (int i = 0; i < T; i++) epMean += returns[i];
            epMean /= T;
            _baselineMean = _baselineBeta * _baselineMean + (1.0 - _baselineBeta) * epMean;

            // 3) Per-step policy losses
            var lossTerms = new List<Tensor>(T);
            for (int t = 0; t < T; t++)
            {
                var lp = buffer.LogProbs[t]; // [1], on model device
                float adv = (float)(returns[t] - _baselineMean);
                var advTensor = torch.tensor(new float[] { adv }, dtype: ScalarType.Float32, device: lp.device);

                var loss_t = -(lp * advTensor); // [1]
                lossTerms.Add(loss_t);
            }

            // 4) Average over steps (remove episode length bias)
            var stacked = torch.stack(lossTerms.ToArray()); // [T,1]
            var total = stacked.mean();                   // scalar

            // Dispose intermediates
            stacked.Dispose();
            foreach (var lt in lossTerms) lt.Dispose();

            return total; // caller will backward and dispose
        }
    }
}