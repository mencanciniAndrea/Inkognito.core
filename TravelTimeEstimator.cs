using System;
using System.Collections.Generic;
using System.Linq;

namespace Inkognito.Core
{
    public enum PawnMovement { Own, Other, Ambassador }

    /// <summary>Turni del giocatore attivo su grafo libero, senza interventi di altri giocatori.</summary>
    public sealed class TravelTimeEstimator
    {
        private readonly Cell[] cells;
        private readonly Dictionary<int, int> index;
        private readonly Ruleset rules;
        private readonly Dictionary<PawnMovement, int[][][]> transitions = new();
        private readonly Dictionary<(PawnMovement, int), double[]> distances = new();

        public TravelTimeEstimator(Board board, Ruleset rules)
        {
            this.rules = rules;
            cells = board.CellsById.Values.ToArray();
            index = Enumerable.Range(0, cells.Length).ToDictionary(i => cells[i].Id);
        }

        public double ExpectedTurns(int fromId, int toId, PawnMovement movement)
        {
            int from = index[fromId], target = index[toId];
            if (from == target) return 0;
            if (movement == PawnMovement.Other && rules == Ruleset.RULESET_1988)
                return double.PositiveInfinity;

            // Una colonna della matrice per volta, condivisa da tutti i piani della partita.
            if (!distances.TryGetValue((movement, target), out var column))
            {
                if (!transitions.TryGetValue(movement, out var moves))
                    transitions[movement] = moves = BuildTransitions(movement);
                distances[(movement, target)] = column = Solve(target, moves);
            }
            return column[from];
        }

        private int[][][] BuildTransitions(PawnMovement movement)
        {
            // Le palline uguali restano distinte: ogni terna ha lo stesso peso.
            var pool = ProphecyPhantom.GetAvailableMoves(rules);
            var draws = new List<MoveType[]>();
            for (int i = 0; i < pool.Count; i++)
            for (int j = i + 1; j < pool.Count; j++)
            for (int k = j + 1; k < pool.Count; k++)
                draws.Add(new[] { pool[i], pool[j], pool[k] });

            return cells.Select(cell => draws.Select(draw =>
            {
                var destinations = new HashSet<int>();
                Explore(cell, movement, draw, destinations);
                return destinations.ToArray();
            }).ToArray()).ToArray();
        }

        private void Explore(Cell cell, PawnMovement movement, MoveType[] draw, HashSet<int> destinations)
        {
            // Ci si può fermare dopo qualsiasi prefisso, anche senza muovere.
            destinations.Add(index[cell.Id]);
            for (int i = 0; i < draw.Length; i++)
            {
                var move = draw[i];
                if (move == MoveType.None) continue;
                draw[i] = MoveType.None;
                foreach (var edge in cell.Edges)
                    if (CanTravel(movement, move, edge.Type))
                        Explore(edge.Travel(cell), movement, draw, destinations);
                draw[i] = move;
            }
        }

        private static bool CanTravel(PawnMovement movement, MoveType move, EdgeType edge) =>
            movement switch
            {
                PawnMovement.Other => move == MoveType.AnotherPlayerPawn,
                PawnMovement.Ambassador => move == MoveType.Ambassador,
                PawnMovement.Own => move == MoveType.LandOrWater ||
                    (move == MoveType.Land && edge == EdgeType.LAND) ||
                    (move == MoveType.Water && edge == EdgeType.WATER),
                _ => throw new ArgumentOutOfRangeException(nameof(movement))
            };

        private double[] Solve(int target, int[][][] moves)
        {
            var values = new double[cells.Length];
            // Le componenti scollegate non hanno tempo di arrivo finito.
            var queue = new Queue<int>();
            Array.Fill(values, double.PositiveInfinity);
            values[target] = 0;
            queue.Enqueue(target);
            while (queue.Count > 0)
            {
                int current = queue.Dequeue();
                foreach (var edge in cells[current].Edges)
                {
                    int next = index[edge.Travel(cells[current]).Id];
                    if (!double.IsInfinity(values[next])) continue;
                    values[next] = values[current] + 1;
                    queue.Enqueue(next);
                }
            }

            // Bellman: dopo aver visto l'estrazione scegliamo la destinazione migliore.
            for (int iteration = 0; iteration < 1000; iteration++)
            {
                double delta = 0;
                for (int i = 0; i < cells.Length; i++)
                {
                    if (i == target || double.IsInfinity(values[i])) continue;
                    double sum = 0;
                    foreach (var destinations in moves[i])
                    {
                        double best = values[i];
                        foreach (int next in destinations)
                            best = Math.Min(best, values[next]);
                        sum += best;
                    }
                    double updated = 1 + sum / moves[i].Length;
                    delta = Math.Max(delta, Math.Abs(updated - values[i]));
                    values[i] = updated;
                }
                if (delta < 1e-9) return values;
            }
            throw new InvalidOperationException("La stima dei turni non converge.");
        }
    }
}
