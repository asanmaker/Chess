using System;
using System.Collections.Generic;
using System.Linq;

namespace ChessGame
{
    public enum PlayStyle
    {
        Beginner,       // Новичок — случайные ходы, слабая защита
        Casual,         // Любитель — жадный до взятий, глубина 1
        Intermediate,   // Классический — минимакс глубина 2
        Advanced,       // Мастер — минимакс глубина 3 с позиционной оценкой
        Grandmaster     // Гроссмейстер — альфа-бета глубина 4
    }

    public static class StyleInfo
    {
        public static string GetName(PlayStyle s) => s switch
        {
            PlayStyle.Beginner => "Новичок",
            PlayStyle.Casual => "Любитель",
            PlayStyle.Intermediate => "Классический",
            PlayStyle.Advanced => "Мастер",
            PlayStyle.Grandmaster => "Гроссмейстер",
            _ => s.ToString()
        };

        public static string GetDescription(PlayStyle s) => s switch
        {
            PlayStyle.Beginner => "Слабая игра, часто ходит случайно. Идеально для первых шагов.",
            PlayStyle.Casual => "Бьёт всё, что «висит», но не считает далеко вперёд.",
            PlayStyle.Intermediate => "Классический стиль: смотрит на 2 хода вперёд.",
            PlayStyle.Advanced => "Позиционная оценка фигур и полей, глубина 3.",
            PlayStyle.Grandmaster => "Альфа-бета отсечения, глубина 4. Сильнейший уровень.",
            _ => ""
        };
    }

    public class ChessAI
    {
        private static readonly int[] PieceValues = { 100, 320, 330, 500, 900, 20000 };

        // Позиционные таблицы (для белых; для чёрных зеркалим)
        private static readonly int[,] PawnTable =
        {
            { 0,  0,  0,  0,  0,  0,  0,  0},
            {50, 50, 50, 50, 50, 50, 50, 50},
            {10, 10, 20, 30, 30, 20, 10, 10},
            { 5,  5, 10, 25, 25, 10,  5,  5},
            { 0,  0,  0, 20, 20,  0,  0,  0},
            { 5, -5,-10,  0,  0,-10, -5,  5},
            { 5, 10, 10,-20,-20, 10, 10,  5},
            { 0,  0,  0,  0,  0,  0,  0,  0}
        };

        private static readonly int[,] KnightTable =
        {
            {-50,-40,-30,-30,-30,-30,-40,-50},
            {-40,-20,  0,  0,  0,  0,-20,-40},
            {-30,  0, 10, 15, 15, 10,  0,-30},
            {-30,  5, 15, 20, 20, 15,  5,-30},
            {-30,  0, 15, 20, 20, 15,  0,-30},
            {-30,  5, 10, 15, 15, 10,  5,-30},
            {-40,-20,  0,  5,  5,  0,-20,-40},
            {-50,-40,-30,-30,-30,-30,-40,-50}
        };

        private static readonly int[,] BishopTable =
        {
            {-20,-10,-10,-10,-10,-10,-10,-20},
            {-10,  0,  0,  0,  0,  0,  0,-10},
            {-10,  0,  5, 10, 10,  5,  0,-10},
            {-10,  5,  5, 10, 10,  5,  5,-10},
            {-10,  0, 10, 10, 10, 10,  0,-10},
            {-10, 10, 10, 10, 10, 10, 10,-10},
            {-10,  5,  0,  0,  0,  0,  5,-10},
            {-20,-10,-10,-10,-10,-10,-10,-20}
        };

        private static readonly int[,] RookTable =
        {
            {  0,  0,  0,  0,  0,  0,  0,  0},
            {  5, 10, 10, 10, 10, 10, 10,  5},
            { -5,  0,  0,  0,  0,  0,  0, -5},
            { -5,  0,  0,  0,  0,  0,  0, -5},
            { -5,  0,  0,  0,  0,  0,  0, -5},
            { -5,  0,  0,  0,  0,  0,  0, -5},
            { -5,  0,  0,  0,  0,  0,  0, -5},
            {  0,  0,  0,  5,  5,  0,  0,  0}
        };

        private static readonly int[,] QueenTable =
        {
            {-20,-10,-10, -5, -5,-10,-10,-20},
            {-10,  0,  0,  0,  0,  0,  0,-10},
            {-10,  0,  5,  5,  5,  5,  0,-10},
            { -5,  0,  5,  5,  5,  5,  0, -5},
            {  0,  0,  5,  5,  5,  5,  0, -5},
            {-10,  5,  5,  5,  5,  5,  0,-10},
            {-10,  0,  5,  0,  0,  0,  0,-10},
            {-20,-10,-10, -5, -5,-10,-10,-20}
        };

        private static readonly int[,] KingMiddleTable =
        {
            {-30,-40,-40,-50,-50,-40,-40,-30},
            {-30,-40,-40,-50,-50,-40,-40,-30},
            {-30,-40,-40,-50,-50,-40,-40,-30},
            {-30,-40,-40,-50,-50,-40,-40,-30},
            {-20,-30,-30,-40,-40,-30,-30,-20},
            {-10,-20,-20,-20,-20,-20,-20,-10},
            { 20, 20,  0,  0,  0,  0, 20, 20},
            { 20, 30, 10,  0,  0, 10, 30, 20}
        };

        private static int[,] TableFor(PieceType t) => t switch
        {
            PieceType.Pawn => PawnTable,
            PieceType.Knight => KnightTable,
            PieceType.Bishop => BishopTable,
            PieceType.Rook => RookTable,
            PieceType.Queen => QueenTable,
            _ => KingMiddleTable
        };

        private readonly Random _rng = new();

        public Move? GetBestMove(Board board, PlayStyle style)
        {
            var moves = board.GetLegalMoves(board.Turn);
            if (moves.Count == 0) return null;

            switch (style)
            {
                case PlayStyle.Beginner:
                    return GetBeginnerMove(board, moves);
                case PlayStyle.Casual:
                    return GetGreedyMove(board, moves);
                case PlayStyle.Intermediate:
                    return SearchRoot(board, moves, depth: 2, alphaBeta: false);
                case PlayStyle.Advanced:
                    return SearchRoot(board, moves, depth: 3, alphaBeta: true);
                case PlayStyle.Grandmaster:
                    return SearchRoot(board, moves, depth: 4, alphaBeta: true);
                default:
                    return moves[_rng.Next(moves.Count)];
            }
        }

        private Move GetBeginnerMove(Board board, List<Move> moves)
        {
            // 70% — просто случайный, 30% — предпочитать взятия
            if (_rng.NextDouble() < 0.3)
            {
                var captures = moves.Where(m => m.CapturedPiece != null).ToList();
                if (captures.Count > 0)
                    return captures[_rng.Next(captures.Count)];
            }
            return moves[_rng.Next(moves.Count)];
        }

        private Move GetGreedyMove(Board board, List<Move> moves)
        {
            // Максимумmaterial + небольшой штраф за фигуры, попадающие под размен
            Move? best = null;
            int bestScore = int.MinValue;
            foreach (var m in moves)
            {
                int score = 0;
                if (m.CapturedPiece != null)
                    score += PieceValues[(int)m.CapturedPiece.Type];
                // лёгкая оценка: центр
                if (m.To.Row >= 3 && m.To.Row <= 4 && m.To.Col >= 3 && m.To.Col <= 4)
                    score += 20;
                // зевки: если после хода фигура бьётся дешевле — штраф
                score -= EvaluateHanging(board, m) / 2;
                score += _rng.Next(15); // немного случайности
                if (score > bestScore) { bestScore = score; best = m; }
            }
            return best!;
        }

        private int EvaluateHanging(Board board, Move m)
        {
            // Примитивно: проверяем, атакуется ли поле m.To противником
            var moved = board.Cells[m.To.Row, m.To.Col];
            if (moved == null) return 0;
            if (board.IsSquareAttacked(m.To, Board.Opposite(moved.Color)))
                return PieceValues[(int)moved.Type];
            return 0;
        }

        private Move SearchRoot(Board board, List<Move> moves, int depth, bool alphaBeta)
        {
            Move? best = null;
            int bestScore = int.MinValue;
            PieceColor aiColor = board.Turn;

            // Перемешиваем для вариативности при равных оценках
            var shuffled = moves.OrderBy(_ => _rng.Next()).ToList();

            foreach (var m in shuffled)
            {
                if (!ApplyTemp(board, m, out var undo)) continue;
                // Окно альфа-бета на уровне корня не используем (нужна точная оценка каждого хода),
                // отсечения работают внутри Minimax
                int score = Minimax(board, depth - 1, int.MinValue / 2, int.MaxValue / 2, alphaBeta, aiColor);
                UndoTemp(board, undo);

                if (score > bestScore)
                {
                    bestScore = score;
                    best = m;
                }
            }
            return best ?? shuffled[0];
        }

        private int Minimax(Board board, int depth, int alpha, int beta, bool alphaBeta, PieceColor rootColor)
        {
            if (depth == 0 || board.Result != GameResult.None)
                return Evaluate(board, rootColor);

            var moves = board.GetLegalMoves(board.Turn);
            if (moves.Count == 0)
            {
                if (board.IsInCheck(board.Turn))
                    return board.Turn == rootColor ? -100000 - depth : 100000 + depth;
                return 0; // пат
            }

            if (board.Turn == rootColor)
            {
                int maxEval = int.MinValue / 2;
                foreach (var m in moves)
                {
                    if (!ApplyTemp(board, m, out var undo)) continue;
                    int ev = Minimax(board, depth - 1, alpha, beta, alphaBeta, rootColor);
                    UndoTemp(board, undo);
                    maxEval = Math.Max(maxEval, ev);
                    if (alphaBeta)
                    {
                        alpha = Math.Max(alpha, ev);
                        if (beta <= alpha) break;
                    }
                }
                return maxEval;
            }
            else
            {
                int minEval = int.MaxValue / 2;
                foreach (var m in moves)
                {
                    if (!ApplyTemp(board, m, out var undo)) continue;
                    int ev = Minimax(board, depth - 1, alpha, beta, alphaBeta, rootColor);
                    UndoTemp(board, undo);
                    minEval = Math.Min(minEval, ev);
                    if (alphaBeta)
                    {
                        beta = Math.Min(beta, ev);
                        if (beta <= alpha) break;
                    }
                }
                return minEval;
            }
        }

        private int Evaluate(Board board, PieceColor forColor)
        {
            int score = 0;
            for (int r = 0; r < 8; r++)
                for (int c = 0; c < 8; c++)
                {
                    var p = board.Cells[r, c];
                    if (p == null) continue;
                    int val = PieceValues[(int)p.Type];
                    var table = TableFor(p.Type);
                    int posBonus = p.Color == PieceColor.White ? table[r, c] : table[7 - r, c];
                    int total = val + posBonus;
                    score += p.Color == forColor ? total : -total;
                }

            // Бонус за шах
            if (board.IsInCheck(Board.Opposite(forColor))) score += 60;
            return score;
        }

        private struct TempUndo
        {
            public Move M;
            public Piece? AtTo;
            public Piece? AtFrom;
            public Piece? EpCaptured;
            public Position? EpPos;
            public Position? PrevEnPassant;
            public PieceColor PrevTurn;
            public GameResult PrevResult;
        }

        // Быстрое применение/откат без пересчёта списков взяток
        private bool ApplyTemp(Board board, Move m, out TempUndo u)
        {
            u = default;
            var moving = board.Cells[m.From.Row, m.From.Col];
            if (moving == null) return false;

            u.M = m;
            u.AtTo = board.Cells[m.To.Row, m.To.Col];
            u.AtFrom = moving;
            u.PrevEnPassant = board.EnPassantSquare;
            u.PrevTurn = board.Turn;
            u.PrevResult = board.Result;

            board.Cells[m.From.Row, m.From.Col] = null;

            if (m.IsEnPassant)
            {
                int capRow = m.From.Row, capCol = m.To.Col;
                u.EpPos = new Position(capRow, capCol);
                u.EpCaptured = board.Cells[capRow, capCol];
                board.Cells[capRow, capCol] = null;
            }

            Piece placed = moving;
            if (m.Promotion.HasValue)
            {
                placed = new Piece(m.Promotion.Value, moving.Color) { HasMoved = true };
                board.Cells[m.To.Row, m.To.Col] = placed;
            }
            else
            {
                board.Cells[m.To.Row, m.To.Col] = moving;
            }
            moving.HasMoved = true;
            placed.HasMoved = true;

            if (m.IsCastling)
            {
                int row = m.From.Row;
                if (m.To.Col == 6)
                {
                    var rook = board.Cells[row, 7];
                    board.Cells[row, 7] = null;
                    board.Cells[row, 5] = rook;
                    if (rook != null) rook.HasMoved = true;
                }
                else
                {
                    var rook = board.Cells[row, 0];
                    board.Cells[row, 0] = null;
                    board.Cells[row, 3] = rook;
                    if (rook != null) rook.HasMoved = true;
                }
            }

            board.EnPassantSquare = m.EnPassantTarget;
            board.Turn = Board.Opposite(board.Turn);

            // Обновляем результат для листа
            var replies = board.GetLegalMoves(board.Turn);
            if (replies.Count == 0)
            {
                if (board.IsInCheck(board.Turn))
                    board.Result = board.Turn == PieceColor.White ? GameResult.BlackWins : GameResult.WhiteWins;
                else
                    board.Result = GameResult.Draw;
            }
            return true;
        }

        private void UndoTemp(Board board, TempUndo u)
        {
            var m = u.M;
            board.Cells[m.To.Row, m.To.Col] = u.AtTo;
            board.Cells[m.From.Row, m.From.Col] = u.AtFrom;
            u.AtFrom!.HasMoved = false;

            if (m.IsEnPassant && u.EpPos.HasValue)
                board.Cells[u.EpPos.Value.Row, u.EpPos.Value.Col] = u.EpCaptured;
            if (u.EpCaptured != null) u.EpCaptured.HasMoved = true;

            if (m.IsCastling)
            {
                int row = m.From.Row;
                if (m.To.Col == 6)
                {
                    var rook = board.Cells[row, 5];
                    board.Cells[row, 5] = null;
                    board.Cells[row, 7] = rook;
                    if (rook != null) rook.HasMoved = false;
                }
                else
                {
                    var rook = board.Cells[row, 3];
                    board.Cells[row, 3] = null;
                    board.Cells[row, 0] = rook;
                    if (rook != null) rook.HasMoved = false;
                }
            }

            board.EnPassantSquare = u.PrevEnPassant;
            board.Turn = u.PrevTurn;
            board.Result = u.PrevResult;
        }
    }
}
