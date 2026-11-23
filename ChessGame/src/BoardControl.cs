using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace ChessGame
{
    public class BoardControl : Panel
    {
        private const int Margin = 26; // поле под координаты

        public Board GameBoard { get; }
        public BoardTheme Theme { get; set; } = Themes.Default;
        public bool FlipOrientation { get; set; } = false;

        private Position? _selected;
        private List<Move> _selectedMoves = new();
        private Move? _lastMove;

        public event Action<Position>? CellClicked;

        public BoardControl(Board board)
        {
            GameBoard = board;
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            Cursor = Cursors.Hand;
            GameBoard.OnStateChanged += () => Invalidate();
        }

        public void NewGameVisuals()
        {
            _selected = null;
            _selectedMoves.Clear();
            _lastMove = null;
            Invalidate();
        }

        public void Select(Position p)
        {
            if (p == _selected) { ClearSelection(); return; }
            var piece = GameBoard.GetPiece(p);
            if (piece != null && piece.Color == GameBoard.Turn)
            {
                _selected = p;
                _selectedMoves = GameBoard.GetLegalMovesForPiece(p);
            }
            else
            {
                ClearSelection();
            }
            Invalidate();
        }

        public void ClearSelection()
        {
            _selected = null;
            _selectedMoves.Clear();
            Invalidate();
        }

        public void MarkLastMove(Move? m)
        {
            _lastMove = m;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            var pos = PointToPosition(e.Location);
            if (pos.HasValue)
                CellClicked?.Invoke(pos.Value);
        }

        private Position? PointToPosition(Point pt)
        {
            int cell = CellSize;
            if (cell <= 0) return null;
            int dispColIdx = (pt.X - Margin) / cell;
            int dispRowIdx = (pt.Y - Margin) / cell;
            if (dispColIdx < 0 || dispColIdx > 7 || dispRowIdx < 0 || dispRowIdx > 7) return null;
            int row = FlipOrientation ? 7 - dispRowIdx : dispRowIdx;
            int col = FlipOrientation ? 7 - dispColIdx : dispColIdx;
            return new Position(row, col);
        }

        private (int x, int y) PositionToPixelTopLeft(Position p)
        {
            int cell = CellSize;
            int displayRow = FlipOrientation ? 7 - p.Row : p.Row;
            int displayCol = FlipOrientation ? 7 - p.Col : p.Col;
            return (Margin + displayCol * cell, Margin + displayRow * cell);
        }

        private int CellSize => (Math.Min(Width, Height) - 2 * Margin) / 8;

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
            g.Clear(Theme.WindowBackground);

            int cell = CellSize;
            if (cell <= 0) return;

            // Подсветка последнего хода
            if (_lastMove != null)
            {
                foreach (var p in new[] { _lastMove.From, _lastMove.To })
                {
                    var (x, y) = PositionToPixelTopLeft(p);
                    using var b = new SolidBrush(Theme.LastMoveColor);
                    g.FillRectangle(b, x, y, cell, cell);
                }
            }

            // Клетки
            for (int r = 0; r < 8; r++)
                for (int c = 0; c < 8; c++)
                {
                    var (x, y) = PositionToPixelTopLeft(new Position(r, c));
                    bool light = (r + c) % 2 == 0;
                    using var b = new SolidBrush(light ? Theme.LightSquare : Theme.DarkSquare);
                    g.FillRectangle(b, x, y, cell, cell);
                }

            // Повторная подсветка последнего хода поверх клеток (полупрозрачно)
            if (_lastMove != null)
            {
                using var b = new SolidBrush(Color.FromArgb(90, Theme.LastMoveColor));
                foreach (var p in new[] { _lastMove.From, _lastMove.To })
                {
                    var (x, y) = PositionToPixelTopLeft(p);
                    g.FillRectangle(b, x, y, cell, cell);
                }
            }

            // Выбранная клетка
            if (_selected.HasValue)
            {
                var (x, y) = PositionToPixelTopLeft(_selected.Value);
                using var pen = new Pen(Theme.SelectedColor, Math.Max(3, cell / 12));
                g.DrawRectangle(pen, x + 2, y + 2, cell - 4, cell - 4);
            }

            // Шах королю
            if (GameBoard.IsInCheck(GameBoard.Turn))
            {
                var kingPos = GameBoard.FindKing(GameBoard.Turn);
                var (x, y) = PositionToPixelTopLeft(kingPos);
                using var b = new SolidBrush(Color.FromArgb(120, Theme.CheckColor));
                g.FillEllipse(b, x + 2, y + 2, cell - 4, cell - 4);
            }

            // Возможные ходы
            foreach (var m in _selectedMoves)
            {
                var (x, y) = PositionToPixelTopLeft(m.To);
                var target = GameBoard.GetPiece(m.To);
                if (target == null)
                {
                    using var b = new SolidBrush(Color.FromArgb(150, Theme.LegalMoveColor));
                    int d = cell / 4;
                    g.FillEllipse(b, x + cell / 2 - d / 2, y + cell / 2 - d / 2, d, d);
                }
                else
                {
                    using var pen = new Pen(Color.FromArgb(200, Theme.CaptureColor), Math.Max(3, cell / 10));
                    g.DrawEllipse(pen, x + cell / 10, y + cell / 10, cell - cell / 5, cell - cell / 5);
                }
            }

            // Фигуры
            float fontSize = cell * 0.78f;
            using var font = new Font("Segoe UI Symbol", fontSize, FontStyle.Regular, GraphicsUnit.Pixel);
            using var whiteBrush = new SolidBrush(Color.White);
            using var blackBrush = new SolidBrush(Color.FromArgb(25, 25, 25));
            using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

            for (int r = 0; r < 8; r++)
                for (int c = 0; c < 8; c++)
                {
                    var piece = GameBoard.Cells[r, c];
                    if (piece == null) continue;
                    var (x, y) = PositionToPixelTopLeft(new Position(r, c));
                    var rect = new RectangleF(x, y + cell * 0.03f, cell, cell);
                    var brush = piece.Color == PieceColor.White ? whiteBrush : blackBrush;
                    // Тень для читаемости
                    var shadow = piece.Color == PieceColor.White
                        ? new SolidBrush(Color.FromArgb(120, 0, 0, 0))
                        : new SolidBrush(Color.FromArgb(120, 255, 255, 255));
                    using (shadow)
                    {
                        var srect = new RectangleF(rect.X + 1.5f, rect.Y + 1.5f, rect.Width, rect.Height);
                        g.DrawString(piece.Symbol.ToString(), font, shadow, srect, sf);
                    }
                    g.DrawString(piece.Symbol.ToString(), font, brush, rect, sf);
                }

            // Координаты
            using var labelFont = new Font("Segoe UI", Math.Max(8f, cell / 4.2f), FontStyle.Bold);
            using var labelBrush = new SolidBrush(Theme.LabelColor);
            using var coordSfH = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            for (int i = 0; i < 8; i++)
            {
                int displayCol = FlipOrientation ? 7 - i : i;
                string letter = ((char)('a' + displayCol)).ToString();
                g.DrawString(letter, labelFont, labelBrush, Margin + i * cell + cell / 2f, Margin / 2f, coordSfH);
                g.DrawString(letter, labelFont, labelBrush, Margin + i * cell + cell / 2f, Margin + 8 * cell + Margin / 2f, coordSfH);

                int displayRow = FlipOrientation ? 7 - i : i;
                string number = (8 - displayRow).ToString();
                g.DrawString(number, labelFont, labelBrush, Margin / 2f, Margin + i * cell + cell / 2f, coordSfH);
                g.DrawString(number, labelFont, labelBrush, Margin + 8 * cell + Margin / 2f, Margin + i * cell + cell / 2f, coordSfH);
            }

            // Рамка
            using var borderPen = new Pen(Theme.BorderColor, 3);
            g.DrawRectangle(borderPen, Margin - 2, Margin - 2, cell * 8 + 3, cell * 8 + 3);
        }
    }
}
