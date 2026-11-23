using System;
using System.Collections.Generic;
using System.Linq;

namespace ChessGame
{
    public enum PieceType { Pawn, Knight, Bishop, Rook, Queen, King }
    public enum PieceColor { White, Black }

    public class Piece
    {
        public PieceType Type { get; }
        public PieceColor Color { get; }
        public bool HasMoved { get; set; }

        public Piece(PieceType type, PieceColor color)
        {
            Type = type;
            Color = color;
            HasMoved = false;
        }

        public char Symbol => Type switch
        {
            PieceType.Pawn   => Color == PieceColor.White ? '♙' : '♟',
            PieceType.Knight => Color == PieceColor.White ? '♘' : '♞',
            PieceType.Bishop => Color == PieceColor.White ? '♗' : '♝',
            PieceType.Rook   => Color == PieceColor.White ? '♖' : '♜',
            PieceType.Queen  => Color == PieceColor.White ? '♕' : '♛',
            PieceType.King   => Color == PieceColor.White ? '♔' : '♚',
            _ => '?'
        };
    }

    public struct Position : IEquatable<Position>
    {
        public int Row { get; } // 0..7 (0 = top / чёрные)
        public int Col { get; } // 0..7

        public Position(int row, int col) { Row = row; Col = col; }

        public bool IsValid() => Row >= 0 && Row < 8 && Col >= 0 && Col < 8;
        public bool Equals(Position other) => Row == other.Row && Col == other.Col;
        public override bool Equals(object? obj) => obj is Position p && Equals(p);
        public override int GetHashCode() => HashCode.Combine(Row, Col);
        public static bool operator ==(Position a, Position b) => a.Equals(b);
        public static bool operator !=(Position a, Position b) => !a.Equals(b);

        public static Position Parse(string s)
        {
            int col = s[0] - 'a';
            int row = 8 - int.Parse(s[1].ToString());
            return new Position(row, col);
        }

        public override string ToString() => $"{(char)('a' + Col)}{8 - Row}";
    }

    public class Move
    {
        public Position From { get; set; }
        public Position To { get; set; }
        public Piece MovingPiece { get; set; } = null!;
        public Piece? CapturedPiece { get; set; }
        public bool IsCastling { get; set; }
        public bool IsEnPassant { get; set; }
        public PieceType? Promotion { get; set; }
        public Position? EnPassantTarget { get; set; } // клетка, через которую прошла пешка на 2 хода

        public Move(Position from, Position to)
        {
            From = from;
            To = to;
        }
    }

    public enum GameResult { None, WhiteWins, BlackWins, Draw }

    public class Board
    {
        public Piece?[,] Cells { get; private set; } = new Piece?[8, 8];
        public PieceColor Turn { get; set; } = PieceColor.White;
        public List<Move> History { get; } = new();
        public Position? EnPassantSquare { get; set; }
        public GameResult Result { get; set; } = GameResult.None;
        public List<Piece> CapturedWhite { get; } = new();
        public List<Piece> CapturedBlack { get; } = new();

        public event Action? OnStateChanged;

        public Board()
        {
            Reset();
        }

        public void Reset()
        {
            Cells = new Piece?[8, 8];
            Turn = PieceColor.White;
            History.Clear();
            EnPassantSquare = null;
            Result = GameResult.None;
            CapturedWhite.Clear();
            CapturedBlack.Clear();

            var backRank = new[]
            {
                PieceType.Rook, PieceType.Knight, PieceType.Bishop,
                PieceType.Queen, PieceType.King, PieceType.Bishop,
                PieceType.Knight, PieceType.Rook
            };

            for (int c = 0; c < 8; c++)
            {
                Cells[0, c] = new Piece(backRank[c], PieceColor.Black);
                Cells[1, c] = new Piece(PieceType.Pawn, PieceColor.Black);
                Cells[6, c] = new Piece(PieceType.Pawn, PieceColor.White);
                Cells[7, c] = new Piece(backRank[c], PieceColor.White);
            }
            OnStateChanged?.Invoke();
        }

        public Piece? GetPiece(Position p) => p.IsValid() ? Cells[p.Row, p.Col] : null;

        public List<Move> GetLegalMoves(PieceColor color)
        {
            var result = new List<Move>();
            for (int r = 0; r < 8; r++)
                for (int c = 0; c < 8; c++)
                {
                    var piece = Cells[r, c];
                    if (piece == null || piece.Color != color) continue;
                    result.AddRange(GetLegalMovesForPiece(new Position(r, c)));
                }
            return result;
        }

        public List<Move> GetLegalMovesForPiece(Position from)
        {
            var piece = Cells[from.Row, from.Col];
            if (piece == null) return new List<Move>();

            var pseudo = GetPseudoLegalMoves(from, piece);
            var legal = new List<Move>();
            foreach (var m in pseudo)
            {
                if (TryApply(m, out var undo))
                {
                    if (!IsInCheck(piece.Color))
                        legal.Add(m);
                    UndoApply(undo);
                }
            }
            return legal;
        }

        private List<Move> GetPseudoLegalMoves(Position from, Piece piece)
        {
            var moves = new List<Move>();
            int r = from.Row, c = from.Col;
            bool isWhite = piece.Color == PieceColor.White;

            void AddIfValid(int rr, int cc)
            {
                if (rr < 0 || rr > 7 || cc < 0 || cc > 7) return;
                var target = Cells[rr, cc];
                if (target == null)
                    moves.Add(new Move(from, new Position(rr, cc)));
                else if (target.Color != piece.Color)
                    moves.Add(new Move(from, new Position(rr, cc)) { CapturedPiece = target });
            }

            void AddSlide(int dr, int dc)
            {
                int rr = r + dr, cc = c + dc;
                while (rr >= 0 && rr <= 7 && cc >= 0 && cc <= 7)
                {
                    var t = Cells[rr, cc];
                    if (t == null)
                        moves.Add(new Move(from, new Position(rr, cc)));
                    else
                    {
                        if (t.Color != piece.Color)
                            moves.Add(new Move(from, new Position(rr, cc)) { CapturedPiece = t });
                        break;
                    }
                    rr += dr; cc += dc;
                }
            }

            switch (piece.Type)
            {
                case PieceType.Pawn:
                {
                    int dir = isWhite ? -1 : 1;
                    int startRow = isWhite ? 6 : 1;
                    int promoRow = isWhite ? 0 : 7;

                    // Вперёд на 1
                    int nr = r + dir;
                    if (nr >= 0 && nr <= 7 && Cells[nr, c] == null)
                    {
                        var mv = new Move(from, new Position(nr, c));
                        if (nr == promoRow) mv.Promotion = PieceType.Queen;
                        moves.Add(mv);

                        // Вперёд на 2
                        if (r == startRow && Cells[r + 2 * dir, c] == null)
                        {
                            var mv2 = new Move(from, new Position(r + 2 * dir, c))
                            {
                                EnPassantTarget = new Position(r + dir, c)
                            };
                            moves.Add(mv2);
                        }
                    }

                    // Взятия
                    foreach (int dc in new[] { -1, 1 })
                    {
                        int cc = c + dc;
                        if (cc < 0 || cc > 7 || nr < 0 || nr > 7) continue;
                        var t = Cells[nr, cc];
                        if (t != null && t.Color != piece.Color)
                        {
                            var mv = new Move(from, new Position(nr, cc)) { CapturedPiece = t };
                            if (nr == promoRow) mv.Promotion = PieceType.Queen;
                            moves.Add(mv);
                        }
                        // Взятие на проходе
                        if (EnPassantSquare.HasValue && EnPassantSquare.Value == new Position(nr, cc))
                        {
                            var capturedPawnPos = new Position(r, cc);
                            var capturedPawn = Cells[capturedPawnPos.Row, capturedPawnPos.Col];
                            if (capturedPawn != null && capturedPawn.Color != piece.Color && capturedPawn.Type == PieceType.Pawn)
                            {
                                moves.Add(new Move(from, new Position(nr, cc))
                                {
                                    CapturedPiece = capturedPawn,
                                    IsEnPassant = true
                                });
                            }
                        }
                    }
                    break;
                }
                case PieceType.Knight:
                {
                    int[][] deltas =
                    {
                        new[]{-2,-1}, new[]{-2,1}, new[]{-1,-2}, new[]{-1,2},
                        new[]{1,-2}, new[]{1,2}, new[]{2,-1}, new[]{2,1}
                    };
                    foreach (var d in deltas) AddIfValid(r + d[0], c + d[1]);
                    break;
                }
                case PieceType.Bishop:
                    AddSlide(-1, -1); AddSlide(-1, 1); AddSlide(1, -1); AddSlide(1, 1);
                    break;
                case PieceType.Rook:
                    AddSlide(-1, 0); AddSlide(1, 0); AddSlide(0, -1); AddSlide(0, 1);
                    break;
                case PieceType.Queen:
                    AddSlide(-1, -1); AddSlide(-1, 1); AddSlide(1, -1); AddSlide(1, 1);
                    AddSlide(-1, 0); AddSlide(1, 0); AddSlide(0, -1); AddSlide(0, 1);
                    break;
                case PieceType.King:
                {
                    for (int dr = -1; dr <= 1; dr++)
                        for (int dc = -1; dc <= 1; dc++)
                            if (dr != 0 || dc != 0)
                                AddIfValid(r + dr, c + dc);

                    // Рокировка
                    if (!piece.HasMoved && !IsInCheck(piece.Color))
                    {
                        int row = isWhite ? 7 : 0;
                        if (r == row && c == 4)
                        {
                            // Короткая
                            var rookK = Cells[row, 7];
                            if (rookK != null && rookK.Type == PieceType.Rook && rookK.Color == piece.Color && !rookK.HasMoved
                                && Cells[row, 5] == null && Cells[row, 6] == null)
                            {
                                if (!IsSquareAttacked(new Position(row, 5), Opposite(piece.Color)) &&
                                    !IsSquareAttacked(new Position(row, 6), Opposite(piece.Color)))
                                {
                                    moves.Add(new Move(from, new Position(row, 6)) { IsCastling = true });
                                }
                            }
                            // Длинная
                            var rookQ = Cells[row, 0];
                            if (rookQ != null && rookQ.Type == PieceType.Rook && rookQ.Color == piece.Color && !rookQ.HasMoved
                                && Cells[row, 1] == null && Cells[row, 2] == null && Cells[row, 3] == null)
                            {
                                if (!IsSquareAttacked(new Position(row, 3), Opposite(piece.Color)) &&
                                    !IsSquareAttacked(new Position(row, 2), Opposite(piece.Color)))
                                {
                                    moves.Add(new Move(from, new Position(row, 2)) { IsCastling = true });
                                }
                            }
                        }
                    }
                    break;
                }
            }
            return moves;
        }

        public static PieceColor Opposite(PieceColor c) => c == PieceColor.White ? PieceColor.Black : PieceColor.White;

        public bool IsSquareAttacked(Position pos, PieceColor byColor)
        {
            for (int r = 0; r < 8; r++)
                for (int c = 0; c < 8; c++)
                {
                    var p = Cells[r, c];
                    if (p == null || p.Color != byColor) continue;
                    var attacks = GetAttackSquares(new Position(r, c), p);
                    if (attacks.Contains(pos)) return true;
                }
            return false;
        }

        private HashSet<Position> GetAttackSquares(Position from, Piece piece)
        {
            var set = new HashSet<Position>();
            int r = from.Row, c = from.Col;

            void AddIfValid(int rr, int cc)
            {
                if (rr < 0 || rr > 7 || cc < 0 || cc > 7) return;
                set.Add(new Position(rr, cc));
            }

            void AddSlide(int dr, int dc)
            {
                int rr = r + dr, cc = c + dc;
                while (rr >= 0 && rr <= 7 && cc >= 0 && cc <= 7)
                {
                    set.Add(new Position(rr, cc));
                    if (Cells[rr, cc] != null) break;
                    rr += dr; cc += dc;
                }
            }

            switch (piece.Type)
            {
                case PieceType.Pawn:
                {
                    int dir = piece.Color == PieceColor.White ? -1 : 1;
                    AddIfValid(r + dir, c - 1);
                    AddIfValid(r + dir, c + 1);
                    break;
                }
                case PieceType.Knight:
                {
                    int[][] deltas =
                    {
                        new[]{-2,-1}, new[]{-2,1}, new[]{-1,-2}, new[]{-1,2},
                        new[]{1,-2}, new[]{1,2}, new[]{2,-1}, new[]{2,1}
                    };
                    foreach (var d in deltas) AddIfValid(r + d[0], c + d[1]);
                    break;
                }
                case PieceType.Bishop:
                    AddSlide(-1, -1); AddSlide(-1, 1); AddSlide(1, -1); AddSlide(1, 1);
                    break;
                case PieceType.Rook:
                    AddSlide(-1, 0); AddSlide(1, 0); AddSlide(0, -1); AddSlide(0, 1);
                    break;
                case PieceType.Queen:
                    AddSlide(-1, -1); AddSlide(-1, 1); AddSlide(1, -1); AddSlide(1, 1);
                    AddSlide(-1, 0); AddSlide(1, 0); AddSlide(0, -1); AddSlide(0, 1);
                    break;
                case PieceType.King:
                    for (int dr = -1; dr <= 1; dr++)
                        for (int dc = -1; dc <= 1; dc++)
                            if (dr != 0 || dc != 0) AddIfValid(r + dr, c + dc);
                    break;
            }
            return set;
        }

        public Position FindKing(PieceColor color)
        {
            for (int r = 0; r < 8; r++)
                for (int c = 0; c < 8; c++)
                {
                    var p = Cells[r, c];
                    if (p != null && p.Type == PieceType.King && p.Color == color)
                        return new Position(r, c);
                }
            return new Position(-1, -1);
        }

        public bool IsInCheck(PieceColor color)
        {
            var kingPos = FindKing(color);
            if (!kingPos.IsValid()) return false;
            return IsSquareAttacked(kingPos, Opposite(color));
        }

        private struct UndoInfo
        {
            public Move M;
            public Piece? OriginalAtTo;
            public Piece? OriginalEnPassantCaptured;
            public Position? EnPassantCapturedPos;
            public bool WhiteHasMoved;
            public bool BlackHasMoved;
            public Position? PrevEnPassantSquare;
        }

        private bool TryApply(Move m, out UndoInfo undo)
        {
            undo = default;
            var moving = Cells[m.From.Row, m.From.Col];
            if (moving == null) return false;

            undo.M = m;
            undo.OriginalAtTo = Cells[m.To.Row, m.To.Col];
            undo.PrevEnPassantSquare = EnPassantSquare;
            undo.WhiteHasMoved = Turn == PieceColor.White;
            undo.BlackHasMoved = Turn == PieceColor.Black;

            Cells[m.From.Row, m.From.Col] = null;

            if (m.IsEnPassant && m.CapturedPiece != null)
            {
                int capRow = m.From.Row;
                int capCol = m.To.Col;
                undo.EnPassantCapturedPos = new Position(capRow, capCol);
                undo.OriginalEnPassantCaptured = Cells[capRow, capCol];
                Cells[capRow, capCol] = null;
            }

            Piece placed = moving;
            if (m.Promotion.HasValue)
                placed = new Piece(m.Promotion.Value, moving.Color) { HasMoved = true };

            Cells[m.To.Row, m.To.Col] = placed;
            moving.HasMoved = true;
            placed.HasMoved = true;

            if (m.IsCastling)
            {
                int row = m.From.Row;
                if (m.To.Col == 6) // короткая
                {
                    var rook = Cells[row, 7];
                    Cells[row, 7] = null;
                    Cells[row, 5] = rook;
                    if (rook != null) rook.HasMoved = true;
                }
                else if (m.To.Col == 2) // длинная
                {
                    var rook = Cells[row, 0];
                    Cells[row, 0] = null;
                    Cells[row, 3] = rook;
                    if (rook != null) rook.HasMoved = true;
                }
            }

            EnPassantSquare = m.EnPassantTarget;
            Turn = Opposite(Turn);
            return true;
        }

        private void UndoApply(UndoInfo u)
        {
            var m = u.M;
            var movedPiece = Cells[m.To.Row, m.To.Col];
            PieceColor moverColor = movedPiece?.Color ?? Turn;

            Cells[m.To.Row, m.To.Col] = u.OriginalAtTo;

            // восстановить оригинальную фигуру (если была промоция)
            Piece original = movedPiece ?? new Piece(PieceType.King, moverColor);
            if (m.Promotion.HasValue)
            {
                original = new Piece(PieceType.Pawn, moverColor) { HasMoved = true };
            }
            Cells[m.From.Row, m.From.Col] = original;

            if (m.IsEnPassant && u.EnPassantCapturedPos.HasValue && u.OriginalEnPassantCaptured != null)
            {
                var ep = u.EnPassantCapturedPos.Value;
                Cells[ep.Row, ep.Col] = u.OriginalEnPassantCaptured;
            }

            if (m.IsCastling)
            {
                int row = m.From.Row;
                if (m.To.Col == 6)
                {
                    var rook = Cells[row, 5];
                    Cells[row, 5] = null;
                    Cells[row, 7] = rook;
                }
                else if (m.To.Col == 2)
                {
                    var rook = Cells[row, 3];
                    Cells[row, 3] = null;
                    Cells[row, 0] = rook;
                }
            }

            // Сброс флагов HasMoved для ходившей фигуры и ладьи при рокировке
            original.HasMoved = false;
            if (m.IsCastling)
            {
                int row = m.From.Row;
                int rookOrigCol = m.To.Col == 6 ? 7 : 0;
                var rook = Cells[row, rookOrigCol];
                if (rook != null) rook.HasMoved = false;
            }
            if (m.CapturedPiece != null) m.CapturedPiece.HasMoved = true;

            EnPassantSquare = u.PrevEnPassantSquare;
            Turn = Opposite(Turn);
        }

        public bool MakeMove(Move m)
        {
            if (Result != GameResult.None) return false;
            var legal = GetLegalMovesForPiece(m.From);
            var actual = legal.FirstOrDefault(x => x.To == m.To);
            if (actual == null) return false;

            var movingPiece = Cells[actual.From.Row, actual.From.Col];
            actual.MovingPiece = movingPiece!;
            if (movingPiece != null)
            {
                var captured = actual.CapturedPiece;
                if (captured != null)
                {
                    if (captured.Color == PieceColor.White) CapturedWhite.Add(captured);
                    else CapturedBlack.Add(captured);
                }
            }

            TryApply(actual, out _);
            History.Add(actual);

            CheckGameState();
            OnStateChanged?.Invoke();
            return true;
        }

        public void UndoLastMove()
        {
            if (History.Count == 0) return;
            var last = History[^1];
            // Откатим состояние: проще всего — пересоздать доску из истории без последнего хода
            var snapshot = History.Take(History.Count - 1).ToList();
            Reset();
            foreach (var mv in snapshot)
            {
                var legal = GetLegalMovesForPiece(mv.From).FirstOrDefault(x => x.To == mv.To);
                if (legal != null)
                {
                    legal.MovingPiece = Cells[legal.From.Row, legal.From.Col]!;
                    var cap = legal.CapturedPiece;
                    if (cap != null)
                    {
                        if (cap.Color == PieceColor.White) CapturedWhite.Add(cap);
                        else CapturedBlack.Add(cap);
                    }
                    TryApply(legal, out _);
                    History.Add(legal);
                }
            }
            CheckGameState();
            OnStateChanged?.Invoke();
        }

        private void CheckGameState()
        {
            var moves = GetLegalMoves(Turn);
            if (moves.Count == 0)
            {
                if (IsInCheck(Turn))
                    Result = Turn == PieceColor.White ? GameResult.BlackWins : GameResult.WhiteWins;
                else
                    Result = GameResult.Draw; // пат
            }
            else if (InsufficientMaterial())
            {
                Result = GameResult.Draw;
            }
        }

        private bool InsufficientMaterial()
        {
            var pieces = new List<Piece>();
            for (int r = 0; r < 8; r++)
                for (int c = 0; c < 8; c++)
                    if (Cells[r, c] != null) pieces.Add(Cells[r, c]!);

            if (pieces.Count == 2) return true; // K vs K
            if (pieces.Count == 3)
            {
                var nonKing = pieces.First(p => p.Type != PieceType.King);
                if (nonKing.Type == PieceType.Bishop || nonKing.Type == PieceType.Knight)
                    return true;
            }
            return false;
        }

        public string NotationOf(Move m)
        {
            if (m.IsCastling) return m.To.Col == 6 ? "O-O" : "O-O-O";
            string pieceLetter = m.MovingPiece.Type switch
            {
                PieceType.King => "K", PieceType.Queen => "Q", PieceType.Rook => "R",
                PieceType.Bishop => "B", PieceType.Knight => "N", _ => ""
            };
            string capture = m.CapturedPiece != null ? (m.MovingPiece.Type == PieceType.Pawn ? $"{(char)('a' + m.From.Col)}x" : "x") : "";
            string dest = m.To.ToString();
            string promo = m.Promotion.HasValue ? "=" + m.Promotion.Value switch
            {
                PieceType.Queen => "Q", PieceType.Rook => "R", PieceType.Bishop => "B",
                PieceType.Knight => "N", _ => "Q"
            } : "";
            return $"{pieceLetter}{capture}{dest}{promo}";
        }
    }
}
