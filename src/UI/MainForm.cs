using RobloxAccountManager.Models;
using RobloxAccountManager.Services;
using RobloxAccountManager.UI.Controls;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RobloxAccountManager.UI
{
    public class MainForm : Form
    {
        private readonly AppSettings _settings;
        private readonly List<Account> _accounts;
        private string _masterPassword;

        private readonly Panel _headerPanel;
        private readonly ModernButton _btnUpdateAvailable;
        private readonly ModernButton _btnOptimize;
        private readonly ModernButton _btnTheme;
        private readonly ModernButton _btnSettings;
        private readonly DiscordIconButton _btnDiscord;

        private readonly ModernCardPanel _accountsCard;
        private readonly Label _lblAccountsHeader;
        private readonly Label _lblAccountsCount;
        private readonly ModernTextBox _txtSearch;
        private readonly DarkListView _accountList;
        private readonly ModernDropdownButton _btnAdd;
        private readonly ModernButton _btnRemove;
        private readonly CheckBox _chkHideNames;
        private readonly ModernDropdownButton _btnMultiTab;

        private readonly ModernCardPanel _launcherCard;
        private readonly Label _lblLauncherHeader;
        private readonly Label _lblGameName;
        private readonly Label _lblPlaceId;
        private readonly Label _lblJobId;
        private readonly ModernTextBox _txtPlaceId;
        private readonly ModernButton _btnShuffle;
        private readonly ModernTextBox _txtJobId;
        private readonly ModernButton _btnSavePlace;
        private readonly ModernButton _btnJoin;
        private readonly ModernButton _btnServerList;
        private readonly Label _lblFollow;
        private readonly ModernTextBox _txtFollowUser;
        private readonly ModernButton _btnFollow;

        private readonly ModernCardPanel _detailsCard;
        private readonly Label _lblDetailsHeader;
        private readonly ModernTextBox _txtAlias;
        private readonly ModernButton _btnSetAlias;
        private readonly ModernTextBox _txtDescription;
        private readonly ModernButton _btnSaveDesc;
        private readonly ModernButton _btnArrangeGrid;
        private readonly Panel _founderPanel;

        private readonly ContextMenuStrip _accountMenu;
        private readonly ContextMenuStrip _addMenu;
        private readonly ContextMenuStrip _multiMenu;

        private ToolStripMenuItem _mAppLogin, _mAppImport, _mCookie, _mWeb;
        private ToolStripMenuItem _mMultiToggle, _mUnlockNow, _mDirect, _mLockCookiesToggle, _mMaxAltsToggle, _mAntiAfkToggle, _mAutoRelaunchToggle, _mRenameWinToggle, _mClearWatchlist, _mGrid, _mCascade, _mAfkTiles, _mRestoreBorders, _mTrimRam, _mDeepRam, _mMin, _mCloseAll;
        private ToolStripMenuItem _mCtxJoin, _mCtxExpandWin, _mCtxOpenApp, _mCtxMoveGroup, _mCtxToggleGroup, _mCtxRefresh, _mCtxRobux, _mCtxCopyUser, _mCtxCopyId, _mCtxCopyCookie, _mCtxDelete;

        private string _availableUpdateUrl = UpdateCheckerService.ReleasesPageUrl;
        private string _availableUpdateVersion = string.Empty;

        private readonly ToolTip _toolTip = new ToolTip();
        private readonly System.Windows.Forms.Timer _placeDebounceTimer;
        private readonly System.Windows.Forms.Timer _statusTimer;
        private readonly System.Windows.Forms.Timer _presenceTimer;

        private ServerListForm _serverListForm;
        private CancellationTokenSource _launchCts;
        private CancellationTokenSource _loginCts;
        private bool _isLaunching;
        private bool _placeResolved;
        private string _resolvedPlaceName = string.Empty;

        private readonly Font _brandFont = new Font("Segoe UI", 12.5f, FontStyle.Bold);
        private readonly Font _badgeFont = new Font("Segoe UI", 7.2f, FontStyle.Bold);
        private readonly Font _pillFont = new Font("Segoe UI", 8.2f, FontStyle.Bold);
        private readonly Font _cardTitleFont = new Font("Segoe UI", 9.8f, FontStyle.Bold);
        private readonly Font _founderFont = new Font("Segoe UI", 8.5f, FontStyle.Regular);
        private readonly Font _founderNameFont = new Font("Segoe UI", 8.5f, FontStyle.Bold);

        public MainForm(AppSettings settings, List<Account> accounts, string masterPassword)
        {
            _settings = settings ?? new AppSettings();
            _accounts = accounts ?? new List<Account>();
            _masterPassword = masterPassword;
            L.SetLanguage(_settings.Language);
            ThemeManager.CurrentSettings = _settings;

            ClientSize = new Size(960, 560);
            MinimumSize = new Size(880, 500);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9f);
            DoubleBuffered = true;
            AllowDrop = true;

            _addMenu = BuildAddMenu();
            _multiMenu = BuildMultiTabMenu();
            _accountMenu = BuildAccountContextMenu();

            // --- TOP BRAND HEADER ---
            _headerPanel = new HeaderBarPanel(this)
            {
                Dock = DockStyle.Top,
                Size = new Size(960, 56),
                Tag = "Header"
            };
            _btnUpdateAvailable = new ModernButton
            {
                Location = new Point(562, 13),
                Size = new Size(86, 30),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Variant = ButtonVariant.PrimaryGradient,
                Font = new Font("Segoe UI", 8.2f, FontStyle.Bold),
                Visible = false
            };
            _btnUpdateAvailable.Click += (s, e) =>
            {
                try { Process.Start(new ProcessStartInfo(_availableUpdateUrl) { UseShellExecute = true }); }
                catch { }
            };

            _btnOptimize = new ModernButton
            {
                Location = new Point(656, 13),
                Size = new Size(76, 30),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Variant = ButtonVariant.SecondaryCyan,
                Font = new Font("Segoe UI", 8.6f, FontStyle.Bold)
            };
            _btnOptimize.Click += (s, e) =>
            {
                using var f = new OptimizerForm(_settings, () => UpdateStatusBar());
                f.ShowDialog(this);
            };

            _btnTheme = new ModernButton
            {
                Location = new Point(740, 13),
                Size = new Size(82, 30),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Variant = ButtonVariant.Neutral
            };
            _btnTheme.Click += (s, e) =>
            {
                using var f = new ThemeEditorForm(_settings, ApplyAllThemes);
                f.ShowDialog(this);
            };

            _btnSettings = new ModernButton
            {
                Location = new Point(830, 13),
                Size = new Size(76, 30),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Variant = ButtonVariant.Neutral
            };
            _btnSettings.Click += (s, e) =>
            {
                using var f = new SettingsForm(_settings, _accounts, _masterPassword, np => _masterPassword = np, () =>
                {
                    ApplyAllThemes();
                    UpdateStatusBar();
                }, ApplyLanguage);
                f.ShowDialog(this);
            };

            _btnDiscord = new DiscordIconButton
            {
                Location = new Point(914, 13),
                Size = new Size(34, 30),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            _btnDiscord.Click += (s, e) =>
            {
                try { Process.Start(new ProcessStartInfo("https://discord.gg/jUEsaDuWmR") { UseShellExecute = true }); }
                catch { }
            };

            _headerPanel.Controls.Add(_btnUpdateAvailable);
            _headerPanel.Controls.Add(_btnOptimize);
            _headerPanel.Controls.Add(_btnTheme);
            _headerPanel.Controls.Add(_btnSettings);
            _headerPanel.Controls.Add(_btnDiscord);
            Controls.Add(_headerPanel);

            // --- LEFT CARD: ACCOUNTS ---
            _accountsCard = new ModernCardPanel
            {
                Location = new Point(12, 68),
                Size = new Size(572, 460),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
            };

            _lblAccountsHeader = new Label
            {
                Location = new Point(14, 13),
                AutoSize = true,
                Font = _cardTitleFont
            };
            _lblAccountsCount = new Label
            {
                Location = new Point(86, 15),
                AutoSize = true,
                Tag = "Muted",
                Font = new Font("Segoe UI", 8.8f, FontStyle.Regular)
            };

            _txtSearch = new ModernTextBox
            {
                Location = new Point(342, 9),
                Size = new Size(216, 28),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            _txtSearch.TextChanged += (s, e) => RefreshAccountList();

            var listDivider = new Panel
            {
                Location = new Point(1, 44),
                Size = new Size(570, 1),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                Tag = "KeepBack"
            };
            listDivider.Paint += (s, e) =>
            {
                using var p = new Pen(ThemeManager.Border);
                e.Graphics.DrawLine(p, 0, 0, listDivider.Width, 0);
            };

            _accountList = new DarkListView
            {
                Location = new Point(2, 45),
                Size = new Size(568, 360),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                EnableStatusDot = true,
                StatusColumnIndex = 3,
                ContextMenuStrip = _accountMenu,
                ShowGroups = _settings.ShowGroups,
                AllowDrop = true
            };
            _accountList.Columns.Add("", _settings.HideUsernames ? 0 : 155);
            _accountList.Columns.Add("", 110);
            _accountList.Columns.Add("", 188);
            _accountList.Columns.Add("", 113);
            _accountList.Resize += (s, e) => _accountList.StretchColumnToFill(2);
            _accountList.SelectedIndexChanged += AccountList_SelectedIndexChanged;
            _accountList.DragEnter += AccountList_DragEnter;
            _accountList.DragDrop += AccountList_DragDrop;

            var bottomDivider = new Panel
            {
                Location = new Point(1, 406),
                Size = new Size(570, 1),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                Tag = "KeepBack"
            };
            bottomDivider.Paint += (s, e) =>
            {
                using var p = new Pen(ThemeManager.Border);
                e.Graphics.DrawLine(p, 0, 0, bottomDivider.Width, 0);
            };

            _btnAdd = new ModernDropdownButton
            {
                Location = new Point(12, 417),
                Size = new Size(154, 32),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left,
                Variant = ButtonVariant.SecondaryCyan,
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
                Menu = _addMenu
            };
            _btnAdd.Click += async (s, e) => await HandleSmartAddClickAsync();

            _btnRemove = new ModernButton
            {
                Location = new Point(174, 417),
                Size = new Size(80, 32),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left,
                Variant = ButtonVariant.Danger
            };
            _btnRemove.Click += (s, e) => RemoveSelectedAccounts();

            _chkHideNames = new CheckBox
            {
                Location = new Point(266, 424),
                AutoSize = true,
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left,
                Checked = _settings.HideUsernames
            };
            _chkHideNames.CheckedChanged += (s, e) =>
            {
                _settings.HideUsernames = _chkHideNames.Checked;
                _accountList.Columns[0].Width = _settings.HideUsernames ? 0 : 155;
                _accountList.StretchColumnToFill(2);
                StorageService.SaveSettings(_settings);
            };

            _btnMultiTab = new ModernDropdownButton
            {
                Location = new Point(438, 417),
                Size = new Size(122, 32),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
                Variant = ButtonVariant.SecondaryCyan,
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
                Menu = _multiMenu,
                OpenMenuOnWholeClick = true
            };

            _accountsCard.Controls.AddRange(new Control[]
            {
                _lblAccountsHeader, _lblAccountsCount, _txtSearch,
                listDivider, _accountList, bottomDivider,
                _btnAdd, _btnRemove, _chkHideNames, _btnMultiTab
            });
            Controls.Add(_accountsCard);

            // --- RIGHT CARD 1: GAME LAUNCHER ---
            _launcherCard = new ModernCardPanel
            {
                Location = new Point(596, 68),
                Size = new Size(352, 222),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };

            _lblLauncherHeader = new Label
            {
                Location = new Point(14, 12),
                AutoSize = true,
                Font = _cardTitleFont
            };
            _lblGameName = new Label
            {
                Location = new Point(156, 15),
                Size = new Size(182, 18),
                TextAlign = ContentAlignment.MiddleRight,
                AutoEllipsis = true,
                Tag = "Muted"
            };

            _lblPlaceId = new Label { Location = new Point(14, 46), AutoSize = true, Tag = "Muted", Font = new Font("Segoe UI", 8.2f, FontStyle.Bold), UseMnemonic = false };
            _lblJobId = new Label { Location = new Point(160, 46), AutoSize = true, Tag = "Muted", Font = new Font("Segoe UI", 8.2f, FontStyle.Bold), UseMnemonic = false };

            _txtPlaceId = new ModernTextBox { Location = new Point(14, 65), Size = new Size(92, 28), Text = _settings.LastPlaceId };
            _txtPlaceId.TextChanged += (s, e) => { _placeDebounceTimer.Stop(); _placeDebounceTimer.Start(); };

            _btnShuffle = new ModernButton { Location = new Point(110, 65), Size = new Size(44, 28), Font = new Font("Segoe UI", 8f, FontStyle.Bold) };
            _btnShuffle.Click += (s, e) =>
            {
                _settings.ShuffleServer = !_settings.ShuffleServer;
                UpdateShuffleVisual();
                StorageService.SaveSettings(_settings);
            };

            _txtJobId = new ModernTextBox { Location = new Point(160, 65), Size = new Size(124, 28), Text = _settings.LastJobId };

            _btnSavePlace = new ModernButton { Location = new Point(288, 65), Size = new Size(50, 28) };
            _btnSavePlace.Click += (s, e) => SavePlaceToSelectedAccounts();

            _btnJoin = new ModernButton
            {
                Location = new Point(14, 106),
                Size = new Size(206, 36),
                Variant = ButtonVariant.PrimaryGradient,
                Font = new Font("Segoe UI", 9.6f, FontStyle.Bold)
            };
            _btnJoin.Click += async (s, e) => await HandleJoinClickAsync();

            _btnServerList = new ModernButton
            {
                Location = new Point(228, 106),
                Size = new Size(110, 36),
                Variant = ButtonVariant.SecondaryCyan,
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold)
            };
            _btnServerList.Click += (s, e) => OpenServerList();

            _lblFollow = new Label { Location = new Point(14, 156), AutoSize = true, Tag = "Muted", Font = new Font("Segoe UI", 8.2f, FontStyle.Bold) };
            _txtFollowUser = new ModernTextBox { Location = new Point(14, 175), Size = new Size(232, 28), Text = _settings.LastFollowUsername };
            _btnFollow = new ModernButton { Location = new Point(254, 175), Size = new Size(84, 28), Variant = ButtonVariant.Neutral };
            _btnFollow.Click += async (s, e) => await HandleFollowClickAsync();

            _launcherCard.Controls.AddRange(new Control[]
            {
                _lblLauncherHeader, _lblGameName,
                _lblPlaceId, _lblJobId, _txtPlaceId, _btnShuffle, _txtJobId, _btnSavePlace,
                _btnJoin, _btnServerList,
                _lblFollow, _txtFollowUser, _btnFollow
            });
            Controls.Add(_launcherCard);

            // --- RIGHT CARD 2: ACCOUNT DETAILS & WINDOWS ---
            _detailsCard = new ModernCardPanel
            {
                Location = new Point(596, 302),
                Size = new Size(352, 226),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Right
            };

            _lblDetailsHeader = new Label
            {
                Location = new Point(14, 12),
                AutoSize = true,
                Font = _cardTitleFont,
                UseMnemonic = false
            };

            _txtAlias = new ModernTextBox { Location = new Point(14, 42), Size = new Size(222, 28) };
            _btnSetAlias = new ModernButton { Location = new Point(244, 42), Size = new Size(94, 28), Variant = ButtonVariant.Neutral };
            _btnSetAlias.Click += (s, e) => ApplyAliasToSelected();

            _txtDescription = new ModernTextBox(multiline: true)
            {
                Location = new Point(14, 80),
                Size = new Size(324, 96),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
            };

            _btnSaveDesc = new ModernButton
            {
                Location = new Point(14, 185),
                Size = new Size(158, 30),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left,
                Variant = ButtonVariant.Neutral
            };
            _btnSaveDesc.Click += (s, e) => ApplyDescriptionToSelected();

            _btnArrangeGrid = new ModernButton
            {
                Location = new Point(180, 185),
                Size = new Size(158, 30),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
                Variant = ButtonVariant.SecondaryCyan
            };
            _btnArrangeGrid.Click += (s, e) => ArrangeGridWithFeedback();

            _detailsCard.Controls.AddRange(new Control[]
            {
                _lblDetailsHeader, _txtAlias, _btnSetAlias, _txtDescription, _btnSaveDesc, _btnArrangeGrid
            });
            Controls.Add(_detailsCard);

            // --- FOOTER FOUNDER CREDIT (Bottom-Right) ---
            _founderPanel = new Panel
            {
                Location = new Point(596, 533),
                Size = new Size(352, 22),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
                Tag = "Transparent"
            };
            _founderPanel.Paint += (s, e) =>
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                string label = L.T("main.founder_label") + " ";
                const string founder = "taipham618";
                var flags = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter;
                Size szName = TextRenderer.MeasureText(g, founder, _founderNameFont, Size.Empty, flags);
                Size szLabel = TextRenderer.MeasureText(g, label, _founderFont, Size.Empty, flags);
                int totalW = szLabel.Width + szName.Width;
                int x = Math.Max(0, _founderPanel.Width - 4 - totalW);
                Color nameColor = ThemeManager.CurrentSettings.IsDarkMode ? ThemeManager.AccentSecondary : ThemeManager.AccentBlue;
                TextRenderer.DrawText(g, label, _founderFont, new Rectangle(x, 0, szLabel.Width + 2, _founderPanel.Height), ThemeManager.MutedForeground, flags);
                TextRenderer.DrawText(g, founder, _founderNameFont, new Rectangle(x + szLabel.Width, 0, szName.Width + 2, _founderPanel.Height), nameColor, flags);
            };
            Controls.Add(_founderPanel);

            // Timers
            _placeDebounceTimer = new System.Windows.Forms.Timer { Interval = 500 };
            _placeDebounceTimer.Tick += async (s, e) =>
            {
                _placeDebounceTimer.Stop();
                await ResolvePlaceNameAsync();
            };

            _statusTimer = new System.Windows.Forms.Timer { Interval = 2000, Enabled = true };
            _statusTimer.Tick += (s, e) => UpdateStatusBar();

            _presenceTimer = new System.Windows.Forms.Timer { Interval = 60000, Enabled = true };
            _presenceTimer.Tick += async (s, e) => await RefreshPresenceAsync();

            ApplyLanguage();

            Load += MainForm_Load;
            FormClosing += MainForm_FormClosing;
            Resize += (s, e) =>
            {
                if (!IsDisposed && WindowState == FormWindowState.Minimized)
                {
                    try { GameOptimizerService.TrimProcessRam(Process.GetCurrentProcess().Id); }
                    catch { }
                }
            };
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _brandFont?.Dispose();
                _badgeFont?.Dispose();
                _pillFont?.Dispose();
                _cardTitleFont?.Dispose();
                _founderFont?.Dispose();
                _founderNameFont?.Dispose();
                _toolTip?.Dispose();
            }
            base.Dispose(disposing);
        }

        private class HeaderBarPanel : Panel
        {
            private readonly MainForm _owner;
            public HeaderBarPanel(MainForm owner)
            {
                _owner = owner;
                DoubleBuffered = true;
                ResizeRedraw = true;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;

                using (var bg = new SolidBrush(ThemeManager.HeaderBg))
                    g.FillRectangle(bg, ClientRectangle);

                // Bottom 2px gradient accent line matching logo (Coral -> Orange -> Cyan)
                Rectangle lineRect = new Rectangle(0, Height - 2, Math.Max(1, Width), 2);
                using (var grad = new LinearGradientBrush(lineRect, ThemeManager.AccentCoral, ThemeManager.AccentSecondary, LinearGradientMode.Horizontal))
                {
                    var cb = new ColorBlend
                    {
                        Positions = new[] { 0f, 0.48f, 1f },
                        Colors = new[] { ThemeManager.AccentCoral, ThemeManager.Accent, ThemeManager.AccentSecondary }
                    };
                    grad.InterpolationColors = cb;
                    g.FillRectangle(grad, lineRect);
                }

                // Emblem
                if (ThemeManager.LogoEmblem != null)
                {
                    g.DrawImage(ThemeManager.LogoEmblem, new Rectangle(14, 10, 36, 36));
                }

                // Wordmark: ROBLOX  MULTI-TAB  [x64]
                int tx = 59;
                int ty = 16;
                var flags = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;
                Size sRoblox = TextRenderer.MeasureText(g, "ROBLOX ", _owner._brandFont, Size.Empty, flags);
                Size sMulti = TextRenderer.MeasureText(g, "MULTI-", _owner._brandFont, Size.Empty, flags);
                Size sTab = TextRenderer.MeasureText(g, "TAB", _owner._brandFont, Size.Empty, flags);

                TextRenderer.DrawText(g, "ROBLOX ", _owner._brandFont, new Point(tx, ty), ThemeManager.Foreground, flags);
                TextRenderer.DrawText(g, "MULTI-", _owner._brandFont, new Point(tx + sRoblox.Width, ty), ThemeManager.AccentOrangeWarm, flags);
                TextRenderer.DrawText(g, "TAB", _owner._brandFont, new Point(tx + sRoblox.Width + sMulti.Width, ty), ThemeManager.AccentSecondary, flags);

                // v1.1.1 x64 pill badge
                int bx = tx + sRoblox.Width + sMulti.Width + sTab.Width + 8;
                Rectangle badgeRect = new Rectangle(bx, 19, 64, 18);
                using (var bp = ThemeManager.CreateRoundedRectPath(badgeRect, 5))
                using (var bb = new SolidBrush(ThemeManager.CyanTintBg))
                using (var bpen = new Pen(Color.FromArgb(140, ThemeManager.AccentSecondary), 1f))
                {
                    g.FillPath(bb, bp);
                    g.DrawPath(bpen, bp);
                }
                TextRenderer.DrawText(g, "v1.1.1 x64", _owner._badgeFont, badgeRect,
                    ThemeManager.CurrentSettings.IsDarkMode ? ThemeManager.AccentSecondary : ThemeManager.AccentBlue,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);

                // Live status pills (drawn right-to-left before Optimize / Update button)
                int rightEdge = (_owner._btnUpdateAvailable.Visible ? _owner._btnUpdateAvailable.Left : _owner._btnOptimize.Left) - 10;
                int brandEnd = badgeRect.Right + 14;

                bool multiOn = MultiInstanceService.IsEnabled;
                bool lockOn = MultiInstanceService.IsCookiesLocked;
                int tabs = _owner._cachedTabCount;

                string pTabs = L.F("main.pill_tabs_fmt", tabs);
                string pLock = L.F("main.pill_lock_fmt", lockOn ? L.T("common.on") : L.T("common.off"));
                string pMulti = L.F("main.pill_multi_fmt", multiOn ? L.T("common.on") : L.T("common.off"));

                rightEdge = DrawPill(g, rightEdge, brandEnd, pTabs, false, ThemeManager.AccentSecondary, ThemeManager.MutedForeground, ThemeManager.Border);
                rightEdge = DrawPill(g, rightEdge, brandEnd, pLock, false,
                    lockOn ? ThemeManager.AccentSecondary : ThemeManager.MutedForeground,
                    lockOn ? ThemeManager.Foreground : ThemeManager.MutedForeground,
                    lockOn ? Color.FromArgb(100, ThemeManager.AccentSecondary) : ThemeManager.Border);
                DrawPill(g, rightEdge, brandEnd, pMulti, true,
                    multiOn ? ThemeManager.StatusGreen : ThemeManager.StatusRed,
                    multiOn ? ThemeManager.StatusGreen : ThemeManager.StatusRed,
                    Color.FromArgb(120, multiOn ? ThemeManager.StatusGreen : ThemeManager.StatusRed));
            }

            private int DrawPill(Graphics g, int rightEdge, int minLeft, string text, bool withDot, Color dotColor, Color textColor, Color borderColor)
            {
                Size sz = TextRenderer.MeasureText(g, text, _owner._pillFont, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                int padX = 10;
                int dotSpace = withDot ? 13 : 0;
                int w = sz.Width + padX * 2 + dotSpace;
                int h = 26;
                int x = rightEdge - w;
                if (x < minLeft) return rightEdge;

                int y = (Height - 2 - h) / 2;
                Rectangle rect = new Rectangle(x, y, w, h);
                Color fill = ThemeManager.CurrentSettings.IsDarkMode
                    ? Color.FromArgb(24, 30, 44)
                    : Color.FromArgb(241, 245, 249);
                using (var path = ThemeManager.CreateRoundedRectPath(rect, 13))
                using (var b = new SolidBrush(fill))
                using (var p = new Pen(borderColor, 1f))
                {
                    g.FillPath(b, path);
                    g.DrawPath(p, path);
                }

                int textX = x + padX;
                if (withDot)
                {
                    using (var glow = new SolidBrush(Color.FromArgb(55, dotColor)))
                        g.FillEllipse(glow, textX - 2, y + 7, 12, 12);
                    using (var db = new SolidBrush(dotColor))
                        g.FillEllipse(db, textX, y + 9, 8, 8);
                    textX += dotSpace;
                }

                Rectangle tr = new Rectangle(textX, y, sz.Width + 2, h);
                TextRenderer.DrawText(g, text, _owner._pillFont, tr, textColor,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);

                return x - 8;
            }
        }

        private ContextMenuStrip BuildAddMenu()
        {
            var menu = new ContextMenuStrip();
            _mAppLogin = new ToolStripMenuItem();
            _mAppImport = new ToolStripMenuItem();
            _mCookie = new ToolStripMenuItem();
            _mWeb = new ToolStripMenuItem();

            _mAppLogin.Click += async (s, e) => await StartRobloxAppLoginAsync();
            _mAppImport.Click += async (s, e) => await ImportExistingFromAppAsync();
            _mCookie.Click += (s, e) => OpenImportCookieForm();
            _mWeb.Click += (s, e) => OpenWebLoginInBrowser();

            menu.Items.AddRange(new ToolStripItem[] { _mAppLogin, _mAppImport, new ToolStripSeparator(), _mCookie, _mWeb });
            return menu;
        }

        private ContextMenuStrip BuildMultiTabMenu()
        {
            var menu = new ContextMenuStrip { Tag = "CheckMenu" };
            _mMultiToggle = new ToolStripMenuItem { CheckOnClick = false, Tag = "Toggle" };
            _mUnlockNow = new ToolStripMenuItem();
            _mDirect = new ToolStripMenuItem { CheckOnClick = false, Tag = "Toggle" };
            _mLockCookiesToggle = new ToolStripMenuItem { CheckOnClick = false, Tag = "Toggle" };
            _mMaxAltsToggle = new ToolStripMenuItem { CheckOnClick = false, Tag = "Toggle" };
            _mAntiAfkToggle = new ToolStripMenuItem { CheckOnClick = false, Tag = "Toggle" };
            _mAutoRelaunchToggle = new ToolStripMenuItem { CheckOnClick = false, Tag = "Toggle" };
            _mRenameWinToggle = new ToolStripMenuItem { CheckOnClick = false, Tag = "Toggle" };
            _mClearWatchlist = new ToolStripMenuItem();
            _mGrid = new ToolStripMenuItem();
            _mCascade = new ToolStripMenuItem();
            _mAfkTiles = new ToolStripMenuItem();
            _mRestoreBorders = new ToolStripMenuItem();
            _mTrimRam = new ToolStripMenuItem();
            _mDeepRam = new ToolStripMenuItem();
            _mMin = new ToolStripMenuItem();
            _mCloseAll = new ToolStripMenuItem();

            menu.Opening += (s, e) =>
            {
                _mMultiToggle.Checked = _settings.EnableMultiRoblox;
                _mDirect.Checked = _settings.DirectJoin;
                _mLockCookiesToggle.Checked = _settings.LockCookiesFile;
                _mMaxAltsToggle.Checked = _settings.EnableMaxAlts;
                _mAntiAfkToggle.Checked = _settings.EnableAntiAfk;
                _mAutoRelaunchToggle.Checked = _settings.EnableAutoRelaunch;
                _mRenameWinToggle.Checked = _settings.RenameWindowsToAccount;
                _mClearWatchlist.Text = L.F("multi.menu_clear_watch_fmt", AfkAutomationService.TrackedSessionCount);
                _mAfkTiles.Text = L.F("multi.menu_afk_tiles_fmt", _settings.AfkTileWidth, _settings.AfkTileHeight);
                int count = MultiInstanceService.GetActiveTabCount();
                _mGrid.Text = L.F("multi.menu_grid_fmt", count);
                _mCloseAll.Text = L.F("multi.menu_close_all_fmt", count);
            };

            _mMultiToggle.Click += (s, e) =>
            {
                _settings.EnableMultiRoblox = !_settings.EnableMultiRoblox;
                StorageService.SaveSettings(_settings);
                MultiInstanceService.SetEnabled(_settings.EnableMultiRoblox);
                UpdateStatusBar();
            };

            _mUnlockNow.Click += (s, e) =>
            {
                if (!_settings.EnableMultiRoblox)
                {
                    _settings.EnableMultiRoblox = true;
                    StorageService.SaveSettings(_settings);
                }
                MultiInstanceService.SetEnabled(true);
                int closed = MultiInstanceService.UnlockAllRobloxProcesses(closeMutexToo: !MultiInstanceService.IsMutexOwned, bypassGracePeriod: true);
                int tabs = MultiInstanceService.GetActiveTabCount();
                UpdateStatusBar();
                MessageBox.Show(
                    L.F("multi.unlock_done_fmt", tabs, closed, MultiInstanceService.IsCookiesLocked ? L.T("common.on") : L.T("common.off")),
                    L.T("multi.unlock_title"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            };

            _mDirect.Click += (s, e) =>
            {
                _settings.DirectJoin = !_settings.DirectJoin;
                StorageService.SaveSettings(_settings);
            };

            _mLockCookiesToggle.Click += (s, e) =>
            {
                _settings.LockCookiesFile = !_settings.LockCookiesFile;
                StorageService.SaveSettings(_settings);
                MultiInstanceService.SetLockCookiesPreference(_settings.LockCookiesFile);
                UpdateStatusBar();
            };

            _mMaxAltsToggle.Click += (s, e) =>
            {
                _settings.EnableMaxAlts = !_settings.EnableMaxAlts;
                StorageService.SaveSettings(_settings);
                GameOptimizerService.UpdateSettings(_settings);
                if (_settings.EnableMaxAlts)
                    GameOptimizerService.ApplyMaxAltsTick(_settings);
                else
                    GameOptimizerService.ResetEfficiencyModeAll(_settings.CpuPriorityMode);
            };

            _mAntiAfkToggle.Click += (s, e) =>
            {
                _settings.EnableAntiAfk = !_settings.EnableAntiAfk;
                StorageService.SaveSettings(_settings);
                AfkAutomationService.UpdateSettings(_settings);
            };

            _mAutoRelaunchToggle.Click += (s, e) =>
            {
                _settings.EnableAutoRelaunch = !_settings.EnableAutoRelaunch;
                StorageService.SaveSettings(_settings);
                AfkAutomationService.UpdateSettings(_settings);
            };

            _mRenameWinToggle.Click += (s, e) =>
            {
                _settings.RenameWindowsToAccount = !_settings.RenameWindowsToAccount;
                StorageService.SaveSettings(_settings);
                AfkAutomationService.UpdateSettings(_settings);
                if (_settings.RenameWindowsToAccount)
                    AfkAutomationService.RefreshWindowTitlesNow(_settings, _accounts);
            };

            _mClearWatchlist.Click += (s, e) =>
            {
                AfkAutomationService.ClearTrackedSessions();
                MessageBox.Show(L.T("multi.watch_cleared"), L.T("main.btn_multitab"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            };

            _mGrid.Click += (s, e) => ArrangeGridWithFeedback();
            _mCascade.Click += (s, e) =>
            {
                if (MultiInstanceService.ArrangeWindowsCascade(Screen.FromControl(this)) == 0)
                    MessageBox.Show(L.T("multi.no_tabs"), L.T("main.btn_multitab"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            };
            _mAfkTiles.Click += (s, e) =>
            {
                if (GameOptimizerService.ArrangeAfkCompactTiles(
                    Screen.FromControl(this),
                    _settings.AfkTileWidth,
                    _settings.AfkTileHeight,
                    _settings.AfkBorderlessCompact) == 0)
                {
                    MessageBox.Show(L.T("multi.no_tabs_arrange"), L.T("opt.title"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            };
            _mRestoreBorders.Click += (s, e) =>
            {
                int restored = GameOptimizerService.RestoreWindowBorders(Screen.FromControl(this));
                MessageBox.Show(
                    restored > 0 ? L.F("multi.restore_borders_done_fmt", restored) : L.T("multi.restore_borders_none"),
                    L.T("main.btn_multitab"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            };
            _mTrimRam.Click += (s, e) =>
            {
                var (count, before, after, freed) = GameOptimizerService.TrimRobloxRamNow();
                if (count == 0)
                    MessageBox.Show(L.T("opt.msg_trim_none"), L.T("opt.title"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                else
                    MessageBox.Show(L.F("opt.msg_trim_done_fmt", count, before, after, freed), L.T("opt.title"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            };
            _mDeepRam.Click += async (s, e) =>
            {
                var res = await GameOptimizerService.RunDeepSystemRamCleanWithElevationAsync();
                if (res.cancelled)
                    MessageBox.Show(L.T("opt.msg_deep_ram_cancelled"), L.T("opt.title"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                else if (!res.ok)
                    MessageBox.Show(L.F("opt.msg_deep_ram_err_fmt", res.error), L.T("opt.title"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                else
                    MessageBox.Show(L.F("opt.msg_deep_ram_done_fmt", res.loadBefore, res.loadAfter, res.availBeforeMb, res.availAfterMb, res.freedMb), L.T("opt.title"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            };
            _mMin.Click += (s, e) => MultiInstanceService.MinimizeAllWindows();
            _mCloseAll.Click += (s, e) =>
            {
                int count = MultiInstanceService.GetActiveTabCount();
                if (count == 0) return;
                if (MessageBox.Show(L.F("multi.close_all_confirm_fmt", count), L.T("multi.close_all_title"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                {
                    AfkAutomationService.ClearTrackedSessions();
                    MultiInstanceService.CloseAllRobloxWindows();
                    UpdateStatusBar();
                }
            };

            menu.Items.AddRange(new ToolStripItem[]
            {
                _mMultiToggle, _mUnlockNow, _mDirect, _mLockCookiesToggle,
                new ToolStripSeparator(),
                _mMaxAltsToggle, _mAntiAfkToggle, _mAutoRelaunchToggle, _mRenameWinToggle, _mClearWatchlist,
                new ToolStripSeparator(),
                _mGrid, _mCascade, _mAfkTiles, _mRestoreBorders, _mTrimRam, _mDeepRam, _mMin, _mCloseAll
            });
            return menu;
        }

        private ContextMenuStrip BuildAccountContextMenu()
        {
            var menu = new ContextMenuStrip();
            _mCtxJoin = new ToolStripMenuItem();
            _mCtxExpandWin = new ToolStripMenuItem();
            _mCtxOpenApp = new ToolStripMenuItem();
            _mCtxMoveGroup = new ToolStripMenuItem();
            _mCtxToggleGroup = new ToolStripMenuItem();
            _mCtxRefresh = new ToolStripMenuItem();
            _mCtxRobux = new ToolStripMenuItem();
            _mCtxCopyUser = new ToolStripMenuItem();
            _mCtxCopyId = new ToolStripMenuItem();
            _mCtxCopyCookie = new ToolStripMenuItem();
            _mCtxDelete = new ToolStripMenuItem();

            _mCtxJoin.Click += async (s, e) => await HandleJoinClickAsync();
            _mCtxExpandWin.Click += (s, e) =>
            {
                var sel = GetSelectedAccounts();
                if (sel.Count == 0) return;
                if (!GameOptimizerService.ExpandAccountWindow(sel[0], Screen.FromControl(this)))
                {
                    if (GameOptimizerService.RestoreWindowBorders(Screen.FromControl(this)) == 0)
                        MessageBox.Show(L.T("ctx.expand_not_found"), L.T("main.btn_multitab"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            };
            _mCtxOpenApp.Click += async (s, e) =>
            {
                var sel = GetSelectedAccounts();
                if (sel.Count == 0) return;
                var (ok, msg) = await RobloxLauncherService.OpenAccountInRobloxAppAsync(sel[0], _settings, () =>
                {
                    StorageService.SaveAccounts(_accounts, _masterPassword);
                });
                if (!ok)
                    MessageBox.Show(msg, L.T("main.join_failed_title"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                else
                    UpdateStatusBar();
            };
            _mCtxMoveGroup.Click += (s, e) => MoveSelectedToGroup();
            _mCtxToggleGroup.Click += (s, e) =>
            {
                _settings.ShowGroups = !_settings.ShowGroups;
                _accountList.ShowGroups = _settings.ShowGroups;
                StorageService.SaveSettings(_settings);
                RefreshAccountList();
            };
            _mCtxRefresh.Click += async (s, e) => await RefreshPresenceAsync();
            _mCtxRobux.Click += async (s, e) =>
            {
                var sel = GetSelectedAccounts();
                if (sel.Count == 0) return;
                var acc = sel[0];
                long r = await RobloxApiService.GetRobuxAsync(acc.SecurityToken, acc.UserId);
                acc.Robux = r;
                MessageBox.Show(L.F("ctx.robux_fmt", acc.Username, r), L.T("ctx.robux_title"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            };
            _mCtxCopyUser.Click += (s, e) => CopySelectedField(a => a.Username);
            _mCtxCopyId.Click += (s, e) => CopySelectedField(a => a.UserId.ToString());
            _mCtxCopyCookie.Click += (s, e) =>
            {
                if (MessageBox.Show(L.T("ctx.cookie_warn_msg"), L.T("ctx.cookie_warn_title"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                    CopySelectedField(a => a.SecurityToken);
            };
            _mCtxDelete.Click += (s, e) => RemoveSelectedAccounts();

            menu.Items.AddRange(new ToolStripItem[]
            {
                _mCtxJoin, _mCtxExpandWin, _mCtxOpenApp, new ToolStripSeparator(),
                _mCtxMoveGroup, _mCtxToggleGroup, _mCtxRefresh, _mCtxRobux,
                new ToolStripSeparator(),
                _mCtxCopyUser, _mCtxCopyId, _mCtxCopyCookie,
                new ToolStripSeparator(),
                _mCtxDelete
            });
            return menu;
        }

        public void ApplyLanguage()
        {
            _btnOptimize.Text = L.T("main.btn_optimize");
            _btnTheme.Text = L.T("main.btn_theme");
            _btnSettings.Text = L.T("main.btn_settings");
            _toolTip.SetToolTip(_btnDiscord, L.T("main.tip_discord"));

            _lblAccountsHeader.Text = L.T("main.accounts_header");
            _lblAccountsCount.Left = _lblAccountsHeader.Right + 6;
            _txtSearch.Placeholder = L.T("main.search_placeholder");
            _accountList.Columns[0].Text = L.T("main.col_username");
            _accountList.Columns[1].Text = L.T("main.col_alias");
            _accountList.Columns[2].Text = L.T("main.col_desc");
            _accountList.Columns[3].Text = L.T("main.col_status");

            _btnAdd.Text = _btnAdd.Enabled ? L.T("main.btn_add") : L.T("main.btn_add_waiting");
            _btnRemove.Text = L.T("main.btn_remove");
            _chkHideNames.Text = L.T("main.chk_hide_names");
            _btnMultiTab.Text = L.T("main.btn_multitab");

            _lblLauncherHeader.Text = L.T("main.launcher_header");
            if (!_placeResolved)
                _lblGameName.Text = L.T("main.no_game");
            else if (!string.IsNullOrEmpty(_resolvedPlaceName))
                _lblGameName.Text = _resolvedPlaceName;

            _lblPlaceId.Text = L.T("main.lbl_place_id");
            _lblJobId.Text = L.T("main.lbl_job_id");
            _btnShuffle.Text = L.T("main.btn_shuffle");
            _btnSavePlace.Text = L.T("common.save");
            _toolTip.SetToolTip(_btnShuffle, L.T("main.tip_shuffle"));
            _toolTip.SetToolTip(_btnSavePlace, L.T("main.tip_save_place"));

            if (!_isLaunching)
                _btnJoin.Text = L.T("main.btn_join");
            _btnServerList.Text = L.T("main.btn_server_list");
            _lblFollow.Text = L.T("main.lbl_follow");
            _txtFollowUser.Placeholder = L.T("main.follow_placeholder");
            _btnFollow.Text = L.T("main.btn_follow");

            _lblDetailsHeader.Text = L.T("main.details_header");
            _txtAlias.Placeholder = L.T("main.alias_placeholder");
            _btnSetAlias.Text = L.T("main.btn_set_alias");
            _btnSaveDesc.Text = L.T("main.btn_save_desc");
            _btnArrangeGrid.Text = L.T("main.btn_arrange_grid");

            // Menus
            _mAppLogin.Text = L.T("add.menu_app_login");
            _mAppImport.Text = L.T("add.menu_app_import");
            _mCookie.Text = L.T("add.menu_cookie");
            _mWeb.Text = L.T("add.menu_web");

            _mMultiToggle.Text = L.T("multi.menu_toggle");
            _mUnlockNow.Text = L.T("multi.menu_unlock_now");
            _mDirect.Text = L.T("multi.menu_direct");
            _mLockCookiesToggle.Text = L.T("multi.menu_lock_cookies");
            _mMaxAltsToggle.Text = L.T("multi.menu_max_alts");
            _mAntiAfkToggle.Text = L.T("multi.menu_anti_afk");
            _mAutoRelaunchToggle.Text = L.T("multi.menu_auto_relaunch");
            _mRenameWinToggle.Text = L.T("multi.menu_rename_win");
            _mCascade.Text = L.T("multi.menu_cascade");
            _mAfkTiles.Text = L.F("multi.menu_afk_tiles_fmt", _settings.AfkTileWidth, _settings.AfkTileHeight);
            _mRestoreBorders.Text = L.T("multi.menu_restore_borders");
            _mTrimRam.Text = L.T("multi.menu_trim_ram");
            _mDeepRam.Text = L.T("multi.menu_deep_ram");
            _mMin.Text = L.T("multi.menu_minimize");

            if (!string.IsNullOrEmpty(_availableUpdateVersion))
            {
                _btnUpdateAvailable.Text = L.F("main.btn_update_fmt", _availableUpdateVersion);
                _toolTip.SetToolTip(_btnUpdateAvailable, L.F("main.tip_update_fmt", _availableUpdateVersion));
            }

            _mCtxJoin.Text = L.T("ctx.join");
            _mCtxExpandWin.Text = L.T("ctx.expand_win");
            _mCtxOpenApp.Text = L.T("ctx.open_app_verify");
            _mCtxMoveGroup.Text = L.T("ctx.move_group");
            _mCtxToggleGroup.Text = L.T("ctx.toggle_group");
            _mCtxRefresh.Text = L.T("ctx.refresh_status");
            _mCtxRobux.Text = L.T("ctx.check_robux");
            _mCtxCopyUser.Text = L.T("ctx.copy_user");
            _mCtxCopyId.Text = L.T("ctx.copy_id");
            _mCtxCopyCookie.Text = L.T("ctx.copy_cookie");
            _mCtxDelete.Text = L.T("ctx.delete");

            RefreshAccountList();
            UpdateStatusBar();
            _founderPanel.Invalidate();
            if (_serverListForm != null && !_serverListForm.IsDisposed)
                _serverListForm.ApplyLanguage();
        }

        private async void MainForm_Load(object sender, EventArgs e)
        {
            ApplyAllThemes();
            _accountList.StretchColumnToFill(2);
            MultiInstanceService.Initialize(_settings.EnableMultiRoblox, _settings.LockCookiesFile);
            GameOptimizerService.Initialize(_settings);
            AfkAutomationService.Initialize(_settings, () => _accounts);
            RefreshAccountList();
            UpdateShuffleVisual();
            UpdateStatusBar();

            if (_settings.CheckUpdatesOnStartup)
            {
                _ = Task.Run(async () =>
                {
                    try
                    {
                        var upd = await UpdateCheckerService.CheckForUpdateAsync();
                        if (upd.Success && upd.IsUpdateAvailable && !IsDisposed && !Disposing)
                        {
                            BeginInvoke((Action)(() =>
                            {
                                if (IsDisposed || Disposing) return;
                                _availableUpdateVersion = upd.LatestVersion;
                                _availableUpdateUrl = upd.ReleaseUrl;
                                _btnUpdateAvailable.Text = L.F("main.btn_update_fmt", upd.LatestVersion);
                                _toolTip.SetToolTip(_btnUpdateAvailable, L.F("main.tip_update_fmt", upd.LatestVersion));
                                _btnUpdateAvailable.Visible = true;
                                _headerPanel.Invalidate();
                            }));
                        }
                    }
                    catch { }
                });
            }

            if (!string.IsNullOrWhiteSpace(_txtPlaceId.Text))
                await ResolvePlaceNameAsync();
            if (_accounts.Count > 0)
                await RefreshPresenceAsync();
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            _launchCts?.Cancel();
            _loginCts?.Cancel();
            _settings.LastPlaceId = _txtPlaceId.Text.Trim();
            _settings.LastJobId = _txtJobId.Text.Trim();
            _settings.LastFollowUsername = _txtFollowUser.Text.Trim();
            StorageService.SaveSettings(_settings);
            AfkAutomationService.Shutdown();
            GameOptimizerService.Shutdown();
            MultiInstanceService.Shutdown();
        }

        private void ApplyAllThemes()
        {
            ThemeManager.ApplyTheme(this);
            ThemeManager.ApplyMenuTheme(_addMenu);
            ThemeManager.ApplyMenuTheme(_multiMenu);
            ThemeManager.ApplyMenuTheme(_accountMenu);
            UpdateShuffleVisual();
            UpdateStatusBar();
            _headerPanel.Invalidate();
            _founderPanel.Invalidate();
            if (_serverListForm != null && !_serverListForm.IsDisposed)
                ThemeManager.ApplyTheme(_serverListForm);
        }

        private void UpdateShuffleVisual()
        {
            _btnShuffle.Variant = _settings.ShuffleServer ? ButtonVariant.ToggleActive : ButtonVariant.Neutral;
        }

        private int _cachedTabCount;

        private void UpdateStatusBar()
        {
            int tabs = MultiInstanceService.GetActiveTabCount();
            _cachedTabCount = tabs;
            bool multiOn = MultiInstanceService.IsEnabled;
            Text = L.F("main.title_fmt", multiOn ? L.T("common.on") : L.T("common.off"), tabs);
            _lblAccountsCount.Text = $"({_accounts.Count})";
            _lblAccountsCount.Left = _lblAccountsHeader.Right + 6;
            _headerPanel.Invalidate();
        }

        private void RefreshAccountList()
        {
            string query = (_txtSearch?.Text ?? string.Empty).Trim();
            var selectedIds = new HashSet<long>(GetSelectedAccounts().Select(a => a.UserId));
            _accountList.BeginUpdate();
            _accountList.Items.Clear();
            _accountList.Groups.Clear();

            IEnumerable<Account> source = _accounts;
            if (!string.IsNullOrEmpty(query))
            {
                source = source.Where(a =>
                    (a.Username ?? string.Empty).IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    (a.Alias ?? string.Empty).IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    (a.Description ?? string.Empty).IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    (a.Group ?? string.Empty).IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0);
            }

            var groupMap = new Dictionary<string, ListViewGroup>(StringComparer.OrdinalIgnoreCase);
            foreach (var acc in source.OrderBy(a => a.Group).ThenBy(a => a.Username))
            {
                string groupName = string.IsNullOrWhiteSpace(acc.Group) || acc.Group == "Mặc định" || acc.Group == "Default"
                    ? L.T("common.default_group")
                    : acc.Group;
                ListViewGroup lvg = null;
                if (_settings.ShowGroups)
                {
                    if (!groupMap.TryGetValue(groupName, out lvg))
                    {
                        lvg = new ListViewGroup(groupName);
                        groupMap[groupName] = lvg;
                        _accountList.Groups.Add(lvg);
                    }
                }

                var item = new ListViewItem(acc.Username) { Tag = acc, Group = lvg };
                item.SubItems.Add(acc.Alias ?? string.Empty);
                item.SubItems.Add(acc.Description ?? string.Empty);
                item.SubItems.Add(L.PresenceName(acc.PresenceType));
                if (selectedIds.Contains(acc.UserId))
                    item.Selected = true;
                _accountList.Items.Add(item);
            }
            _accountList.EndUpdate();
            UpdateStatusBar();
        }

        private List<Account> GetSelectedAccounts()
        {
            var list = new List<Account>();
            foreach (ListViewItem item in _accountList.SelectedItems)
            {
                if (item.Tag is Account acc)
                    list.Add(acc);
            }
            return list;
        }

        private void AddOrUpdateAccount(Account acc)
        {
            if (acc == null || acc.UserId <= 0) return;
            var existing = _accounts.FirstOrDefault(a => a.UserId == acc.UserId);
            if (existing != null)
            {
                existing.SecurityToken = acc.SecurityToken;
                existing.Username = acc.Username;
                existing.DisplayName = acc.DisplayName;
                existing.LastUsed = DateTime.Now;
            }
            else
            {
                _accounts.Add(acc);
            }

            StorageService.SaveAccounts(_accounts, _masterPassword);
            RefreshAccountList();
        }

        private void AccountList_SelectedIndexChanged(object sender, EventArgs e)
        {
            var sel = GetSelectedAccounts();
            if (sel.Count == 1)
            {
                var acc = sel[0];
                _txtAlias.Text = acc.Alias ?? string.Empty;
                _txtDescription.Text = acc.Description ?? string.Empty;
                if (!string.IsNullOrEmpty(acc.SavedPlaceId))
                    _txtPlaceId.Text = acc.SavedPlaceId;
                if (!string.IsNullOrEmpty(acc.SavedJobId))
                    _txtJobId.Text = acc.SavedJobId;
            }
        }

        private void AccountList_DragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.Text))
                e.Effect = DragDropEffects.Copy;
        }

        private async void AccountList_DragDrop(object sender, DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(DataFormats.Text)) return;
            string raw = e.Data.GetData(DataFormats.Text) as string;
            var tokens = RobloxApiService.ExtractAllTokensFromText(raw);
            int added = 0;
            foreach (string tok in tokens)
            {
                var (ok, uid, uname, display, _) = await RobloxApiService.ValidateCookieAsync(tok);
                if (ok)
                {
                    var acc = new Account { UserId = uid, Username = uname, DisplayName = display, SecurityToken = tok, LastUsed = DateTime.Now };
                    acc.EnsureBrowserTrackerId();
                    AddOrUpdateAccount(acc);
                    added++;
                }
            }
            if (added > 0)
                MessageBox.Show(L.F("add.drag_success_fmt", added), L.T("add.dlg_title"), MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private async Task HandleSmartAddClickAsync()
        {
            using var dlg = new Form
            {
                Text = L.T("add.dlg_title"),
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                StartPosition = FormStartPosition.CenterParent,
                ClientSize = new Size(446, 220),
                Font = Font
            };

            var card = new ModernCardPanel { Location = new Point(12, 12), Size = new Size(422, 196) };
            var b1 = new ModernButton { Text = L.T("add.dlg_opt1"), Location = new Point(14, 14), Size = new Size(394, 36), TextAlign = ContentAlignment.MiddleLeft, Variant = ButtonVariant.PrimaryGradient, Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
            var b2 = new ModernButton { Text = L.T("add.dlg_opt2"), Location = new Point(14, 58), Size = new Size(394, 36), TextAlign = ContentAlignment.MiddleLeft, Variant = ButtonVariant.SecondaryCyan };
            var b3 = new ModernButton { Text = L.T("add.dlg_opt3"), Location = new Point(14, 102), Size = new Size(394, 36), TextAlign = ContentAlignment.MiddleLeft, Variant = ButtonVariant.Neutral };
            var b4 = new ModernButton { Text = L.T("add.dlg_opt4"), Location = new Point(14, 146), Size = new Size(394, 36), TextAlign = ContentAlignment.MiddleLeft, Variant = ButtonVariant.Neutral };

            int choice = 0;
            b1.Click += (s, e) => { choice = 1; dlg.Close(); };
            b2.Click += (s, e) => { choice = 2; dlg.Close(); };
            b3.Click += (s, e) => { choice = 3; dlg.Close(); };
            b4.Click += (s, e) => { choice = 4; dlg.Close(); };
            card.Controls.AddRange(new Control[] { b1, b2, b3, b4 });
            dlg.Controls.Add(card);
            dlg.Load += (s, e) => ThemeManager.ApplyTheme(dlg);
            dlg.ShowDialog(this);

            if (choice == 1) await StartRobloxAppLoginAsync();
            else if (choice == 2) await ImportExistingFromAppAsync();
            else if (choice == 3) OpenImportCookieForm();
            else if (choice == 4) OpenWebLoginInBrowser();
        }

        private async Task StartRobloxAppLoginAsync()
        {
            _btnAdd.Enabled = false;
            _btnAdd.Text = L.T("main.btn_add_waiting");
            _loginCts?.Cancel();
            _loginCts?.Dispose();
            _loginCts = new CancellationTokenSource();

            try
            {
                Account acc = await RobloxAppImporterService.LoginNewAccountViaRobloxAppAsync(_settings, _loginCts.Token);
                if (acc != null && !IsDisposed)
                {
                    AddOrUpdateAccount(acc);
                    if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
                    Activate();
                    MessageBox.Show(L.F("add.success_fmt", acc.Username), L.T("add.dlg_title"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                if (!IsDisposed)
                    MessageBox.Show(L.F("add.app_login_err_fmt", ex.Message), L.T("common.error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _loginCts?.Dispose();
                _loginCts = null;
                if (!IsDisposed)
                {
                    _btnAdd.Text = L.T("main.btn_add");
                    _btnAdd.Enabled = true;
                }
            }
        }

        private async Task ImportExistingFromAppAsync()
        {
            _btnAdd.Enabled = false;
            try
            {
                var (list, msg) = await RobloxAppImporterService.ImportExistingFromRobloxAppAsync();
                foreach (var acc in list)
                    AddOrUpdateAccount(acc);
                MessageBox.Show(msg, L.T("add.app_import_title"), MessageBoxButtons.OK, list.Count > 0 ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
            }
            finally
            {
                _btnAdd.Enabled = true;
            }
        }

        private void OpenImportCookieForm()
        {
            using var f = new ImportCookieForm(AddOrUpdateAccount);
            f.ShowDialog(this);
        }

        private void OpenWebLoginInBrowser()
        {
            try
            {
                Process.Start(new ProcessStartInfo("https://www.roblox.com/login") { UseShellExecute = true });
                OpenImportCookieForm();
            }
            catch (Exception ex)
            {
                MessageBox.Show(L.F("add.browser_err_fmt", ex.Message), L.T("common.error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void RemoveSelectedAccounts()
        {
            var sel = GetSelectedAccounts();
            if (sel.Count == 0) return;
            string prompt = sel.Count == 1
                ? L.F("main.remove_one_fmt", sel[0].Username)
                : L.F("main.remove_many_fmt", sel.Count);
            if (MessageBox.Show(prompt, L.T("main.remove_title"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            foreach (var acc in sel)
            {
                AfkAutomationService.UnregisterAccount(acc.UserId);
                _accounts.Remove(acc);
            }
            StorageService.SaveAccounts(_accounts, _masterPassword);
            RefreshAccountList();
        }

        private void SavePlaceToSelectedAccounts()
        {
            var sel = GetSelectedAccounts();
            if (sel.Count == 0) return;
            foreach (var acc in sel)
            {
                acc.SavedPlaceId = _txtPlaceId.Text.Trim();
                acc.SavedJobId = _txtJobId.Text.Trim();
            }
            StorageService.SaveAccounts(_accounts, _masterPassword);
            MessageBox.Show(L.F("main.saved_place_fmt", sel.Count), L.T("common.saved"), MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void ApplyAliasToSelected()
        {
            var sel = GetSelectedAccounts();
            if (sel.Count == 0) return;
            foreach (var acc in sel)
                acc.Alias = _txtAlias.Text.Trim();
            StorageService.SaveAccounts(_accounts, _masterPassword);
            RefreshAccountList();
        }

        private void ApplyDescriptionToSelected()
        {
            var sel = GetSelectedAccounts();
            if (sel.Count == 0) return;
            foreach (var acc in sel)
                acc.Description = _txtDescription.Text;
            StorageService.SaveAccounts(_accounts, _masterPassword);
            RefreshAccountList();
        }

        private void MoveSelectedToGroup()
        {
            var sel = GetSelectedAccounts();
            if (sel.Count == 0) return;
            string input = PromptText(L.T("main.group_title"), L.T("main.group_prompt"), sel[0].Group);
            if (input == null) return;
            string group = string.IsNullOrWhiteSpace(input) ? L.T("common.default_group") : input.Trim();
            foreach (var acc in sel)
                acc.Group = group;
            StorageService.SaveAccounts(_accounts, _masterPassword);
            RefreshAccountList();
        }

        private string PromptText(string title, string label, string defaultValue)
        {
            using var dlg = new Form
            {
                Text = title,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                StartPosition = FormStartPosition.CenterParent,
                ClientSize = new Size(360, 144),
                Font = Font
            };
            var card = new ModernCardPanel { Location = new Point(12, 12), Size = new Size(336, 120) };
            var lbl = new Label { Text = label, Location = new Point(14, 12), Size = new Size(308, 22), Tag = "Muted" };
            var box = new ModernTextBox { Location = new Point(14, 38), Size = new Size(308, 28), Text = defaultValue };
            var ok = new ModernButton { Text = L.T("common.ok"), Location = new Point(154, 78), Size = new Size(80, 30), DialogResult = DialogResult.OK, Variant = ButtonVariant.PrimaryGradient };
            var cancel = new ModernButton { Text = L.T("common.cancel"), Location = new Point(242, 78), Size = new Size(80, 30), DialogResult = DialogResult.Cancel, Variant = ButtonVariant.Neutral };
            card.Controls.AddRange(new Control[] { lbl, box, ok, cancel });
            dlg.Controls.Add(card);
            dlg.AcceptButton = ok;
            dlg.CancelButton = cancel;
            dlg.Load += (s, e) => ThemeManager.ApplyTheme(dlg);
            return dlg.ShowDialog(this) == DialogResult.OK ? box.Text : null;
        }

        private void CopySelectedField(Func<Account, string> selector)
        {
            var sel = GetSelectedAccounts();
            if (sel.Count == 0) return;
            Clipboard.SetText(string.Join(Environment.NewLine, sel.Select(selector)));
        }

        private void ArrangeGridWithFeedback()
        {
            if (MultiInstanceService.ArrangeWindowsGrid(Screen.FromControl(this)) == 0)
                MessageBox.Show(L.T("multi.no_tabs_arrange"), L.T("multi.arrange_title"), MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void OpenServerList()
        {
            if (!TryParsePlaceId(_txtPlaceId.Text, out long placeId))
            {
                MessageBox.Show(L.T("main.server_need_place"), L.T("server.title"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (_serverListForm == null || _serverListForm.IsDisposed)
            {
                _serverListForm = new ServerListForm(async (jobId, joinNow) =>
                {
                    _txtJobId.Text = jobId;
                    if (joinNow) await HandleJoinClickAsync();
                });
            }
            _serverListForm.ShowForPlace(placeId, Bounds);
        }

        private static bool TryParsePlaceId(string raw, out long placeId)
        {
            placeId = 0;
            if (string.IsNullOrWhiteSpace(raw)) return false;
            Match m = Regex.Match(raw, @"/games/(\d+)");
            string digits = m.Success ? m.Groups[1].Value : Regex.Replace(raw, @"[^0-9]", "");
            return long.TryParse(digits, out placeId) && placeId > 0;
        }

        private async Task ResolvePlaceNameAsync()
        {
            if (!TryParsePlaceId(_txtPlaceId.Text, out long placeId))
            {
                _placeResolved = false;
                _resolvedPlaceName = string.Empty;
                _lblGameName.Text = L.T("main.no_game");
                return;
            }

            string name = await RobloxApiService.GetPlaceNameAsync(placeId);
            if (!IsDisposed)
            {
                _placeResolved = true;
                _resolvedPlaceName = string.IsNullOrEmpty(name) ? $"Place ID: {placeId}" : name;
                _lblGameName.Text = _resolvedPlaceName;
            }
        }

        private async Task HandleJoinClickAsync()
        {
            if (_isLaunching)
            {
                _launchCts?.Cancel();
                return;
            }

            var targets = GetSelectedAccounts();
            if (targets.Count == 0)
            {
                MessageBox.Show(L.T("main.join_need_account"), L.T("main.btn_join"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string rawPlace = _txtPlaceId.Text.Trim();
            if (rawPlace.Contains("privateServerLinkCode="))
                _txtJobId.Text = rawPlace;

            if (!TryParsePlaceId(rawPlace, out long defaultPlaceId))
            {
                string rawJob = _txtJobId.Text.Trim();
                if (rawJob.Contains("/games/") && TryParsePlaceId(rawJob, out long extractedId))
                {
                    defaultPlaceId = extractedId;
                    _txtPlaceId.Text = extractedId.ToString();
                }
                else
                {
                    MessageBox.Show(L.T("main.join_invalid_place"), L.T("main.btn_join"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }

            await LaunchBatchAsync(targets, defaultPlaceId, _txtJobId.Text.Trim(), followUser: false);
        }

        private async Task HandleFollowClickAsync()
        {
            if (_isLaunching)
            {
                _launchCts?.Cancel();
                return;
            }

            var selected = GetSelectedAccounts();
            if (selected.Count == 0)
            {
                MessageBox.Show(L.T("main.follow_need_account"), L.T("main.btn_follow"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string rawInput = _txtFollowUser.Text.Trim();
            string cleaned = rawInput.TrimStart('@').Trim();
            Account localAcc = _accounts.FirstOrDefault(a =>
                (long.TryParse(cleaned, out long parsedId) && a.UserId == parsedId) ||
                string.Equals(a.Username, cleaned, StringComparison.OrdinalIgnoreCase) ||
                (!string.IsNullOrWhiteSpace(a.Alias) && string.Equals(a.Alias, cleaned, StringComparison.OrdinalIgnoreCase)));

            long targetUid;
            string targetLabel;
            if (localAcc != null && localAcc.UserId > 0)
            {
                targetUid = localAcc.UserId;
                targetLabel = localAcc.Username;
            }
            else
            {
                var (ok, uid, err) = await RobloxApiService.GetUserIdByUsernameAsync(rawInput);
                if (!ok)
                {
                    MessageBox.Show(L.F("main.follow_not_found_fmt", err), L.T("main.btn_follow"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                targetUid = uid;
                localAcc = _accounts.FirstOrDefault(a => a.UserId == targetUid);
                targetLabel = localAcc != null ? localAcc.Username : cleaned;
            }

            // Never close/relaunch the target account itself if the user pressed Ctrl+A or selected it
            var followers = selected.Where(a => a.UserId != targetUid).ToList();
            if (followers.Count == 0)
            {
                MessageBox.Show(L.F("main.follow_self_selected_fmt", targetLabel), L.T("main.btn_follow"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Step A: Active local tracked VIP session
            int activePid = 0;
            if (AfkAutomationService.TryGetActiveTrackedSession(targetUid, out long sesPlace, out string sesJobOrVip, out activePid))
            {
                if (sesPlace > 0 && RobloxLauncherService.ParseJobOrVip(sesJobOrVip).isVip)
                {
                    await LaunchBatchAsync(followers, sesPlace, sesJobOrVip, followUser: false, useAccountSavedOverrides: false);
                    return;
                }
            }

            // Step B: Local Roblox client log (exact live placeId + jobId on this PC, immune to privacy settings)
            if (localAcc != null || activePid > 0)
            {
                var (logOk, logPlace, logJob) = RobloxLauncherService.TryResolveServerFromLocalLogs(localAcc, activePid);
                if (logOk && logPlace > 0 && !string.IsNullOrEmpty(logJob))
                {
                    await LaunchBatchAsync(followers, logPlace, logJob, followUser: false, useAccountSavedOverrides: false);
                    return;
                }
            }

            // Step C: Multi-cookie authenticated Presence API (works across devices & friends)
            var cookies = new List<string>();
            var seenCookies = new HashSet<string>(StringComparer.Ordinal);
            if (localAcc != null && !string.IsNullOrWhiteSpace(localAcc.SecurityToken) && seenCookies.Add(localAcc.SecurityToken))
                cookies.Add(localAcc.SecurityToken);
            foreach (var a in followers)
            {
                if (cookies.Count >= 6) break;
                if (!string.IsNullOrWhiteSpace(a.SecurityToken) && seenCookies.Add(a.SecurityToken))
                    cookies.Add(a.SecurityToken);
            }
            foreach (var a in _accounts)
            {
                if (cookies.Count >= 6) break;
                if (!string.IsNullOrWhiteSpace(a.SecurityToken) && seenCookies.Add(a.SecurityToken))
                    cookies.Add(a.SecurityToken);
            }
            if (cookies.Count == 0)
                cookies.Add(string.Empty);

            int bestPresenceType = -1;
            long bestPlaceId = 0;
            bool selfAnswered = false;
            foreach (string cookie in cookies)
            {
                var pr = await RobloxApiService.QueryUserPresenceDetailAsync(cookie, targetUid);
                if (!pr.ok) continue;

                if (pr.placeId > 0 && !string.IsNullOrEmpty(pr.gameId))
                {
                    await LaunchBatchAsync(followers, pr.placeId, pr.gameId, followUser: false, useAccountSavedOverrides: false);
                    return;
                }

                bool isSelf = localAcc != null && !string.IsNullOrEmpty(cookie) && string.Equals(cookie, localAcc.SecurityToken, StringComparison.Ordinal);
                if (isSelf)
                {
                    bestPresenceType = pr.presenceType;
                    if (pr.placeId > 0) bestPlaceId = pr.placeId;
                    selfAnswered = true;
                }
                else if (!selfAnswered && pr.presenceType > bestPresenceType)
                {
                    bestPresenceType = pr.presenceType;
                    if (pr.placeId > 0) bestPlaceId = pr.placeId;
                }
            }

            // Step D: Target account is in _accounts (e.g., playing on another device)
            if (localAcc != null && !string.IsNullOrWhiteSpace(localAcc.SecurityToken))
            {
                if (bestPresenceType == 0 || bestPresenceType == 1)
                {
                    if (MessageBox.Show(L.F("main.follow_not_ingame_fmt", targetLabel, L.PresenceName(bestPresenceType)),
                        L.T("main.btn_follow"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                        return;
                }
                else if (bestPresenceType == 2)
                {
                    if (!string.IsNullOrWhiteSpace(localAcc.SavedJobId) && RobloxLauncherService.ParseJobOrVip(localAcc.SavedJobId).isVip)
                    {
                        long vipPlace = bestPlaceId > 0
                            ? bestPlaceId
                            : (TryParsePlaceId(localAcc.SavedPlaceId, out long sp) ? sp : (TryParsePlaceId(_txtPlaceId.Text, out long mp) ? mp : 0));
                        if (vipPlace > 0)
                        {
                            await LaunchBatchAsync(followers, vipPlace, localAcc.SavedJobId, followUser: false, useAccountSavedOverrides: false);
                            return;
                        }
                    }

                    DialogResult dr = MessageBox.Show(
                        L.F("main.follow_unlock_privacy_fmt", targetLabel),
                        L.T("main.btn_follow"),
                        MessageBoxButtons.YesNoCancel,
                        MessageBoxIcon.Question);
                    if (dr == DialogResult.Cancel) return;
                    if (dr == DialogResult.Yes)
                    {
                        bool unlocked = await RobloxApiService.EnableExperienceJoinForEveryoneAsync(localAcc.SecurityToken);
                        if (unlocked)
                        {
                            await Task.Delay(1200);
                            var recheck = await RobloxApiService.QueryUserPresenceDetailAsync(localAcc.SecurityToken, targetUid);
                            if (recheck.ok && recheck.placeId > 0 && !string.IsNullOrEmpty(recheck.gameId))
                            {
                                await LaunchBatchAsync(followers, recheck.placeId, recheck.gameId, followUser: false, useAccountSavedOverrides: false);
                                return;
                            }
                        }
                    }
                }
            }
            else
            {
                // Step E: External target account not saved in this app
                string promptMsg = bestPresenceType == 2
                    ? L.F("main.follow_privacy_blocked_fmt", targetLabel)
                    : L.F("main.follow_not_ingame_fmt", targetLabel, L.PresenceName(bestPresenceType));
                if (MessageBox.Show(promptMsg, L.T("main.btn_follow"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                    return;
            }

            await LaunchBatchAsync(followers, targetUid, string.Empty, followUser: true, useAccountSavedOverrides: false);
        }

        private async Task LaunchBatchAsync(List<Account> targets, long defaultPlaceId, string defaultJobId, bool followUser, bool useAccountSavedOverrides = true)
        {
            if ((targets.Count > 1 || MultiInstanceService.GetActiveTabCount() >= 1) && !_settings.EnableMultiRoblox)
            {
                _settings.EnableMultiRoblox = true;
                StorageService.SaveSettings(_settings);
                MultiInstanceService.SetEnabled(true);
            }

            _isLaunching = true;
            AfkAutomationService.IsBatchLaunching = true;
            _launchCts = new CancellationTokenSource();
            var ct = _launchCts.Token;

            HashSet<int> lastBefore = null;
            var failures = new List<string>();

            try
            {
                for (int i = 0; i < targets.Count; i++)
                {
                    if (ct.IsCancellationRequested) break;

                    var acc = targets[i];
                    long placeId = defaultPlaceId;
                    string jobId = defaultJobId;
                    if (!followUser && useAccountSavedOverrides && targets.Count > 1)
                    {
                        if (!string.IsNullOrEmpty(acc.SavedPlaceId) && TryParsePlaceId(acc.SavedPlaceId, out long sp)) placeId = sp;
                        if (!string.IsNullOrEmpty(acc.SavedJobId)) jobId = acc.SavedJobId;
                    }

                    _btnJoin.Text = L.F("main.btn_cancel_join_fmt", i + 1, targets.Count, acc.Username);
                    var sw = Stopwatch.StartNew();
                    var before = MultiInstanceService.SnapshotRobloxPids();
                    lastBefore = before;

                    var (ok, msg) = await RobloxLauncherService.LaunchAccountAsync(acc, _settings, placeId, jobId, followUser, ct);
                    if (!ok)
                    {
                        if (targets.Count == 1)
                            MessageBox.Show(msg, L.T("main.join_failed_title"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        else
                            failures.Add(msg);
                    }

                    if (i < targets.Count - 1 && !ct.IsCancellationRequested)
                    {
                        int delaySec = Math.Max(2, _settings.LaunchDelaySeconds);
                        await MultiInstanceService.WaitForNewInstanceAndUnlockAsync(before, Math.Max(delaySec + 8, 12), ct);
                        int remainMs = Math.Max(delaySec * 1000 - (int)sw.ElapsedMilliseconds, 2500);
                        await Task.Delay(remainMs, ct);
                    }
                }

                StorageService.SaveAccounts(_accounts, _masterPassword);

                if (_settings.CompactAfkWindow && lastBefore != null && !ct.IsCancellationRequested)
                {
                    await MultiInstanceService.WaitForNewInstanceAndUnlockAsync(lastBefore, 20, ct);
                    _btnJoin.Text = L.T("main.btn_waiting_compact");
                    await Task.Delay(10000, ct);
                    GameOptimizerService.ArrangeAfkCompactTiles(
                        Screen.FromControl(this),
                        _settings.AfkTileWidth,
                        _settings.AfkTileHeight,
                        _settings.AfkBorderlessCompact);
                }

                if (failures.Count > 0)
                    MessageBox.Show(string.Join(Environment.NewLine, failures), L.T("main.join_failed_title"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (OperationCanceledException) { }
            finally
            {
                AfkAutomationService.IsBatchLaunching = false;
                _isLaunching = false;
                _btnJoin.Text = L.T("main.btn_join");
                _launchCts?.Dispose();
                _launchCts = null;
                UpdateStatusBar();
            }
        }

        private async Task RefreshPresenceAsync()
        {
            if (_accounts.Count == 0) return;
            await RobloxApiService.UpdatePresencesAsync(_accounts);
            if (!IsDisposed)
                RefreshAccountList();
        }
    }
}
