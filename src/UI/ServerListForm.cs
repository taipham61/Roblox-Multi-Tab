using RobloxAccountManager.Models;
using RobloxAccountManager.Services;
using RobloxAccountManager.UI.Controls;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RobloxAccountManager.UI
{
    public class ServerListForm : Form
    {
        private readonly DarkListView _list;
        private readonly Label _lblInfo;
        private readonly ModernButton _btnRefresh;
        private readonly ModernButton _btnNextPage;
        private readonly ModernButton _btnLowest;
        private readonly ModernButton _btnUseJob;
        private readonly ModernButton _btnJoinNow;
        private readonly Action<string, bool> _onSelectJobId;

        private long _placeId;
        private string _nextCursor = string.Empty;
        private readonly List<ServerInfo> _servers = new List<ServerInfo>();

        public ServerListForm(Action<string, bool> onSelectJobId)
        {
            _onSelectJobId = onSelectJobId;
            Size = new Size(520, 430);
            MinimumSize = new Size(440, 320);
            StartPosition = FormStartPosition.Manual;
            Font = new Font("Segoe UI", 9f);
            Padding = new Padding(10);

            var topCard = new ModernCardPanel { Dock = DockStyle.Top, Height = 46 };
            _btnRefresh = new ModernButton { Location = new Point(10, 8), Size = new Size(82, 30), Variant = ButtonVariant.SecondaryCyan };
            _btnNextPage = new ModernButton { Location = new Point(98, 8), Size = new Size(88, 30), Enabled = false, Variant = ButtonVariant.Neutral };
            _btnLowest = new ModernButton { Location = new Point(192, 8), Size = new Size(124, 30), Variant = ButtonVariant.Neutral };
            _lblInfo = new Label
            {
                Location = new Point(324, 14),
                Size = new Size(164, 20),
                TextAlign = ContentAlignment.MiddleRight,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                AutoEllipsis = true,
                Tag = "Muted"
            };

            _btnRefresh.Click += async (s, e) => await LoadServersAsync(reset: true, sortAsc: false);
            _btnNextPage.Click += async (s, e) => await LoadServersAsync(reset: false, sortAsc: false);
            _btnLowest.Click += async (s, e) => await LoadServersAsync(reset: true, sortAsc: true);
            topCard.Controls.AddRange(new Control[] { _btnRefresh, _btnNextPage, _btnLowest, _lblInfo });

            var listCard = new ModernCardPanel { Dock = DockStyle.Fill, Padding = new Padding(2) };
            _list = new DarkListView { Dock = DockStyle.Fill };
            _list.Columns.Add("", 248);
            _list.Columns.Add("", 82);
            _list.Columns.Add("", 70);
            _list.Columns.Add("", 70);
            _list.Resize += (s, e) => _list.StretchColumnToFill(0);
            _list.DoubleClick += (s, e) => SelectCurrent(joinImmediately: true);
            listCard.Controls.Add(_list);

            var spacerTop = new Panel { Dock = DockStyle.Top, Height = 8, Tag = "Transparent" };
            var spacerBot = new Panel { Dock = DockStyle.Bottom, Height = 8, Tag = "Transparent" };

            var bottomCard = new ModernCardPanel { Dock = DockStyle.Bottom, Height = 46 };
            _btnUseJob = new ModernButton { Location = new Point(10, 8), Size = new Size(118, 30), Variant = ButtonVariant.SecondaryCyan };
            _btnJoinNow = new ModernButton { Location = new Point(136, 8), Size = new Size(156, 30), Variant = ButtonVariant.PrimaryGradient, Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
            _btnUseJob.Click += (s, e) => SelectCurrent(joinImmediately: false);
            _btnJoinNow.Click += (s, e) => SelectCurrent(joinImmediately: true);
            bottomCard.Controls.AddRange(new Control[] { _btnUseJob, _btnJoinNow });

            Controls.Add(listCard);
            Controls.Add(spacerTop);
            Controls.Add(topCard);
            Controls.Add(spacerBot);
            Controls.Add(bottomCard);

            ApplyLanguage();
            FormClosing += (s, e) => { e.Cancel = true; Hide(); };
            Load += (s, e) => ThemeManager.ApplyTheme(this);
        }

        public void ApplyLanguage()
        {
            Text = L.T("server.title");
            _btnRefresh.Text = L.T("server.btn_refresh");
            _btnNextPage.Text = L.T("server.btn_next");
            _btnLowest.Text = L.T("server.btn_lowest");
            _list.Columns[0].Text = L.T("server.col_job");
            _list.Columns[1].Text = L.T("server.col_players");
            _list.Columns[2].Text = L.T("server.col_ping");
            _list.Columns[3].Text = L.T("server.col_fps");
            _btnUseJob.Text = L.T("server.btn_use_job");
            _btnJoinNow.Text = L.T("server.btn_join_now");
            if (_placeId > 0)
                _lblInfo.Text = $"Place ID: {_placeId}";
            else
                _lblInfo.Text = "Place ID: -";
        }

        public async void ShowForPlace(long placeId, Rectangle ownerBounds)
        {
            _placeId = placeId;
            _lblInfo.Text = $"Place ID: {placeId}";
            Location = new Point(ownerBounds.Right + 6, ownerBounds.Top);
            if (!Visible) Show();
            else BringToFront();
            ThemeManager.ApplyTheme(this);
            await LoadServersAsync(reset: true, sortAsc: false);
        }

        private async Task LoadServersAsync(bool reset, bool sortAsc)
        {
            if (_placeId <= 0)
            {
                _lblInfo.Text = L.T("server.invalid_place");
                return;
            }

            _btnRefresh.Enabled = false;
            _btnNextPage.Enabled = false;
            _btnLowest.Enabled = false;
            _lblInfo.Text = L.T("server.loading");

            string cursor = reset ? string.Empty : _nextCursor;
            var (servers, next, err) = await RobloxApiService.GetPublicServersAsync(_placeId, cursor, 100, sortAsc);

            if (!string.IsNullOrEmpty(err))
            {
                _lblInfo.Text = err;
            }
            else
            {
                if (reset)
                {
                    _servers.Clear();
                    _list.Items.Clear();
                }

                _servers.AddRange(servers);
                _nextCursor = next;

                _list.BeginUpdate();
                foreach (var sv in servers)
                {
                    var item = new ListViewItem(sv.Id);
                    item.SubItems.Add($"{sv.Playing}/{sv.MaxPlayers}");
                    item.SubItems.Add($"{sv.Ping} ms");
                    item.SubItems.Add($"{sv.Fps:0.0}");
                    item.Tag = sv.Id;
                    _list.Items.Add(item);
                }
                _list.EndUpdate();

                _lblInfo.Text = L.F("server.loaded_fmt", _servers.Count);
            }

            _btnRefresh.Enabled = true;
            _btnLowest.Enabled = true;
            _btnNextPage.Enabled = !string.IsNullOrEmpty(_nextCursor);
        }

        private void SelectCurrent(bool joinImmediately)
        {
            if (_list.SelectedItems.Count == 0) return;
            string jobId = _list.SelectedItems[0].Tag as string;
            if (!string.IsNullOrEmpty(jobId))
                _onSelectJobId?.Invoke(jobId, joinImmediately);
        }
    }
}
