using System;
using System.Linq;
using System.Text.RegularExpressions;
using SD  = System.Drawing;
using SWF = System.Windows.Forms;

namespace Passkey_Protector.UI
{
    /// <summary>
    /// Compact 4-digit PIN entry dialog built with WinForms (no WPF dependency here).
    /// Four separate digit boxes auto-advance, support backspace navigation and paste.
    /// Returns the entered PIN string or empty string if cancelled.
    /// </summary>
    public static class PinPromptDialog
    {
        public static string Show(string message, string lockedBy = "—", string bimId = "—")
        {
            using var form = new SWF.Form
            {
                Text              = "Passkey Protector — PIN Required",
                Width             = 420,
                Height            = 330,
                FormBorderStyle   = SWF.FormBorderStyle.FixedDialog,
                StartPosition     = SWF.FormStartPosition.CenterScreen,
                MaximizeBox       = false,
                MinimizeBox       = false,
                BackColor         = SD.Color.FromArgb(245, 247, 250),
                Font              = new SD.Font("Segoe UI", 9f)
            };

            // Header info panel
            var header = new SWF.Panel
            {
                Left = 20, Top = 14, Width = 360, Height = 56,
                BackColor   = SD.Color.FromArgb(235, 243, 254),
                BorderStyle = SWF.BorderStyle.FixedSingle
            };
            header.Controls.Add(new SWF.Label
            {
                Left = 10, Top = 8, AutoSize = true,
                Text = $"Locked by: {lockedBy}",
                Font = new SD.Font("Segoe UI", 9f, SD.FontStyle.Bold),
                ForeColor = SD.Color.FromArgb(18, 84, 235)
            });
            header.Controls.Add(new SWF.Label
            {
                Left = 10, Top = 30, AutoSize = true,
                Text = $"BIM ID: {bimId}",
                ForeColor = SD.Color.FromArgb(100, 116, 139)
            });
            form.Controls.Add(header);

            // Message label
            form.Controls.Add(new SWF.Label
            {
                Left = 20, Top = 80, Width = 360, Height = 36,
                Text = message, ForeColor = SD.Color.FromArgb(30, 41, 59)
            });

            // 4 digit boxes
            var boxes = new SWF.TextBox[4];
            for (int i = 0; i < 4; i++)
            {
                boxes[i] = new SWF.TextBox
                {
                    Left         = 70 + i * 62, Top = 124,
                    Width        = 52,           Height = 52,
                    Font         = new SD.Font("Segoe UI", 20f, SD.FontStyle.Bold),
                    TextAlign    = SWF.HorizontalAlignment.Center,
                    MaxLength    = 1,
                    PasswordChar = '●'
                };
                form.Controls.Add(boxes[i]);
            }

            // Forgot PIN link
            var linkForgot = new SWF.LinkLabel
            {
                Text      = "Forgot PIN? (Master Key Recovery)",
                Left      = 20, Top = 188, Width = 360, Height = 24,
                TextAlign = SD.ContentAlignment.MiddleCenter,
                Font      = new SD.Font("Segoe UI", 9.5f, SD.FontStyle.Bold),
                LinkColor = SD.Color.FromArgb(18, 84, 235),
                ActiveLinkColor = SD.Color.FromArgb(79, 70, 229)
            };
            linkForgot.LinkClicked += (_, _) =>
            {
                form.DialogResult = SWF.DialogResult.Retry;
                form.Close();
            };
            form.Controls.Add(linkForgot);

            var btnOk = new SWF.Button
            {
                Text         = "Authorize",
                Left         = 220, Top = 228, Width = 160, Height = 38,
                BackColor    = SD.Color.FromArgb(18, 84, 235),
                ForeColor    = SD.Color.White,
                FlatStyle    = SWF.FlatStyle.Flat,
                Font         = new SD.Font("Segoe UI", 9.5f, SD.FontStyle.Bold),
                Enabled      = false,
                DialogResult = SWF.DialogResult.OK
            };
            btnOk.FlatAppearance.BorderSize = 0;

            var btnCancel = new SWF.Button
            {
                Text         = "Cancel",
                Left         = 20, Top = 228, Width = 110, Height = 38,
                FlatStyle    = SWF.FlatStyle.Flat,
                DialogResult = SWF.DialogResult.Cancel
            };

            form.Controls.Add(btnOk);
            form.Controls.Add(btnCancel);
            form.AcceptButton = btnOk;
            form.CancelButton = btnCancel;

            void Validate()
            {
                string pin = string.Concat(boxes.Select(b => b.Text));
                btnOk.Enabled = pin.Length == 4 && pin.All(char.IsDigit);
            }

            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                boxes[i].KeyPress += (s, e) =>
                {
                    if (!char.IsDigit(e.KeyChar) && e.KeyChar != (char)8) e.Handled = true;
                };
                boxes[i].TextChanged += (s, e) =>
                {
                    if (boxes[idx].Text.Length == 1 && idx < 3) boxes[idx + 1].Focus();
                    Validate();
                };
                boxes[i].KeyDown += (s, e) =>
                {
                    if (e.KeyCode == SWF.Keys.Back && string.IsNullOrEmpty(boxes[idx].Text) && idx > 0)
                    {
                        boxes[idx - 1].Focus();
                        boxes[idx - 1].Clear();
                        e.Handled = true;
                    }
                    if (e.Control && e.KeyCode == SWF.Keys.V && SWF.Clipboard.ContainsText())
                    {
                        string clean = Regex.Replace(SWF.Clipboard.GetText(), "[^0-9]", "");
                        if (clean.Length >= 4)
                        {
                            for (int k = 0; k < 4; k++) boxes[k].Text = clean[k].ToString();
                            boxes[3].Focus(); Validate(); e.Handled = true;
                        }
                    }
                };
            }

            form.Shown += (_, _) => boxes[0].Focus();

            var res = form.ShowDialog();
            if (res == SWF.DialogResult.Retry) return "FORGOT_PIN";
            return res == SWF.DialogResult.OK
                ? string.Concat(boxes.Select(b => b.Text))
                : string.Empty;
        }
    }
}
