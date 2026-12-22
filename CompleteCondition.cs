namespace Inkognito.Core
{
    public class CompleteCondition
    {
        public Pawn Pawn { get; }
        public TargetPosition TargetPosition { get; }

        public CompleteCondition(Pawn p, TargetPosition t)
        {
            Pawn = p;
            TargetPosition = t;
        }

        internal Identity? TargetIdentity => TargetPosition switch
        {
            TargetPosition.A_POSITION => Identity.A,
            TargetPosition.F_POSITION => Identity.F,
            TargetPosition.B_POSITION => Identity.B,
            TargetPosition.X_POSITION => Identity.X,
            TargetPosition.Z_POSITION => Identity.Z,
            _ => null
        };

        internal int? FixedCellId => TargetPosition switch
        {
            TargetPosition.EMBASSY => 33,
            TargetPosition.POSITION_1 => 5,
            TargetPosition.POSITION_2 => 23,
            TargetPosition.POSITION_3 => 38,
            TargetPosition.POSITION_4 => 56,
            TargetPosition.POSITION_5 => 17,
            TargetPosition.POSITION_6 => 4,
            TargetPosition.POSITION_7 => 41,
            TargetPosition.POSITION_8 => 45,
            _ => null
        };

        public bool IsVerified(GameState game)
        {
            int? target = FixedCellId;
            if (TargetIdentity is Identity id)
                target = game.GetPawnOf(id)?.Position.Id;
            return Pawn.Position.Id == target;
        }
    }
}
