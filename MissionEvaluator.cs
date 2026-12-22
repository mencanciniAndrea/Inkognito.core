using System;
using System.Collections.Generic;
using System.Linq;

namespace Inkognito.Core
{
    /// <summary>Confronta i piani rispetto agli obiettivi noti al giocatore corrente.</summary>
    internal sealed class MissionEvaluator
    {
        private const double CostTolerance = 1e-7;
        private readonly GameState game;
        private readonly Player me;

        public MissionEvaluator(GameState game)
        {
            this.game = game;
            me = game.CurrentPlayer;
        }

        public IReadOnlyList<Plan> BestPlans(IReadOnlyList<Plan> plans)
        {
            var mission = me.MissionToComplete;
            if (plans.Count < 2 || mission == null || me.Identity == Identity.A) return plans;

            // Come in Mission.IsCompleted, basta soddisfare una delle condizioni.
            // A parità di costo lasciamo decidere alla strategia investigativa.
            var scored = plans.Select(plan => (plan, cost: Remaining(mission, plan.ResultingBoard))).ToList();
            double minimum = scored.Min(item => item.cost);
            if (double.IsInfinity(minimum)) return plans;

            var best = scored.Where(item => item.cost <= minimum + CostTolerance).Select(item => item.plan);
            if (minimum == 0)
                return new[] { best.OrderBy(plan => plan.Moves.Count).First() };
            return best.ToList();
        }

        private double Remaining(Mission mission, Board board)
        {
            double best = double.PositiveInfinity;
            foreach (var condition in mission.CompleteConditions)
            {
                var pawn = condition.Pawn;
                var movement = pawn.Color == me.Color ? PawnMovement.Own :
                    pawn.Color == PlayerColor.Black ? PawnMovement.Ambassador : PawnMovement.Other;

                // Una singola pedina altrui richiede di conoscerne il travestimento.
                if (movement == PawnMovement.Other &&
                    me.Memory?.GetPlayerKnowledge(pawn.Color)?.AssuredDisguise != pawn.Disguise)
                    continue;

                int? target = condition.FixedCellId;
                if (condition.TargetIdentity is Identity id)
                    target = KnownTarget(board, id);
                if (target == null) continue;

                int from = Position(board, pawn.Color, pawn.Disguise);
                best = Math.Min(best, game.TravelTimes.ExpectedTurns(from, target.Value, movement));
            }
            return best;
        }

        private int? KnownTarget(Board board, Identity id)
        {
            if (id == Identity.A) return board.AmbassadorPawn.Position.Id;
            if (id == me.Identity) return Position(board, me.Color, me.Disguise);
            if (me.Memory == null) return null;
            foreach (var player in game.Players)
            {
                if (player == null || player == me) continue;
                var (identity, disguise, _) = me.Memory.GetKnownPlayerDetails(player.Color);
                if (identity == id && disguise != Disguise.DON_T_KNOW)
                    return Position(board, player.Color, disguise);
            }
            return null;
        }

        // I piani contengono cloni, quindi il riferimento originale non identifica la pedina.
        private static int Position(Board board, PlayerColor color, Disguise disguise) =>
            board.Pawns.First(p => p.Color == color && p.Disguise == disguise).Position.Id;
    }
}
