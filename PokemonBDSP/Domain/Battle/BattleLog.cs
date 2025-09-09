namespace PokemonBDSP.Domain.Battle
{
    public sealed class BattleLog
    {
        private readonly List<string> _lines = new();
        public void Add(string line) => _lines.Add(line);
        public IEnumerable<string> Lines => _lines;
        public void PrintAndClear()
        {
            foreach (var l in _lines) Console.WriteLine(l);
            _lines.Clear();
            Console.WriteLine("======================");
        }
    }
}
