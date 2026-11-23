using System;
using System.Drawing;
using System.Windows.Forms;

namespace ChessGame
{
    public class PromotionForm : Form
    {
        public PieceType Chosen { get; private set; } = PieceType.Queen;
        private readonly PieceColor _pieceColor;

        public PromotionForm(PieceColor pieceColor)
        {
            _pieceColor = pieceColor;
            Text = "Превращение пешки";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(360, 120);
            BackColor = Color.FromArgb(45, 48, 58);

            var label = new Label
            {
                Text = "Выберите фигуру для превращения:",
                ForeColor = Color.White,
                AutoSize = true,
                Location = new Point(16, 12),
                Font = new Font("Segoe UI", 10f)
            };
            Controls.Add(label);

            var options = new[] { PieceType.Queen, PieceType.Rook, PieceType.Bishop, PieceType.Knight };
            int x = 20;
            foreach (var t in options)
            {
                var btn = new Button
                {
                    Text = SymbolFor(t),
                    Location = new Point(x, 44),
                    Size = new Size(76, 60),
                    Font = new Font("Segoe UI Symbol", 28f),
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Color.FromArgb(70, 76, 90),
                    ForeColor = _pieceColor == PieceColor.White ? Color.White : Color.Black,
                    Tag = t
                };
                btn.FlatAppearance.BorderSize = 0;
                btn.Click += (sender, _) =>
                {
                    Chosen = (PieceType)((Button)sender!).Tag!;
                    DialogResult = DialogResult.OK;
                    Close();
                };
                Controls.Add(btn);
                x += 84;
            }
        }

        private static string SymbolFor(PieceType t) => t switch
        {
            PieceType.Queen => "♛",
            PieceType.Rook => "♜",
            PieceType.Bishop => "♝",
            PieceType.Knight => "♞",
            _ => "?"
        };
    }
}
