using System;
using System.Threading;
using System.Threading.Tasks;
using TorchSharp;
using TorchSharp.Modules;
using static TorchSharp.torch;
using PokemonBDSP.Domain.Battle.Controllers;
using PokemonBDSP.Domain.Battle;

namespace BattleAiTraining.Controller
{
    public sealed class TrainingPolicyController : IController
    {
        private readonly Sequential _net;
        private readonly Device _device;
        private readonly Random _rng;
        // Forward lock ensures no concurrent forward graph creation on shared net
        private readonly object _forwardLock = new();
        // Exposed step info
        public Tensor? LastState { get; private set; }   // [1,42]
        public Tensor? LastMaskAdd { get; private set; }   // [1,4]
        public Tensor? LastLogProb { get; private set; }   // [1]
        public int LastAction { get; private set; }
        public TrainingPolicyController(Sequential net, Device device, int? seed = null)
        {
            _net = net ?? throw new ArgumentNullException(nameof(net));
            _device = device ?? throw new ArgumentNullException(nameof(device));
            _rng = seed.HasValue ? new Random(seed.Value) : new Random();
        }
        public Task<ActionChoice> ChooseActionAsync(BattleContext ctx, Side side, CancellationToken ct = default)
        {
            var self = side.Active;
            var opp = ctx.OpponentOf(side).Active;
            // Encode outside lock (no grad)
            var (state, maskAdd) = FeatureEncoder.EncodeState(self, opp, _device);
            Tensor logits;
            Tensor maskedLogits;
            Tensor probs;
            int action;
            lock (_forwardLock)
            {
                logits = _net.forward(state);            // [1,4], requires grad
                maskedLogits = logits + maskAdd;         // out-of-place masking
                probs = maskedLogits.softmax(1);         // [1,4]
                action = Sample(probs);
            }
            // Compute log-prob via gather (no in-place)
            var logProbs = maskedLogits.log_softmax(1);      // [1,4]
            var actionIdx = torch.tensor(new long[] { action }, dtype: ScalarType.Int64, device: _device).reshape(1, 1);
            var lpChosen = logProbs.gather(1, actionIdx);    // [1,1]
            var lp = lpChosen.squeeze(1);                    // [1]
            // Store step tensors
            LastState?.Dispose();
            LastMaskAdd?.Dispose();
            LastLogProb?.Dispose();
            LastState = state;
            LastMaskAdd = maskAdd;
            LastLogProb = lp;
            LastAction = action;
            ctx.Info($"{side.Name} (TrainNN) selects: {self.Moves[action].Name}");
            return Task.FromResult(new ActionChoice(action, 0));
        }
        private int Sample(Tensor probs)
        {
            var p = probs.data<float>().ToArray();
            float u = (float)_rng.NextDouble();
            float c = 0f;
            for (int i = 0; i < 4; i++)
            {
                c += p[i];
                if (u <= c) return i;
            }
            return 3;
        }
    }
}
