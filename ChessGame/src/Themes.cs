using System;
using System.Collections.Generic;
using System.Drawing;

namespace ChessGame
{
    public class BoardTheme
    {
        public string Name { get; init; } = "";
        public Color LightSquare { get; init; }
        public Color DarkSquare { get; init; }
        public Color BorderColor { get; init; }
        public Color SelectedColor { get; init; }
        public Color LegalMoveColor { get; init; }   // точка на свободной клетке
        public Color CaptureColor { get; init; }     // кольцо на битой фигуре
        public Color LastMoveColor { get; init; }
        public Color CheckColor { get; init; }
        public Color LabelColor { get; init; }
        public Color WindowBackground { get; init; }
        public Font PieceFont { get; init; } = new Font("Segoe UI Symbol", 32f, FontStyle.Regular, GraphicsUnit.Pixel);
    }

    public static class Themes
    {
        public static readonly List<BoardTheme> All = new()
        {
            new BoardTheme
            {
                Name = "Классическая",
                LightSquare = Color.FromArgb(240, 217, 179),
                DarkSquare  = Color.FromArgb(181, 136, 99),
                BorderColor = Color.FromArgb(110, 80, 50),
                SelectedColor = Color.FromArgb(60, 160, 70),
                LegalMoveColor = Color.FromArgb(60, 160, 70),
                CaptureColor = Color.FromArgb(210, 60, 50),
                LastMoveColor = Color.FromArgb(205, 210, 105),
                CheckColor = Color.FromArgb(220, 60, 60),
                LabelColor = Color.FromArgb(60, 45, 30),
                WindowBackground = Color.FromArgb(90, 66, 45),
            },
            new BoardTheme
            {
                Name = "Мрамор",
                LightSquare = Color.FromArgb(228, 228, 226),
                DarkSquare  = Color.FromArgb(120, 124, 132),
                BorderColor = Color.FromArgb(70, 72, 78),
                SelectedColor = Color.FromArgb(70, 130, 190),
                LegalMoveColor = Color.FromArgb(70, 130, 190),
                CaptureColor = Color.FromArgb(200, 70, 70),
                LastMoveColor = Color.FromArgb(180, 200, 225),
                CheckColor = Color.FromArgb(210, 60, 60),
                LabelColor = Color.FromArgb(40, 40, 45),
                WindowBackground = Color.FromArgb(60, 62, 68),
            },
            new BoardTheme
            {
                Name = "Эмеральд",
                LightSquare = Color.FromArgb(232, 235, 210),
                DarkSquare  = Color.FromArgb(74, 138, 92),
                BorderColor = Color.FromArgb(40, 80, 55),
                SelectedColor = Color.FromArgb(255, 200, 60),
                LegalMoveColor = Color.FromArgb(255, 215, 80),
                CaptureColor = Color.FromArgb(230, 80, 60),
                LastMoveColor = Color.FromArgb(170, 205, 140),
                CheckColor = Color.FromArgb(230, 60, 50),
                LabelColor = Color.FromArgb(30, 60, 40),
                WindowBackground = Color.FromArgb(35, 65, 48),
            },
            new BoardTheme
            {
                Name = "Ночная (тёмная)",
                LightSquare = Color.FromArgb(82, 88, 104),
                DarkSquare  = Color.FromArgb(43, 47, 58),
                BorderColor = Color.FromArgb(25, 28, 35),
                SelectedColor = Color.FromArgb(90, 160, 255),
                LegalMoveColor = Color.FromArgb(90, 160, 255),
                CaptureColor = Color.FromArgb(255, 95, 86),
                LastMoveColor = Color.FromArgb(70, 90, 130),
                CheckColor = Color.FromArgb(255, 80, 80),
                LabelColor = Color.FromArgb(200, 205, 215),
                WindowBackground = Color.FromArgb(28, 31, 39),
            },
            new BoardTheme
            {
                Name = "Океан",
                LightSquare = Color.FromArgb(194, 222, 235),
                DarkSquare  = Color.FromArgb(64, 120, 155),
                BorderColor = Color.FromArgb(35, 70, 95),
                SelectedColor = Color.FromArgb(255, 170, 60),
                LegalMoveColor = Color.FromArgb(255, 190, 90),
                CaptureColor = Color.FromArgb(235, 80, 70),
                LastMoveColor = Color.FromArgb(150, 195, 215),
                CheckColor = Color.FromArgb(235, 70, 60),
                LabelColor = Color.FromArgb(25, 50, 70),
                WindowBackground = Color.FromArgb(30, 60, 80),
            },
            new BoardTheme
            {
                Name = "Розовый закат",
                LightSquare = Color.FromArgb(250, 220, 225),
                DarkSquare  = Color.FromArgb(205, 110, 130),
                BorderColor = Color.FromArgb(140, 60, 80),
                SelectedColor = Color.FromArgb(120, 60, 160),
                LegalMoveColor = Color.FromArgb(140, 80, 180),
                CaptureColor = Color.FromArgb(220, 50, 90),
                LastMoveColor = Color.FromArgb(240, 180, 190),
                CheckColor = Color.FromArgb(220, 40, 70),
                LabelColor = Color.FromArgb(90, 30, 45),
                WindowBackground = Color.FromArgb(120, 50, 70),
            },
        };

        public static BoardTheme Default => All[0];
    }
}
