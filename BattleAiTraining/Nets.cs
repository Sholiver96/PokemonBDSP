using TorchSharp.Modules;
using static TorchSharp.torch;

namespace BattleAiTraining
{
    public static class Nets
    {
        public static Sequential CreatePolicyNet(int inputDim = 100, int hidden = 64)
        {
            return nn.Sequential(
                ("fc1", nn.Linear(inputDim, hidden)),
                ("relu1", nn.ReLU()),
                ("fc2", nn.Linear(hidden, hidden)),
                ("relu2", nn.ReLU()),
                ("out", nn.Linear(hidden, 4))
            );
        }
    }
}
