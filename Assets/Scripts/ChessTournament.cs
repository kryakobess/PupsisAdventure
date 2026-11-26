using System;
using System.Collections.Generic;
using MinimalChess;

namespace PupsGame
{
    internal sealed class ChessTournament
    {
        internal enum Result { Playing, Won, Lost, Stalemate, Repetition, FiftyMove, InsufficientMaterial }

        private static readonly (string Name, int Depth, double MistakeChance)[] Opponents =
        {
            ("Арбенина", 1, .72),
            ("Nyota", 1, .44),
            ("Муми-папа", 2, .24)
        };

        private readonly Dictionary<ulong, int> positions = new();
        private int playedPlies;
        private int halfMoves;

        internal static int MatchCount => Opponents.Length;
        internal int Match { get; private set; }
        internal int Wins => Match + (Outcome == Result.Won ? 1 : 0);
        internal string OpponentName => Opponents[Match].Name;
        internal Board Position { get; private set; }
        internal LegalMoves Moves { get; private set; }
        internal Move? LastMove { get; private set; }
        internal Result Outcome { get; private set; }
        internal bool InCheck { get; private set; }
        internal bool PlayerTurn => Outcome == Result.Playing && Position.SideToMove == Color.White;
        internal bool Finished => Outcome == Result.Won && Match == MatchCount - 1;
        internal int MoveNumber => playedPlies / 2 + 1;

        internal ChessTournament() => ResetBoard();

        internal bool Retry()
        {
            if (Outcome == Result.Playing || Outcome == Result.Won)
                return false;

            ResetBoard();
            return true;
        }

        internal bool NextMatch()
        {
            if (Outcome != Result.Won || Finished)
                return false;

            Match++;
            ResetBoard();
            return true;
        }

        internal bool SkipWithWin()
        {
            if (Outcome != Result.Playing)
                return false;

            Outcome = Result.Won;
            return true;
        }

        internal bool TryPlay(Move move)
        {
            if (Outcome != Result.Playing || !Moves.Contains(move))
                return false;

            bool pawn = (Position[move.FromSquare] & Piece.TypeMask) == Piece.Pawn;
            halfMoves = pawn || Position[move.ToSquare] != Piece.None ? 0 : halfMoves + 1;
            Position.Play(move);
            playedPlies++;
            LastMove = move;
            RefreshPosition(pawn && Math.Abs(move.ToSquare - move.FromSquare) == 16
                ? (move.ToSquare + move.FromSquare) / 2 : -1);
            return true;
        }

        internal bool PlayBot(Random random)
        {
            if (Outcome != Result.Playing || PlayerTurn)
                return false;

            var opponent = Opponents[Match];
            Move move = Moves[random.Next(Moves.Count)];
            if (Moves.Count > 1 && random.NextDouble() >= opponent.MistakeChance)
            {
                var search = new IterativeSearch(Position, maxNodes: 2000);
                for (int depth = 0; depth < opponent.Depth; depth++)
                {
                    search.SearchDeeper();
                    if (search.Aborted)
                        break;
                    if (search.PrincipalVariation.Length > 0 && Moves.Contains(search.PrincipalVariation[0]))
                        move = search.PrincipalVariation[0];
                    if (search.GameOver)
                        break;
                }
            }
            return TryPlay(move);
        }

        private void ResetBoard()
        {
            positions.Clear();
            playedPlies = 0;
            halfMoves = 0;
            LastMove = null;
            Position = new Board(Board.STARTING_POS_FEN);
            RefreshPosition(-1);
        }

        private void RefreshPosition(int enPassant)
        {
            Moves = new LegalMoves(Position);
            InCheck = Position.IsChecked(Position.SideToMove);
            ulong key = Position.ZobristHash;
            if (enPassant >= 0 && !Moves.Exists(move => move.ToSquare == enPassant &&
                (Position[move.FromSquare] & Piece.TypeMask) == Piece.Pawn))
            {
                key ^= Zobrist.EnPassant(enPassant);
            }

            positions.TryGetValue(key, out int previousVisits);
            positions[key] = previousVisits + 1;
            if (Moves.Count == 0)
                Outcome = !InCheck ? Result.Stalemate : Position.SideToMove == Color.White ? Result.Lost : Result.Won;
            else if (previousVisits >= 2)
                Outcome = Result.Repetition;
            else if (halfMoves >= 100)
                Outcome = Result.FiftyMove;
            else
                Outcome = HasMatingMaterial() ? Result.Playing : Result.InsufficientMaterial;
        }

        private bool HasMatingMaterial()
        {
            int bishops = 0;
            int knights = 0;
            int bishopColors = 0;
            for (int square = 0; square < 64; square++)
            {
                switch (Position[square] & Piece.TypeMask)
                {
                    case Piece.Pawn:
                    case Piece.Queen:
                    case Piece.Rook:
                        return true;
                    case Piece.Knight:
                        knights++;
                        break;
                    case Piece.Bishop:
                        bishops++;
                        bishopColors |= 1 << ((square % 8 + square / 8) % 2);
                        break;
                }
            }
            return knights > 1 || (knights == 1 && bishops > 0) || bishopColors == 3;
        }
    }
}
