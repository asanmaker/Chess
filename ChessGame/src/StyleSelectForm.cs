using System;
using System.Drawing;
using System.Windows.Forms;

namespace ChessGame
{
    public class StyleSelectForm : Form
    {
        public PlayStyle SelectedStyle { get; private set; } = PlayStyle.Intermediate;
        public BoardTheme SelectedTheme { get; private set; } = Themes.Default;
        public bool VsComputer { get; private set; } = true;

        private readonly ComboBox _styleBox;
        private readonly ComboBox _themeBox;
        private readonly RadioButton _rbVsAi;
        private readonly RadioButton _rbVsHuman;
        private readonly Label _styleDesc;
        private readonly Panel _themePreview;

        public StyleSelectForm()
        {
            Text = "Шахматы — Новая игра";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(420, 380);
            BackColor = Color.FromArgb(45, 48, 58);
            Font = new Font("Segoe UI", 10f);

            var title = new Label
            {
                Text = "♞ Настройки партии",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 16f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(20, 16)
            };
            Controls.Add(title);

            var styleLabel = new Label
            {
                Text = "Стиль соперника:",
                ForeColor = Color.Gainsboro,
                AutoSize = true,
                Location = new Point(20, 70)
            };
            Controls.Add(styleLabel);

            _styleBox = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(160, 66),
                Width = 240
            };
            foreach (PlayStyle s in Enum.GetValues(typeof(PlayStyle)))
                _styleBox.Items.Add(new ComboItem(s, StyleInfo.GetName(s)));
            _styleBox.SelectedIndex = 2;
            _styleBox.SelectedIndexChanged += (_, _) => UpdateDescription();
            Controls.Add(_styleBox);

            _styleDesc = new Label
            {
                Text = "",
                ForeColor = Color.FromArgb(180, 200, 220),
                Location = new Point(20, 100),
                Size = new Size(380, 44)
            };
            Controls.Add(_styleDesc);

            var modeLabel = new Label
            {
                Text = "Режим:",
                ForeColor = Color.Gainsboro,
                AutoSize = true,
                Location = new Point(20, 152)
            };
            Controls.Add(modeLabel);

            _rbVsAi = new RadioButton
            {
                Text = "Против компьютера",
                ForeColor = Color.White,
                Checked = true,
                AutoSize = true,
                Location = new Point(160, 150)
            };
            _rbVsHuman = new RadioButton
            {
                Text = "Двое за доской",
                ForeColor = Color.White,
                AutoSize = true,
                Location = new Point(160, 176)
            };
            Controls.Add(_rbVsAi);
            Controls.Add(_rbVsHuman);

            var themeLabel = new Label
            {
                Text = "Стиль оформления:",
                ForeColor = Color.Gainsboro,
                AutoSize = true,
                Location = new Point(20, 214)
            };
            Controls.Add(themeLabel);

            _themeBox = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(160, 210),
                Width = 240
            };
            for (int i = 0; i < Themes.All.Count; i++)
                _themeBox.Items.Add(new ComboItem(i, Themes.All[i].Name));
            _themeBox.SelectedIndex = 0;
            _themeBox.SelectedIndexChanged += (_, _) => _themePreview.Invalidate();
            Controls.Add(_themeBox);

            _themePreview = new Panel
            {
                Location = new Point(160, 246),
                Size = new Size(160, 60),
                BorderStyle = BorderStyle.FixedSingle
            };
            _themePreview.Paint += PreviewPaint;
            Controls.Add(_themePreview);

            var ok = new Button
            {
                Text = "Начать игру",
                DialogResult = DialogResult.OK,
                Location = new Point(150, 325),
                Size = new Size(120, 36),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(70, 130, 190),
                ForeColor = Color.White
            };
            ok.FlatAppearance.BorderSize = 0;
            ok.Click += (_, _) => CommitSelection();
            Controls.Add(ok);

            var cancel = new Button
            {
                Text = "Отмена",
                DialogResult = DialogResult.Cancel,
                Location = new Point(280, 325),
                Size = new Size(120, 36),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(90, 95, 105),
                ForeColor = Color.White
            };
            cancel.FlatAppearance.BorderSize = 0;
            Controls.Add(cancel);

            AcceptButton = ok;
            CancelButton = cancel;
            UpdateDescription();
        }

        private void CommitSelection()
        {
            SelectedStyle = ((ComboItem)_styleBox.SelectedItem!).Value<PlayStyle>();
            SelectedTheme = Themes.All[((ComboItem)_themeBox.SelectedItem!).Value<int>()];
            VsComputer = _rbVsAi.Checked;
        }

        private void UpdateDescription()
        {
            var item = (ComboItem?)_styleBox.SelectedItem;
            if (item != null)
                _styleDesc.Text = StyleInfo.GetDescription(item.Value<PlayStyle>());
            _rbVsAi.Enabled = true;
        }

        private void PreviewPaint(object? sender, PaintEventArgs e)
        {
            var theme = Themes.All[((ComboItem)_themeBox.SelectedItem!).Value<int>()];
            var g = e.Graphics;
            int cell = 20;
            for (int r = 0; r < 3; r++)
                for (int c = 0; c < 8; c++)
                {
                    bool light = (r + c) % 2 == 0;
                    using var b = new SolidBrush(light ? theme.LightSquare : theme.DarkSquare);
                    g.FillRectangle(b, c * cell, r * cell, cell, cell);
                }
            using var f = new Font("Segoe UI Symbol", 16, FontStyle.Regular, GraphicsUnit.Pixel);
            using var wb = new SolidBrush(Color.White);
            using var bb = new SolidBrush(Color.Black);
            g.DrawString("♜", f, bb, 0, -2);
            g.DrawString("♕", f, bb, cell, -2);
            g.DrawString("♖", f, wb, 7 * cell, 2 * cell - 2);
            g.DrawString("♔", f, wb, 6 * cell, 2 * cell - 2);
        }

        private class ComboItem
        {
            private readonly object _value;
            public ComboItem(object value, string text) { _value = value; Text = text; }
            public string Text { get; }
            public T Value<T>() => (T)_value;
            public override string ToString() => Text;
        }
    }
}
