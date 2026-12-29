using RobloxAccountManager.Models;
using RobloxAccountManager.Services;
using RobloxAccountManager.UI.Controls;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace RobloxAccountManager.UI
{
    public class ImportCookieForm : Form
    {
        private readonly ModernTextBox _cookieBox;
        private readonly ModernButton _importBtn;
        private readonly Label _statusLabel;
        private readonly Action<Account> _onAccountAdded;

        public ImportCookieForm(Action<Account> onAccountAdded)
        {
            _onAccountAdded = onAccountAdded;
            Text = L.T("cookie.title");
            Size = new Size(540, 340);
            MinimumSize = new Size(440, 270);
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Segoe UI", 9f);

            var card = new ModernCardPanel
            {
                Location = new Point(12, 12),
                Size = new Size(500, 278),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
            };

            var lblGuide = new Label
            {
                Text = L.T("cookie.guide"),
                Location = new Point(14, 12),
                Size = new Size(472, 34),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                Tag = "Muted"
            };
            card.Controls.Add(lblGuide);

            _cookieBox = new ModernTextBox(multiline: true)
            {
                Location = new Point(14, 52),
                Size = new Size(472, 174),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
            };
            card.Controls.Add(_cookieBox);

            _statusLabel = new Label
            {
                Text = L.T("cookie.ready"),
                Location = new Point(14, 240),
                Size = new Size(320, 22),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                Tag = "Muted"
            };
            card.Controls.Add(_statusLabel);

            _importBtn = new ModernButton
            {
                Text = L.T("cookie.btn_import"),
                Location = new Point(342, 234),
                Size = new Size(144, 32),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
                Variant = ButtonVariant.PrimaryGradient,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold)
            };
            _importBtn.Click += async (s, e) => await DoImportAsync();
            card.Controls.Add(_importBtn);

            Controls.Add(card);
            Load += (s, e) => ThemeManager.ApplyTheme(this);
        }

        private async System.Threading.Tasks.Task DoImportAsync()
        {
            List<string> tokens = RobloxApiService.ExtractAllTokensFromText(_cookieBox.Text);
            if (tokens.Count == 0)
            {
                MessageBox.Show(L.T("cookie.none_found"), L.T("cookie.title"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _importBtn.Enabled = false;
            var log = new StringBuilder();
            int okCount = 0;

            for (int i = 0; i < tokens.Count; i++)
            {
                _statusLabel.Text = L.F("cookie.checking_fmt", i + 1, tokens.Count);
                var (ok, uid, uname, display, err) = await RobloxApiService.ValidateCookieAsync(tokens[i]);
                if (ok)
                {
                    var acc = new Account
                    {
                        UserId = uid,
                        Username = uname,
                        DisplayName = display,
                        SecurityToken = tokens[i],
                        LastUsed = DateTime.Now
                    };
                    acc.EnsureBrowserTrackerId();
                    _onAccountAdded?.Invoke(acc);
                    log.AppendLine(L.F("cookie.log_ok_fmt", uname, uid));
                    okCount++;
                }
                else
                {
                    log.AppendLine(L.F("cookie.log_err_fmt", err));
                }
            }

            _cookieBox.Text = log.ToString();
            _statusLabel.Text = L.F("cookie.done_fmt", okCount, tokens.Count);
            _importBtn.Enabled = true;
        }
    }
}
