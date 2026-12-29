using RobloxAccountManager.Services;
using RobloxAccountManager.UI.Controls;
using System.Drawing;
using System.Windows.Forms;

namespace RobloxAccountManager.UI
{
    public class PasswordDialog : Form
    {
        private readonly ModernTextBox _pwdBox;
        private readonly ModernTextBox _confirmBox;
        private readonly bool _requireConfirm;

        public string EnteredPassword => _pwdBox.Text;

        public PasswordDialog(string title, string message, bool requireConfirm = false)
        {
            _requireConfirm = requireConfirm;
            Text = title;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(372, requireConfirm ? 206 : 162);
            Font = new Font("Segoe UI", 9f);

            var card = new ModernCardPanel
            {
                Location = new Point(12, 12),
                Size = new Size(348, requireConfirm ? 182 : 138)
            };

            var lbl = new Label { Text = message, Location = new Point(14, 12), Size = new Size(320, 34), Tag = "Muted" };
            card.Controls.Add(lbl);

            var lblPwd = new Label { Text = L.T("pwd.lbl_password"), Location = new Point(14, 57), AutoSize = true };
            card.Controls.Add(lblPwd);

            _pwdBox = new ModernTextBox { Location = new Point(96, 52), Size = new Size(238, 28), UseSystemPasswordChar = true };
            card.Controls.Add(_pwdBox);

            if (requireConfirm)
            {
                var lblConfirm = new Label { Text = L.T("pwd.lbl_confirm"), Location = new Point(14, 95), AutoSize = true };
                card.Controls.Add(lblConfirm);
                _confirmBox = new ModernTextBox { Location = new Point(96, 90), Size = new Size(238, 28), UseSystemPasswordChar = true };
                card.Controls.Add(_confirmBox);
            }

            int btnY = requireConfirm ? 138 : 94;
            var btnOk = new ModernButton
            {
                Text = L.T("pwd.btn_confirm"),
                Location = new Point(158, btnY),
                Size = new Size(88, 30),
                Variant = ButtonVariant.PrimaryGradient,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold)
            };
            var btnCancel = new ModernButton
            {
                Text = L.T("common.cancel"),
                Location = new Point(254, btnY),
                Size = new Size(80, 30),
                DialogResult = DialogResult.Cancel,
                Variant = ButtonVariant.Neutral
            };

            btnOk.Click += (s, e) =>
            {
                if (_requireConfirm)
                {
                    if (_pwdBox.Text.Length < 4)
                    {
                        MessageBox.Show(L.T("pwd.err_short"), L.T("settings.sec_title"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    if (_pwdBox.Text != _confirmBox.Text)
                    {
                        MessageBox.Show(L.T("pwd.err_mismatch"), L.T("settings.sec_title"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                }
                DialogResult = DialogResult.OK;
                Close();
            };

            card.Controls.Add(btnOk);
            card.Controls.Add(btnCancel);
            Controls.Add(card);
            AcceptButton = btnOk;
            CancelButton = btnCancel;
            Load += (s, e) => { ThemeManager.ApplyTheme(this); _pwdBox.InnerTextBox.Focus(); };
        }
    }
}
