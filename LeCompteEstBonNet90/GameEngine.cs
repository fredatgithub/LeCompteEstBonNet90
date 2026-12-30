namespace LeCompteEstBonNet90;

internal sealed record NumberTile(int Id, long Value);

internal sealed record ComputerSolution(long Value, string Expression)
{
    public long DistanceTo(int target) => Math.Abs(Value - target);
}

internal static class GameEngine
{
    private static readonly int[] NumberPool =
    [
        1, 1, 2, 2, 3, 3, 4, 4, 5, 5,
        6, 6, 7, 7, 8, 8, 9, 9, 10, 10,
        25, 50, 75, 100
    ];

    public static (int Target, List<NumberTile> Tiles) CreateRound()
    {
        var shuffledNumbers = NumberPool.ToArray();
        for (var index = shuffledNumbers.Length - 1; index > 0; index--)
        {
            var otherIndex = Random.Shared.Next(index + 1);
            (shuffledNumbers[index], shuffledNumbers[otherIndex]) =
                (shuffledNumbers[otherIndex], shuffledNumbers[index]);
        }

        var numbers = shuffledNumbers.Take(6).ToArray();
        var tiles = numbers.Select((value, index) => new NumberTile(index, value)).ToList();
        return (Random.Shared.Next(101, 1000), tiles);
    }

    public static ComputerSolution FindBestSolution(int target, IReadOnlyCollection<NumberTile> tiles)
    {
        var search = new SolutionSearch(target);
        var values = tiles.Select(tile => new SolverValue(tile.Value, tile.Value.ToString())).ToList();
        search.Visit(values);
        return search.BestSolution;
    }

    public static bool TryCalculate(long left, long right, string operation, out long result)
    {
        result = 0;

        try
        {
            switch (operation)
            {
                case "+":
                    result = checked(left + right);
                    break;
                case "-":
                    if (left <= right)
                    {
                        return false;
                    }

                    result = left - right;
                    break;
                case "*":
                    result = checked(left * right);
                    break;
                case "/":
                    if (right == 0 || left % right != 0)
                    {
                        return false;
                    }

                    result = left / right;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(operation), operation, "Opération inconnue.");
            }
        }
        catch (OverflowException)
        {
            return false;
        }

        return result > 0;
    }

    private sealed record SolverValue(long Value, string Expression);

    private sealed class SolutionSearch(int target)
    {
        private readonly HashSet<string> _visitedStates = [];
        private long _bestDistance = long.MaxValue;

        public ComputerSolution BestSolution { get; private set; } = new(0, string.Empty);

        public void Visit(List<SolverValue> values)
        {
            foreach (var value in values)
            {
                var distance = Math.Abs(value.Value - target);
                if (distance < _bestDistance)
                {
                    _bestDistance = distance;
                    BestSolution = new ComputerSolution(value.Value, value.Expression);
                }
            }

            if (_bestDistance == 0 || values.Count < 2 || !_visitedStates.Add(CreateStateKey(values)))
            {
                return;
            }

            for (var leftIndex = 0; leftIndex < values.Count - 1; leftIndex++)
            {
                for (var rightIndex = leftIndex + 1; rightIndex < values.Count; rightIndex++)
                {
                    var left = values[leftIndex];
                    var right = values[rightIndex];
                    var candidates = new Dictionary<long, string>();

                    AddCandidate(candidates, left.Value, right.Value, left.Expression, right.Expression, "+");
                    AddCandidate(candidates, left.Value, right.Value, left.Expression, right.Expression, "*");
                    AddCandidate(candidates, left.Value, right.Value, left.Expression, right.Expression, "-");
                    AddCandidate(candidates, right.Value, left.Value, right.Expression, left.Expression, "-");
                    AddCandidate(candidates, left.Value, right.Value, left.Expression, right.Expression, "/");
                    AddCandidate(candidates, right.Value, left.Value, right.Expression, left.Expression, "/");

                    foreach (var candidate in candidates
                                 .OrderBy(pair => Math.Abs(pair.Key - target)))
                    {
                        var next = new List<SolverValue>(values);
                        next.RemoveAt(rightIndex);
                        next.RemoveAt(leftIndex);
                        next.Add(new SolverValue(candidate.Key, candidate.Value));
                        Visit(next);

                        if (_bestDistance == 0)
                        {
                            return;
                        }
                    }
                }
            }
        }

        private static string CreateStateKey(IEnumerable<SolverValue> values) =>
            string.Join(",", values.Select(value => value.Value).Order());

        private static void AddCandidate(
            IDictionary<long, string> candidates,
            long left,
            long right,
            string leftExpression,
            string rightExpression,
            string operation)
        {
            if (TryCalculate(left, right, operation, out var result))
            {
                candidates.TryAdd(result, $"({leftExpression} {operation} {rightExpression})");
            }
        }
    }
}
