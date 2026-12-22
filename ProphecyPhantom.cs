using System;
using System.Collections.Generic;
using System.Linq;

namespace Inkognito.Core
{
    public sealed class ProphecyPhantom
    {
        private readonly Random random;
        internal Ruleset Reference { get; }

        public ProphecyPhantom(Random random)
            : this(random, Ruleset.RULESET_1988)
        {
        }

        public ProphecyPhantom(Random random, Ruleset r)
        {
            this.random = random ?? throw new ArgumentNullException(nameof(random));
            Reference = r;
        }

        /// <summary>Estrae tre voci senza reinserimento; a ogni chiamata riparte dalle dieci voci.</summary>
        public List<MoveIndication> DrawMoves()
        {
            var remaining = GetAvailableMoves(Reference);
            var moves = new MoveIndication[3];
            for (int i = 0; i < moves.Length; i++)
            {
                int index = random.Next(remaining.Count);
                moves[i] = new (remaining[index]);
                remaining.RemoveAt(index);
            }

            return moves.ToList();
        }

        internal static List<MoveType> GetAvailableMoves(Ruleset reference)
        {
            switch (reference)
            {
                case Ruleset.RULESET_1988:
                    return new List<MoveType>
                    {
                        MoveType.None, MoveType.None, MoveType.None,
                        MoveType.Land, MoveType.Land,
                        MoveType.Water, MoveType.Water,
                        MoveType.LandOrWater,
                        MoveType.Ambassador, MoveType.Ambassador
                    };
                case Ruleset.RULESET_2022:
                    // Finalmente ho trovato: sono 2 di ogni tipo!
                    return  new List<MoveType>
                    {
                        MoveType.Land, MoveType.Land, 
                        MoveType.Water, MoveType.Water,
                        MoveType.LandOrWater, MoveType.LandOrWater,
                        MoveType.AnotherPlayerPawn, MoveType.AnotherPlayerPawn,
                        MoveType.Ambassador, MoveType.Ambassador
                    };
                default:
                    throw new ArgumentException("Ruleset non supportato!");
            }
        }
    }
}
