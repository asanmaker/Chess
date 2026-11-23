using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ChessGame
{
    public class MainForm : Form
    {
        private readonly Board _board = new();
        private readonly ChessAI _ai = new();
        private readonly BoardControl _boardControl;

        private PlayStyle _style = PlayStyle.Intermediate;
        private bool _vsComputer = true;
        private Color _playerColor = PieceColor.White;
        private bool _aiThinking;

        // Правая панель
        private readonly Label _statusLabel;
        private readonly ListBox _moveList;
        private readonly Label _capturedByWhite;
        private readonly Label _capturedByBlack;
        private ComboBox _themeQuickBox;
        private ComboBox _styleQuickBox;

        public MainForm()
        {
            Text = "Шахматы — выбор стиля";
            MinimumSize = new Size(900, 640);
            Size = new Size(1060, 700);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(38, 40, 48);
            Font = new Font("Segoe UI", 10f);

            BuildMenu();

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Color.Transparent
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62f));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38f));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            _boardControl = new BoardControl(_board)
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(12),
                BackColor = Color.Transparent
            };
            _boardControl.CellClicked += OnCellClicked;
            layout.Controls.Add(_boardControl, 0, 0);

            // ---- Правая панель ----
            var side = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };

            var header = new Label
            {
                Text = "♞ Шахматная партия",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 14f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(12, 10)
            };
            side.Controls.Add(header);

            _statusLabel = new Label
            {
                Text = "",
                ForeColor = Color.FromArgb(255, 210, 120),
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                Location = new Point(12, 46),
                Size = new Size(340, 46)
            };
            side.Controls.Add(_statusLabel);

            var movesHeader = new Label
            {
                Text = "Ходы партии:",
                ForeColor = Color.Gainsboro,
                AutoSize = true,
                Location = new Point(12, 100)
            };
            side.Controls.Add(movesHeader);

            _moveList = new ListBox
            {
                Location = new Point(12, 124),
                Size = new Size(340, 240),
                IntegralHeight = false,
                Font = new Font("Consolas", 10.5f),
                BackColor = Color.FromArgb(50, 53, 64),
                ForeColor = Color.Gainsboro,
                BorderStyle = BorderStyle.FixedSingle
            };
            side.Controls.Add(_moveList);

            var capHeaderW = new Label
            {
                Text = "Отнято белыми:",
                ForeColor = Color.Gainsboro,
                AutoSize = true,
                Location = new Point(12, 376)
            };
            side.Controls.Add(capHeaderW);

            _capturedByWhite = new Label
            {
                Text = "",
                Font = new Font("Segoe UI Symbol", 15f),
                ForeColor = Color.WhiteSmoke,
                Location = new Point(140, 372),
                Size = new Size(212, 28)
            };
            side.Controls.Add(_capturedByWhite);

            var capHeaderB = new Label
            {
                Text = "Отнято чёрными:",
                ForeColor = Color.Gainsboro,
                AutoSize = true,
                Location = new Point(12, 406)
            };
            side.Controls.Add(capHeaderB);

            _capturedByBlack = new Label
            {
                Text = "",
                Font = new Font("Segoe UI Symbol", 15f),
                ForeColor = Color.FromArgb(40, 40, 40),
                BackColor = Color.FromArgb(200, 200, 205),
                Location = new Point(140, 402),
                Size = new Size(212, 28)
            };
            side.Controls.Add(_capturedByBlack);

            int y = 448;
            var styleLbl = new Label { Text = "Стиль ИИ:", ForeColor = Color.Gainsboro, AutoSize = true, Location = new Point(12, y + 4) };
            side.Controls.Add(styleLbl);
            _styleQuickBox = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(120, y),
                Width = 232
            };
            foreach (PlayStyle s in Enum.GetValues(typeof(PlayStyle)))
                _styleQuickBox.Items.Add(StyleInfo.GetName(s));
            _styleQuickBox.SelectedIndex = (int)_style;
            _styleQuickBox.SelectedIndexChanged += (_, _) =>
            {
                _style = (PlayStyle)_styleQuickBox.SelectedIndex;
                UpdateStatus();
            };
            side.Controls.Add(_styleQuickBox);
            y += 36;

            var themeLbl = new Label { Text = "Тема доски:", ForeColor = Color.Gainsboro, AutoSize = true, Location = new Point(12, y + 4) };
            side.Controls.Add(themeLbl);
            _themeQuickBox = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(120, y),
                Width = 232
            };
            foreach (var t in Themes.All) _themeQuickBox.Items.Add(t.Name);
            _themeQuickBox.SelectedIndex = 0;
            _themeQuickBox.SelectedIndexChanged += (_, _) =>
            {
                _boardControl.Theme = Themes.All[_themeQuickBox.SelectedIndex];
                BackColor = ControlPaint.Dark(_boardControl.Theme.WindowBackground, 0.1f);
                _boardControl.Invalidate();
            };
            side.Controls.Add(_themeQuickBox);
            y += 44;

            var btnFlip = MakeSideButton("Перевернуть доску", y);
            btnFlip.Click += (_, _) => { _boardControl.FlipOrientation = !_boardControl.FlipOrientation; _boardControl.Invalidate(); };
            side.Controls.Add(btnFlip);
            y += 40;

            var btnUndo = MakeSideButton("Отменить ход", y);
            btnUndo.Click += (_, _) => UndoMove();
            side.Controls.Add(btnUndo);
            y += 40;

            var btnNew = MakeSideButton("Новая игра (выбор стиля)", y, Color.FromArgb(70, 130, 190));
            btnNew.Click += (_, _) => ShowStyleDialog();
            side.Controls.Add(btnNew);

            layout.Controls.Add(side, 1, 0);
            Controls.Add(layout);

            ApplyThemeToWindow();
            ShowStyleDialog(initial: true);
        }

        private Button MakeSideButton(string text, int y, Color? back = null)
        {
            var b = new Button
            {
                Text = text,
                Location = new Point(12, y),
                Size = new Size(340, 32),
                FlatStyle = FlatStyle.Flat,
                BackColor = back ?? Color.FromArgb(80, 85, 96),
                ForeColor = Color.White
            };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }

        private void BuildMenu()
        {
            var menu = new MenuStrip();

            var miGame = new ToolStripMenuItem("&Игра");
            var miNew = new ToolStripMenuItem("&Новая партия (выбор стиля)...")
            {
                ShortcutKeys = Keys.Control | Keys.N
            };
            miNew.Click += (_, _) => ShowStyleDialog();
            var miUndo = new ToolStripMenuItem("&Отменить ход") { ShortcutKeys = Keys.Control | Keys.Z };
            miUndo.Click += (_, _) => UndoMove();
            var miFlip = new ToolStripMenuItem("Пере&вернуть доску");
            miFlip.Click += (_, _) => { _boardControl.FlipOrientation = !_boardControl.FlipOrientation; _boardControl.Invalidate(); };
            var miExit = new ToolStripMenuItem("Вы&ход");
            miExit.Click += (_, _) => Close();
            miGame.DropDownItems.AddRange(new ToolStripItem[] { miNew, miUndo, miFlip, new ToolStripSeparator(), miExit });

            var miView = new ToolStripMenuItem("&Вид");
            foreach (var t in Themes.All)
            {
                var item = new ToolStripMenuItem(t.Name);
                var themeCopy = t;
                item.Click += (_, _) =>
                {
                    _boardControl.Theme = themeCopy;
                    if (_themeQuickBox != null) _themeQuickBox.SelectedItem = themeCopy.Name;
                    ApplyThemeToWindow();
                    _boardControl.Invalidate();
                };
                miView.DropDownItems.Add(item);
            }

            var miStyle = new ToolStripMenuItem("С&тиль соперника");
            foreach (PlayStyle s in Enum.GetValues(typeof(PlayStyle)))
            {
                var item = new ToolStripMenuItem(StyleInfo.GetName(s)) { Tag = s };
                var copy = s;
                item.Click += (_, _) =>
                {
                    _style = copy;
                    if (_styleQuickBox != null) _styleQuickBox.SelectedIndex = (int)copy;
                    UpdateStatus();
                };
                miStyle.DropDownItems.Add(item);
            }

            var miHelp = new ToolStripMenuItem("&Справка");
            var miAbout = new ToolStripMenuItem("&О программе");
            miAbout.Click += (_, _) => MessageBox.Show(
                "Шахматы на C# (.NET WinForms).\n\n" +
                "Полные правила: рокировка, взятие на проходе, превращение пешки,\n" +
                "определение мата и пата.\n\n" +
                "Выбирайте стиль соперника и оформление доски.",
                "О программе", MessageBoxButtons.OK, MessageBoxIcon.Information);
            miHelp.DropDownItems.Add(miAbout);

            menu.Items.AddRange(new ToolStripItem[] { miGame, miView, miStyle, miHelp });
            MainMenuStrip = menu;
            Controls.Add(menu);
        }

        private void ApplyThemeToWindow()
        {
            BackColor = Color.FromArgb(38, 40, 48);
            _boardControl.BackColor = _boardControl.Theme.WindowBackground;
        }

        private void ShowStyleDialog(bool initial = false)
        {
            using var dlg = new StyleSelectForm();
            if (dlg.ShowDialog(this) != DialogResult.OK)
            {
                if (initial) Close();
                return;
            }

            _style = dlg.SelectedStyle;
            _vsComputer = dlg.VsComputer;
            _playerColor = PieceColor.White;
            _boardControl.Theme = dlg.SelectedTheme;
            _boardControl.FlipOrientation = false;
            ApplyThemeToWindow();

            if (_themeQuickBox != null) _themeQuickBox.SelectedIndex = Themes.All.IndexOf(dlg.SelectedTheme);
            if (_styleQuickBox != null) _styleQuickBox.SelectedIndex = (int)_style;

            _board.Reset();
            _boardControl.NewGameVisuals();
            _moveList.Items.Clear();
            _aiThinking = false;
            UpdateStatus();
        }

        private void OnCellClicked(Position pos)
        {
            if (_aiThinking || _board.Result != GameResult.None) return;
            if (_vsComputer && _board.Turn != _playerColor) return;

            var piece = _board.GetPiece(pos);

            // Клик по целевой клетке возможного хода выбранной фигуры
            if (_pendingFrom.HasValue && _pendingFrom.Value != pos)
            {
                var legal = _board.GetLegalMovesForPiece(_pendingFrom.Value);
                var mv = legal.FirstOrDefault(x => x.To == pos);
                if (mv != null)
                {
                    var from = _pendingFrom.Value;
                    _pendingFrom = null;
                    DoPlayerMove(from, mv);
                    return;
                }
            }

            if (piece != null && piece.Color == _board.Turn)
            {
                _pendingFrom = pos;
                _boardControl.Select(pos);
            }
            else
            {
                _pendingFrom = null;
                _boardControl.ClearSelection();
            }
        }

        private Position? _pendingFrom;

        private PieceType? AskPromotion(Move mv)
        {
            using var dlg = new PromotionForm(mv.MovingPiece?.Color ?? PieceColor.White);
            return dlg.ShowDialog(this) == DialogResult.OK ? dlg.Chosen : (PieceType?)null;
        }

        private void DoPlayerMove(Position from, Move mv)
        {
            // Превращение — спросить фигуру
            if (mv.Promotion.HasValue)
            {
                var chosen = AskPromotion(mv);
                if (chosen == null) return; // отмена — оставляем выбор
                mv.Promotion = chosen;
            }

            var moveObj = new Move(from, mv.To);
            if (!_board.MakeMove(moveObj)) return;

            _boardControl.ClearSelection();
            _boardControl.MarkLastMove(_board.History[^1]);
            RefreshMoveList();
            UpdateStatus();

            if (_board.Result != GameResult.None)
            {
                AnnounceResult();
                return;
            }

            if (_vsComputer)
                TriggerAiMove();
        }

        private void TriggerAiMove()
        {
            if (_board.Result != GameResult.None) return;
            if (_board.Turn == _playerColor) return;

            _aiThinking = true;
            UpdateStatus();

            Task.Run(() =>
            {
                var move = _ai.GetBestMove(_board, _style);
                BeginInvoke(new Action(() =>
                {
                    if (move != null)
                    {
                        _board.MakeMove(move);
                        _boardControl.MarkLastMove(_board.History[^1]);
                        RefreshMoveList();
                    }
                    _aiThinking = false;
                    UpdateStatus();
                    if (_board.Result != GameResult.None)
                        AnnounceResult();
                }));
            });
        }

        private void UndoMove()
        {
            if (_aiThinking) return;
            if (_board.History.Count == 0) return;

            if (_vsComputer)
            {
                // Откатываем пару ходов, чтобы снова был ход игрока
                _board.UndoLastMove();
                if (_board.Turn != _playerColor && _board.History.Count > 0)
                    _board.UndoLastMove();
            }
            else
            {
                _board.UndoLastMove();
            }

            _pendingFrom = null;
            _boardControl.ClearSelection();
            _boardControl.MarkLastMove(_board.History.Count > 0 ? _board.History[^1] : null);
            RefreshMoveList();
            UpdateStatus();
        }

        private void RefreshMoveList()
        {
            _moveList.BeginUpdate();
            _moveList.Items.Clear();
            for (int i = 0; i < _board.History.Count; i += 2)
            {
                string white = _board.NotationOf(_board.History[i]);
                string black = i + 1 < _board.History.Count ? _board.NotationOf(_board.History[i + 1]) : "";
                _moveList.Items.Add($"{i / 2 + 1,3}. {white,-8} {black}");
            }
            _moveList.TopIndex = _moveList.Items.Count - 1;
            _moveList.EndUpdate();

            _capturedByWhite.Text = string.Concat(_board.CapturedWhite.OrderBy(p => (int)p.Type).Select(p => p.Symbol));
            _capturedByBlack.Text = string.Concat(_board.CapturedBlack.OrderBy(p => (int)p.Type).Select(p => p.Symbol));
        }

        private void UpdateStatus()
        {
            if (_board.Result != GameResult.None)
            {
                _statusLabel.Text = _board.Result switch
                {
                    GameResult.WhiteWins => "Мат! Белые победили. ♔",
                    GameResult.BlackWins => "Мат! Чёрные победили. ♚",
                    _ => "Ничья (пат или недостаточно материала)."
                };
                return;
            }

            if (_aiThinking)
            {
                _statusLabel.Text = $"Компьютер думает ({StyleInfo.GetName(_style)})…";
                return;
            }

            string turn = _board.Turn == PieceColor.White ? "белых" : "чёрных";
            string check = _board.IsInCheck(_board.Turn) ? " — ШАХ!" : "";
            string who = _vsComputer
                ? (_board.Turn == _playerColor ? "Ваш ход" : "Ход компьютера")
                : $"Ход {turn}";
            _statusLabel.Text = $"{who} ({turn}){check}\nСтиль: {(_vsComputer ? StyleInfo.GetName(_style) : "Двое за доской")}";
        }

        private void AnnounceResult()
        {
            string msg = _board.Result switch
            {
                GameResult.WhiteWins => "Мат! Победа белых. ♔",
                GameResult.BlackWins => "Мат! Победа чёрных. ♚",
                _ => "Ничья."
            };
            MessageBox.Show(this, msg, "Партия окончена", MessageBoxButtons.OK,
                _board.Result == GameResult.Draw ? MessageBoxIcon.Information : MessageBoxIcon.Information);
        }
    }
}
