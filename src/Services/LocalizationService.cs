using System;
using System.Collections.Generic;

namespace RobloxAccountManager.Services
{
    public static class L
    {
        public static string CurrentLanguage { get; private set; } = "en";

        private static readonly Dictionary<string, string> En = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            // Common
            ["common.ok"] = "OK",
            ["common.cancel"] = "Cancel",
            ["common.close"] = "Close",
            ["common.save"] = "Save",
            ["common.notice"] = "Notice",
            ["common.error"] = "Error",
            ["common.warning"] = "Warning",
            ["common.saved"] = "Saved",
            ["common.default_group"] = "Default",
            ["common.on"] = "ON",
            ["common.off"] = "OFF",

            // Presence
            ["presence.unknown"] = "Unknown",
            ["presence.offline"] = "Offline",
            ["presence.online"] = "Online",
            ["presence.ingame"] = "In Game",
            ["presence.studio"] = "Studio",

            // Program
            ["prog.already_running"] = "Roblox Multi Tab is already running!",
            ["prog.unlock_title"] = "Unlock Account Data",
            ["prog.unlock_msg"] = "Your account data is locked with a master password.\nEnter your password to continue:",
            ["prog.unlock_wrong_title"] = "Unlock Failed",
            ["prog.unlock_wrong_msg"] = "Incorrect password! Please try again.",

            // MainForm header & status
            ["main.title"] = "Roblox Multi Tab",
            ["main.title_fmt"] = "Roblox Multi Tab v1.1.1  |  Multi-Tab: {0}  |  Tabs: {1}",
            ["main.tip_discord"] = "Join our official Discord server",
            ["main.founder_label"] = "Founder:",
            ["main.pill_multi_fmt"] = "Multi-Tab: {0}",
            ["main.pill_lock_fmt"] = "773 Lock: {0}",
            ["main.pill_tabs_fmt"] = "Tabs: {0}",
            ["main.btn_theme"] = "Theme",
            ["main.btn_settings"] = "Settings",

            // Left panel (Accounts)
            ["main.accounts_header"] = "Accounts",
            ["main.search_placeholder"] = "Search accounts...",
            ["main.col_username"] = "Username",
            ["main.col_alias"] = "Alias",
            ["main.col_desc"] = "Description",
            ["main.col_status"] = "Status",
            ["main.btn_add"] = "+ Add Account",
            ["main.btn_add_waiting"] = "Waiting...",
            ["main.btn_remove"] = "Remove",
            ["main.chk_hide_names"] = "Hide Usernames",
            ["main.btn_multitab"] = "Multi-Tab",

            // Right Card 1: Game Launcher
            ["main.launcher_header"] = "Game Launcher",
            ["main.no_game"] = "No game selected",
            ["main.lbl_place_id"] = "Place ID",
            ["main.lbl_job_id"] = "Job ID / VIP Link",
            ["main.btn_shuffle"] = "Rnd",
            ["main.tip_shuffle"] = "Pick a random server when Job ID is empty",
            ["main.tip_save_place"] = "Save Place ID & Job ID to selected accounts",
            ["main.btn_join"] = "▶  Join Server",
            ["main.btn_cancel_join_fmt"] = "Cancel ({0}/{1}): {2}",
            ["main.btn_waiting_compact"] = "Finishing load...",
            ["main.btn_server_list"] = "Server List",
            ["main.lbl_follow"] = "Follow Player",
            ["main.follow_placeholder"] = "Username or User ID...",
            ["main.btn_follow"] = "Follow",

            // Right Card 2: Account Details & Windows
            ["main.details_header"] = "Account Details & Windows",
            ["main.alias_placeholder"] = "Alias...",
            ["main.btn_set_alias"] = "Set Alias",
            ["main.desc_placeholder"] = "Notes or account description...",
            ["main.btn_save_desc"] = "Save Description",
            ["main.btn_arrange_grid"] = "Arrange Grid",

            // Add Account menu & dialog
            ["add.menu_app_login"] = "Login new account via Roblox App",
            ["add.menu_app_import"] = "Import current Roblox App session",
            ["add.menu_cookie"] = "Import via Cookie",
            ["add.menu_web"] = "Open web login",
            ["add.dlg_title"] = "Add Roblox Account",
            ["add.dlg_opt1"] = "1. Login new account via Roblox App",
            ["add.dlg_opt2"] = "2. Import account signed in to Roblox App",
            ["add.dlg_opt3"] = "3. Import via Cookie",
            ["add.dlg_opt4"] = "4. Open web login in browser",
            ["add.success_fmt"] = "Successfully added account: {0}!",
            ["add.drag_success_fmt"] = "Successfully imported {0} account(s)!",
            ["add.app_login_err_fmt"] = "Could not launch Roblox App for login:\n{0}",
            ["add.app_import_title"] = "Import from Roblox App",
            ["add.browser_err_fmt"] = "Could not open browser: {0}",

            // Multi-Tab menu
            ["multi.menu_toggle"] = "Enable Multi-Roblox Mode",
            ["multi.menu_unlock_now"] = "Unlock Multi-Tab Now (Close Singleton)",
            ["multi.menu_direct"] = "Direct Join Mode (RobloxPlayerBeta.exe)",
            ["multi.menu_grid_fmt"] = "Arrange Windows in Grid [{0} tab(s)]",
            ["multi.menu_cascade"] = "Arrange Windows in Cascade",
            ["multi.menu_minimize"] = "Minimize All Roblox Windows",
            ["multi.menu_close_all_fmt"] = "Close All Roblox Tabs [{0} tab(s)]",
            ["multi.unlock_title"] = "Unlock Multi-Tab",
            ["multi.unlock_done_fmt"] = "Multi-Instance unlock completed!\n\n• Active Roblox tabs: {0}\n• Singleton locks closed: {1}\n• Error 773 cookie lock: {2}",
            ["multi.no_tabs"] = "No Roblox tabs are currently open.",
            ["multi.no_tabs_arrange"] = "No Roblox tabs are currently open to arrange.",
            ["multi.arrange_title"] = "Arrange Windows",
            ["multi.close_all_title"] = "Close All Tabs",
            ["multi.close_all_confirm_fmt"] = "Are you sure you want to close all {0} open Roblox tab(s)?",

            // Account context menu
            ["ctx.join"] = "Join game with selected account(s)",
            ["ctx.expand_win"] = "Expand / restore this tab window",
            ["ctx.expand_not_found"] = "No open Roblox window found for this account.",
            ["ctx.move_group"] = "Move to group...",
            ["ctx.toggle_group"] = "Toggle group headers",
            ["ctx.refresh_status"] = "Refresh status (Online / In Game)",
            ["ctx.check_robux"] = "Check Robux balance",
            ["ctx.copy_user"] = "Copy Username",
            ["ctx.copy_id"] = "Copy User ID",
            ["ctx.copy_cookie"] = "Copy Cookie (.ROBLOSECURITY)",
            ["ctx.delete"] = "Remove account(s)",
            ["ctx.robux_title"] = "Robux Balance",
            ["ctx.robux_fmt"] = "Account {0} has: {1:N0} Robux.",
            ["ctx.cookie_warn_title"] = "Security Warning",
            ["ctx.cookie_warn_msg"] = "A .ROBLOSECURITY cookie grants full access to your account!\nNever share it with anyone. Continue copying?",

            // MainForm dialogs / validation
            ["main.remove_title"] = "Remove Account",
            ["main.remove_one_fmt"] = "Are you sure you want to remove account '{0}'?",
            ["main.remove_many_fmt"] = "Are you sure you want to remove {0} selected accounts?",
            ["main.saved_place_fmt"] = "Saved Place ID / Job ID for {0} account(s).",
            ["main.group_title"] = "Move to Group",
            ["main.group_prompt"] = "Enter group name (e.g. Main, Farm, Alts):",
            ["main.server_need_place"] = "Please enter a valid Place ID before opening the Server List.",
            ["main.join_need_account"] = "Please select at least 1 account (hold Ctrl or Shift to launch multiple tabs).",
            ["main.join_invalid_place"] = "Invalid Place ID! Enter a numeric Place ID or paste a Roblox game URL.",
            ["main.join_failed_title"] = "Launch Failed",
            ["main.follow_need_account"] = "Please select at least 1 account to Follow.",
            ["main.follow_not_found_fmt"] = "Player not found: {0}",

            // SettingsForm
            ["settings.title"] = "System Settings",
            ["settings.grp_language"] = "Language / Ngôn ngữ",
            ["settings.lbl_language"] = "Display language:",
            ["settings.lang_hint"] = "Changes apply immediately across all open windows.",
            ["settings.grp_multi"] = "Multi-Instance & Launch",
            ["settings.chk_multi"] = "Enable Multi-Roblox (Run multiple tabs simultaneously)",
            ["settings.chk_direct"] = "Direct Join (Launch RobloxPlayerBeta.exe directly)",
            ["settings.chk_autoclose"] = "Auto-close existing tab for the same account",
            ["settings.chk_lock_cookies"] = "Lock RobloxCookies.dat (Helps prevent Error 773)",
            ["settings.lbl_delay"] = "Launch delay between tabs (sec):",
            ["settings.grp_fps"] = "Performance (FPS Unlocker)",
            ["settings.chk_fps"] = "Custom FPS cap:",
            ["settings.grp_security"] = "Account Data Security (accounts.dat)",
            ["settings.sec_master"] = "Locked with Master Password\n(AES-256-CBC + HMAC-SHA256)",
            ["settings.sec_dpapi"] = "Protected with Windows DPAPI\n(Current Windows user only)",
            ["settings.btn_remove_pwd"] = "Remove Password",
            ["settings.btn_set_pwd"] = "Set Password",
            ["settings.btn_save"] = "Save Settings",
            ["settings.sec_title"] = "Security",
            ["settings.sec_remove_confirm"] = "Remove the master password and switch back to Windows DPAPI encryption?",
            ["settings.sec_removed"] = "Master password removed.",
            ["settings.sec_set_title"] = "Set Master Password",
            ["settings.sec_set_msg"] = "This password encrypts accounts.dat.\nRemember it carefully — it cannot be recovered if forgotten!",
            ["settings.sec_set_done"] = "Account data is now encrypted with your master password!",

            // ServerListForm
            ["server.title"] = "Server List",
            ["server.btn_refresh"] = "Refresh",
            ["server.btn_next"] = "Next Page",
            ["server.btn_lowest"] = "Lowest Players",
            ["server.col_job"] = "Job ID",
            ["server.col_players"] = "Players",
            ["server.col_ping"] = "Ping",
            ["server.col_fps"] = "FPS",
            ["server.btn_use_job"] = "Use Job ID",
            ["server.btn_join_now"] = "Join Server Now",
            ["server.invalid_place"] = "Invalid Place ID.",
            ["server.loading"] = "Loading...",
            ["server.loaded_fmt"] = "Loaded {0} server(s).",

            // ImportCookieForm
            ["cookie.title"] = "Import Account via Cookie (.ROBLOSECURITY)",
            ["cookie.guide"] = "Paste cookies (one per line). Supports raw token, Cookie-Editor JSON, Netscape, or user:pass:cookie.",
            ["cookie.ready"] = "Ready to import...",
            ["cookie.btn_import"] = "Verify & Import",
            ["cookie.none_found"] = "No .ROBLOSECURITY cookie found in the pasted text.",
            ["cookie.checking_fmt"] = "Checking {0}/{1}...",
            ["cookie.log_ok_fmt"] = "[OK] Added: {0} (ID: {1})",
            ["cookie.log_err_fmt"] = "[ERROR] {0}",
            ["cookie.done_fmt"] = "Done: {0}/{1} valid account(s).",

            // ThemeEditorForm
            ["theme.title"] = "Customize Theme",
            ["theme.lbl_presets"] = "Quick Presets:",
            ["theme.btn_dark"] = "Logo Dark (Default)",
            ["theme.btn_light"] = "Classic Light",
            ["theme.lbl_custom"] = "Custom Colors:",
            ["theme.color_bg"] = "Background (Forms)",
            ["theme.color_surface"] = "Card Surface",
            ["theme.color_input"] = "Input Field",
            ["theme.color_fg"] = "Primary Text",
            ["theme.color_accent"] = "Primary Accent (Coral/Orange)",
            ["theme.color_accent2"] = "Secondary Accent (Cyan)",
            ["theme.color_border"] = "Border",

            // PasswordDialog
            ["pwd.lbl_password"] = "Password:",
            ["pwd.lbl_confirm"] = "Confirm:",
            ["pwd.btn_confirm"] = "Confirm",
            ["pwd.err_short"] = "Password must be at least 4 characters long.",
            ["pwd.err_mismatch"] = "Passwords do not match!",

            // StorageService errors
            ["err.invalid_accounts_format"] = "Invalid accounts.dat file format.",
            ["err.master_password_required"] = "A master password is required to unlock account data.",
            ["err.unsupported_encryption"] = "Unsupported encryption mode.",
            ["err.password_too_short"] = "Password must be at least 4 characters long.",
            ["err.invalid_encrypted_data"] = "Invalid encrypted data.",
            ["err.wrong_password_or_tampered"] = "Incorrect password or data has been modified.",

            // RobloxApiService messages
            ["api.empty_cookie"] = "Cookie is empty.",
            ["api.cookie_invalid_fmt"] = "HTTP {0}: Cookie is expired or invalid.",
            ["api.conn_err_fmt"] = "Connection error: {0}",
            ["api.no_csrf_fmt"] = "Failed to get CSRF token (HTTP {0}). Cookie may be expired.",
            ["api.no_ticket_fmt"] = "Failed to get Auth Ticket (HTTP {0}).",
            ["api.auth_conn_err_fmt"] = "Failed to connect to auth.roblox.com: {0}",
            ["api.ticket_ratelimit"] = "Rate limited by Roblox (HTTP 429). Please wait 1–2 minutes and launch with a longer delay between accounts.",
            ["api.ticket_challenge"] = "Roblox requires a manual human verification check (HTTP 403). Please open this account in Roblox App or browser, complete the check manually, and launch with a longer delay between accounts.",
            ["api.empty_username"] = "Please enter a username.",
            ["api.player_not_found"] = "Player not found.",
            ["api.invalid_place_id"] = "Invalid Place ID.",
            ["api.servers_load_fail_fmt"] = "Failed to load server list (HTTP {0}).",

            // RobloxLauncherService messages
            ["launch.no_account"] = "No account selected.",
            ["launch.exe_not_found"] = "RobloxPlayerBeta.exe was not found on this PC.",
            ["launch.global_exe_not_found"] = "Global Roblox (RobloxPlayerBeta.exe) was not found. Please install Global Roblox (not Roblox VNG) or Bloxstrap.",
            ["launch.selected_version_not_found"] = "Selected Roblox version (RobloxPlayerBeta.exe) was not found. Check Settings → Roblox Version.",
            ["launch.err_fmt"] = "Failed to launch Roblox: {0}",

            // RobloxAppImporterService messages
            ["importer.no_session"] = "No active login session found in Roblox App. Choose 'Login new account via Roblox App'.",
            ["importer.success_fmt"] = "Imported {0} account(s) from Roblox App: {1}",
            ["importer.expired"] = "Cookie in Roblox App is expired or invalid. Choose 'Login new account via Roblox App'.",

            // Optimizer UI & Actions
            ["main.btn_optimize"] = "Optimize",
            ["multi.menu_trim_ram"] = "Optimize RAM Now (Trim Working Set)",
            ["multi.menu_deep_ram"] = "Deep Clean System RAM (Admin)",
            ["multi.menu_afk_tiles"] = "Arrange Ultra-Compact AFK Tiles (320×200)",
            ["multi.menu_afk_tiles_fmt"] = "Arrange Ultra-Compact AFK Tiles ({0}×{1})",
            ["multi.menu_restore_borders"] = "Restore Borders & Normal Size (880×640)",
            ["multi.restore_borders_done_fmt"] = "Restored borders and normal size on {0} Roblox window(s).",
            ["multi.restore_borders_none"] = "No borderless or tiny Roblox windows found to restore.",
            // SettingsForm - Roblox Version selector
            ["settings.grp_version"] = "Roblox Version / Client",
            ["settings.ver_auto_global"] = "Auto — Global Roblox (Recommended)",
            ["settings.ver_auto_bloxstrap"] = "Auto — Bloxstrap",
            ["settings.ver_auto_fishstrap"] = "Auto — Fishstrap",
            ["settings.ver_auto_vng"] = "Auto — Roblox VNG",
            ["settings.ver_browse"] = "Browse...",
            ["settings.ver_not_found"] = "Not found on this PC — select another version or browse manually.",
            ["settings.ver_browse_title"] = "Select RobloxPlayerBeta.exe",
            ["settings.ver_direct_hint"] = "Specific versions launch directly via the chosen exe.",
            ["settings.btn_optimizer"] = "Graphics & RAM...",

            ["opt.title"] = "Game & Multi-Tab AFK Optimizer",
            ["opt.grp_presets"] = "Quick Presets",
            ["opt.preset_default"] = "Default",
            ["opt.preset_balanced"] = "Balanced",
            ["opt.preset_low"] = "Low Multi-Tab",
            ["opt.preset_ultra"] = "Ultra AFK",
            ["opt.sum_default"] = "Stock Roblox settings with all optimizations turned off.",
            ["opt.sum_balanced"] = "Shadows & Post-FX off, Quality 2, 60 FPS cap, auto RAM trim every 90s.",
            ["opt.sum_custom"] = "Custom configuration modified from preset.",

            ["opt.grp_graphics"] = "Graphics & FPS Settings",
            ["opt.chk_shadows"] = "Disable Shadows",
            ["opt.chk_postfx"] = "Disable Post-FX (Bloom / Blur)",
            ["opt.chk_grass"] = "Disable Grass & Wind",
            ["opt.chk_textures"] = "Lowest Texture Quality (Save RAM/VRAM)",
            ["opt.chk_dpi"] = "Disable DPI Scaling (No 4K Render)",
            ["opt.chk_mute"] = "Mute Game Audio (AFK)",
            ["opt.lbl_quality"] = "Graphics Quality:",
            ["opt.quality_auto"] = "Auto (Keep)",
            ["opt.quality_lowest"] = "1 (Lowest)",
            ["opt.quality_max"] = "10 (Max)",
            ["opt.lbl_renderer"] = "Renderer:",
            ["opt.renderer_auto"] = "Auto",
            ["opt.chk_fps"] = "FPS Cap:",

            ["opt.grp_ram"] = "RAM & CPU AFK Optimizer (Live)",
            ["opt.ram_badge_fmt"] = "Tabs: {0}  •  RAM: {1:0.0} MB",
            ["opt.chk_autotrim"] = "Auto-trim RAM (EmptyWorkingSet)",
            ["opt.chk_hard_ram_cap"] = "Soft RAM limit / tab (MB):",
            ["opt.chk_very_low_mem"] = "VeryLow RAM Prio",
            ["opt.lbl_interval"] = "Interval (sec):",
            ["opt.lbl_priority"] = "CPU Priority (AFK):",
            ["opt.prio_normal"] = "Normal",
            ["opt.prio_below"] = "Below Normal (AFK)",
            ["opt.prio_idle"] = "Idle (Ultra Low)",
            ["opt.chk_compact"] = "AFK compact tiles:",
            ["opt.chk_borderless"] = "Borderless (ultra-small)",
            ["opt.btn_trim_now"] = "Trim RAM",
            ["opt.btn_deep_ram"] = "Deep RAM",
            ["opt.btn_afk_grid"] = "AFK Grid",
            ["opt.btn_restore_win"] = "Restore Win",
            ["opt.btn_clean_cache"] = "Clean Cache",
            ["opt.btn_restore"] = "Restore Defaults",
            ["opt.btn_apply"] = "Apply & Save",

            ["opt.msg_trim_none"] = "No running Roblox processes found to optimize.",
            ["opt.msg_trim_done_fmt"] = "Optimized RAM across {0} Roblox tab(s):\n\n• Before: {1:0.0} MB\n• After: {2:0.0} MB\n• Freed: {3:0.0} MB",
            ["opt.msg_deep_ram_done_fmt"] = "System-wide deep RAM clean completed!\n\n• RAM load: {0}% → {1}%\n• Free RAM: {2:0.0} MB → {3:0.0} MB\n• Newly freed: +{4:0.0} MB",
            ["opt.msg_deep_ram_cancelled"] = "Administrator permission was cancelled.",
            ["opt.msg_deep_ram_err_fmt"] = "Could not run deep system RAM clean:\n{0}",
            ["opt.msg_cache_done_fmt"] = "Cleaned Roblox temporary cache safely:\n\n• Files deleted: {0}\n• Disk freed: {1:0.0} MB",
            ["opt.msg_restore_confirm"] = "Restore stock Roblox graphics settings and remove custom ClientAppSettings.json?",
            ["opt.msg_restore_done"] = "Restored default Roblox settings.",
            ["opt.msg_apply_done"] = "Optimization settings saved and applied!\nUpdated FramerateCap & graphics in GlobalBasicSettings_13.xml and ClientAppSettings.json across all Roblox versions.\nPlease reopen any currently running Roblox tabs for the new FPS/graphics cap to take effect.",

            // v1.1.0 AFK Automation, Max Alts & Updates
            ["main.btn_update_fmt"] = "↑ v{0}",
            ["main.tip_update_fmt"] = "New version v{0} is available on GitHub — click to open release page",
            ["multi.menu_max_alts"] = "Max Alts Mode (EcoQoS for background tabs)",
            ["multi.menu_anti_afk"] = "Auto Anti-AFK (Smart background input)",
            ["multi.menu_auto_relaunch"] = "Auto-Relaunch Crashed Tabs (Watcher)",
            ["multi.menu_rename_win"] = "Label Window Titles with Account Name",
            ["multi.menu_clear_watch_fmt"] = "Clear Relaunch Watchlist [{0}]",
            ["multi.watch_cleared"] = "Cleared auto-relaunch watchlist.",
            ["settings.chk_rename_win"] = "Label Roblox window titles with account name",
            ["settings.grp_updates"] = "Updates (v1.1.1 — GitHub Releases)",
            ["settings.chk_check_updates"] = "Check for updates on startup",
            ["settings.btn_check_updates"] = "Check Now",
            ["settings.btn_checking_updates"] = "Checking...",
            ["settings.upd_available_fmt"] = "A new version is available!\n\nCurrent: v{0}\nLatest: v{1}\n\nOpen the GitHub Releases page now?",
            ["settings.upd_uptodate_fmt"] = "You are on the latest version (v{0}).",
            ["settings.upd_error_fmt"] = "Could not check for updates:\n{0}",
            ["settings.upd_title"] = "Update Check",
            ["opt.chk_max_alts"] = "Max Alts: EcoQoS + BelowNormal CPU for background tabs (active tab Normal)",
            ["opt.grp_afk_auto"] = "AFK Automation (Anti-AFK & Auto-Relaunch)",
            ["opt.afk_status_fmt"] = "Watched: {0}  •  Pulses: {1}",
            ["opt.chk_anti_afk"] = "Anti-AFK (min):",
            ["opt.afk_mode_nudge"] = "Mouse Nudge (Safe)",
            ["opt.afk_mode_jump"] = "Space Jump",
            ["opt.afk_mode_zoom"] = "Camera Zoom (I / O)",
            ["opt.btn_test_afk"] = "Test Now",
            ["opt.msg_afk_tested_fmt"] = "Anti-AFK pulse sent to {0} background Roblox window(s).",
            ["opt.msg_afk_none"] = "No background Roblox windows found to pulse.",
            ["opt.chk_auto_relaunch"] = "Auto-relaunch on crash (check sec):",
            ["opt.btn_clear_watch_fmt"] = "Clear Watchlist ({0})",
            ["opt.chk_rename_win"] = "Label Roblox window titles with account name ([Name] - Roblox)",
            ["opt.sum_low"] = "Low textures, no grass/shadows/Post-FX, Quality 1, 30 FPS, soft trim, EcoQoS.",
            ["opt.sum_ultra"] = "Maximum AFK: 20 FPS, muted, compact tiles, EcoQoS (safe for teleports) & Anti-AFK."
        };

        private static readonly Dictionary<string, string> Vi = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            // Common
            ["common.ok"] = "Đồng ý",
            ["common.cancel"] = "Hủy",
            ["common.close"] = "Đóng",
            ["common.save"] = "Lưu",
            ["common.notice"] = "Thông báo",
            ["common.error"] = "Lỗi",
            ["common.warning"] = "Cảnh báo",
            ["common.saved"] = "Đã lưu",
            ["common.default_group"] = "Mặc định",
            ["common.on"] = "BẬT",
            ["common.off"] = "TẮT",

            // Presence
            ["presence.unknown"] = "Chưa rõ",
            ["presence.offline"] = "Ngoại tuyến",
            ["presence.online"] = "Trực tuyến",
            ["presence.ingame"] = "Đang chơi",
            ["presence.studio"] = "Studio",

            // Program
            ["prog.already_running"] = "Roblox Multi Tab đang chạy rồi!",
            ["prog.unlock_title"] = "Mở khóa dữ liệu",
            ["prog.unlock_msg"] = "Dữ liệu tài khoản đã được khóa bằng mật khẩu chính.\nVui lòng nhập mật khẩu để mở:",
            ["prog.unlock_wrong_title"] = "Lỗi mở khóa",
            ["prog.unlock_wrong_msg"] = "Mật khẩu không đúng! Vui lòng thử lại.",

            // MainForm header & status
            ["main.title"] = "Roblox Multi Tab",
            ["main.title_fmt"] = "Roblox Multi Tab v1.1.1  |  Đa tab: {0}  |  Đang mở: {1} tab",
            ["main.tip_discord"] = "Tham gia server Discord chính thức",
            ["main.founder_label"] = "Người sáng lập:",
            ["main.pill_multi_fmt"] = "Đa tab: {0}",
            ["main.pill_lock_fmt"] = "Khóa 773: {0}",
            ["main.pill_tabs_fmt"] = "Tab: {0}",
            ["main.btn_theme"] = "Giao diện",
            ["main.btn_settings"] = "Cài đặt",

            // Left panel (Accounts)
            ["main.accounts_header"] = "Tài khoản",
            ["main.search_placeholder"] = "Tìm tài khoản...",
            ["main.col_username"] = "Tên tài khoản",
            ["main.col_alias"] = "Biệt danh",
            ["main.col_desc"] = "Mô tả",
            ["main.col_status"] = "Trạng thái",
            ["main.btn_add"] = "+ Thêm tài khoản",
            ["main.btn_add_waiting"] = "Đang chờ...",
            ["main.btn_remove"] = "Xóa",
            ["main.chk_hide_names"] = "Ẩn tên",
            ["main.btn_multitab"] = "Đa tab",

            // Right Card 1: Game Launcher
            ["main.launcher_header"] = "Khởi chạy Game",
            ["main.no_game"] = "Chưa chọn game",
            ["main.lbl_place_id"] = "Place ID",
            ["main.lbl_job_id"] = "Job ID / Link VIP",
            ["main.btn_shuffle"] = "Ngẫu",
            ["main.tip_shuffle"] = "Tự chọn server ngẫu nhiên khi bỏ trống Job ID",
            ["main.tip_save_place"] = "Lưu Place ID & Job ID riêng cho tài khoản đang chọn",
            ["main.btn_join"] = "▶  Vào Game",
            ["main.btn_cancel_join_fmt"] = "Hủy ({0}/{1}): {2}",
            ["main.btn_waiting_compact"] = "Chờ tải game...",
            ["main.btn_server_list"] = "Danh sách SV",
            ["main.lbl_follow"] = "Theo dõi",
            ["main.follow_placeholder"] = "Tên người chơi hoặc User ID...",
            ["main.btn_follow"] = "Theo dõi",

            // Right Card 2: Account Details & Windows
            ["main.details_header"] = "Chi tiết & Cửa sổ",
            ["main.alias_placeholder"] = "Biệt danh...",
            ["main.btn_set_alias"] = "Đặt biệt danh",
            ["main.desc_placeholder"] = "Ghi chú hoặc mô tả tài khoản...",
            ["main.btn_save_desc"] = "Lưu mô tả",
            ["main.btn_arrange_grid"] = "Xếp lưới tab",

            // Add Account menu & dialog
            ["add.menu_app_login"] = "Đăng nhập tài khoản mới qua Roblox App",
            ["add.menu_app_import"] = "Lấy tài khoản đang đăng nhập trong Roblox App",
            ["add.menu_cookie"] = "Nhập bằng Cookie",
            ["add.menu_web"] = "Mở trang web đăng nhập",
            ["add.dlg_title"] = "Thêm tài khoản Roblox",
            ["add.dlg_opt1"] = "1. Đăng nhập tài khoản mới qua Roblox App",
            ["add.dlg_opt2"] = "2. Lấy tài khoản đang đăng nhập trong Roblox App",
            ["add.dlg_opt3"] = "3. Nhập bằng Cookie",
            ["add.dlg_opt4"] = "4. Mở trang web đăng nhập trên Edge/Chrome",
            ["add.success_fmt"] = "Đã thêm thành công tài khoản: {0}!",
            ["add.drag_success_fmt"] = "Đã kéo thả & thêm thành công {0} tài khoản!",
            ["add.app_login_err_fmt"] = "Không thể mở Roblox App để đăng nhập:\n{0}",
            ["add.app_import_title"] = "Lấy tài khoản từ Roblox App",
            ["add.browser_err_fmt"] = "Không thể mở trình duyệt: {0}",

            // Multi-Tab menu
            ["multi.menu_toggle"] = "Bật/Tắt chế độ Multi-Roblox",
            ["multi.menu_unlock_now"] = "Mở khóa Đa Tab ngay (Gỡ Singleton)",
            ["multi.menu_direct"] = "Chế độ Direct Join (RobloxPlayerBeta.exe)",
            ["multi.menu_grid_fmt"] = "Sắp xếp dạng Lưới (Grid) [{0} tab]",
            ["multi.menu_cascade"] = "Sắp xếp các tab xếp chồng (Cascade)",
            ["multi.menu_minimize"] = "Thu nhỏ tất cả tab Roblox",
            ["multi.menu_close_all_fmt"] = "Đóng tất cả tab Roblox [{0} tab]",
            ["multi.unlock_title"] = "Mở khóa Đa Tab",
            ["multi.unlock_done_fmt"] = "Đã mở khóa Multi-Instance thành công!\n\n• Số tab Roblox đang chạy: {0}\n• Số khóa Singleton vừa gỡ: {1}\n• Khóa chống lỗi 773: {2}",
            ["multi.no_tabs"] = "Hiện chưa có tab Roblox nào đang mở.",
            ["multi.no_tabs_arrange"] = "Hiện chưa có tab Roblox nào đang mở để sắp xếp.",
            ["multi.arrange_title"] = "Sắp xếp tab",
            ["multi.close_all_title"] = "Đóng tất cả",
            ["multi.close_all_confirm_fmt"] = "Bạn có chắc muốn đóng toàn bộ {0} tab Roblox đang mở?",

            // Account context menu
            ["ctx.join"] = "Vào game bằng tài khoản đã chọn",
            ["ctx.expand_win"] = "Phóng to / khôi phục cửa sổ tab này",
            ["ctx.expand_not_found"] = "Không tìm thấy cửa sổ Roblox nào đang mở cho tài khoản này.",
            ["ctx.move_group"] = "Đổi nhóm tài khoản...",
            ["ctx.toggle_group"] = "Bật/Tắt hiển thị theo nhóm",
            ["ctx.refresh_status"] = "Cập nhật trạng thái (Online/Đang chơi)",
            ["ctx.check_robux"] = "Xem số Robux",
            ["ctx.copy_user"] = "Sao chép Tên tài khoản",
            ["ctx.copy_id"] = "Sao chép User ID",
            ["ctx.copy_cookie"] = "Sao chép Cookie (.ROBLOSECURITY)",
            ["ctx.delete"] = "Xóa tài khoản",
            ["ctx.robux_title"] = "Thông tin Robux",
            ["ctx.robux_fmt"] = "Tài khoản {0} hiện có: {1:N0} Robux.",
            ["ctx.cookie_warn_title"] = "Cảnh báo bảo mật",
            ["ctx.cookie_warn_msg"] = "Cookie (.ROBLOSECURITY) có toàn quyền truy cập tài khoản!\nKhông bao giờ gửi nó cho người khác. Tiếp tục sao chép?",

            // MainForm dialogs / validation
            ["main.remove_title"] = "Xóa tài khoản",
            ["main.remove_one_fmt"] = "Bạn có chắc muốn xóa tài khoản '{0}'?",
            ["main.remove_many_fmt"] = "Bạn có chắc muốn xóa {0} tài khoản đã chọn?",
            ["main.saved_place_fmt"] = "Đã lưu Place ID / Job ID cho {0} tài khoản.",
            ["main.group_title"] = "Đổi nhóm tài khoản",
            ["main.group_prompt"] = "Nhập tên nhóm (ví dụ: 01 Acc Chính, 02 Acc Farm):",
            ["main.server_need_place"] = "Vui lòng nhập Place ID hợp lệ trước khi xem danh sách server.",
            ["main.join_need_account"] = "Vui lòng chọn ít nhất 1 tài khoản (giữ Ctrl hoặc Shift để chọn nhiều tài khoản mở nhiều tab).",
            ["main.join_invalid_place"] = "Place ID chưa hợp lệ! Hãy nhập mã Place ID hoặc dán link game Roblox.",
            ["main.join_failed_title"] = "Không thể vào game",
            ["main.follow_need_account"] = "Vui lòng chọn ít nhất 1 tài khoản để Theo dõi.",
            ["main.follow_not_found_fmt"] = "Không tìm thấy người chơi: {0}",

            // SettingsForm
            ["settings.title"] = "Cài đặt hệ thống",
            ["settings.grp_language"] = "Ngôn ngữ / Language",
            ["settings.lbl_language"] = "Ngôn ngữ hiển thị:",
            ["settings.lang_hint"] = "Thay đổi áp dụng ngay trên tất cả cửa sổ đang mở.",
            ["settings.grp_multi"] = "Mở nhiều tab & Khởi chạy",
            ["settings.chk_multi"] = "Bật Multi-Roblox (Mở nhiều tab đồng thời)",
            ["settings.chk_direct"] = "Direct Join (Chạy thẳng RobloxPlayerBeta.exe)",
            ["settings.chk_autoclose"] = "Tự đóng tab cũ nếu mở trùng cùng 1 tài khoản",
            ["settings.chk_lock_cookies"] = "Khóa RobloxCookies.dat (Hạn chế lỗi 773)",
            ["settings.lbl_delay"] = "Độ trễ giữa các tab (giây):",
            ["settings.grp_fps"] = "Hiệu năng (FPS Unlocker)",
            ["settings.chk_fps"] = "Giới hạn FPS tùy chỉnh:",
            ["settings.grp_security"] = "Bảo mật dữ liệu tài khoản (accounts.dat)",
            ["settings.sec_master"] = "Đang khóa bằng Mật khẩu chính\n(AES-256-CBC + HMAC-SHA256)",
            ["settings.sec_dpapi"] = "Đang mã hóa Windows DPAPI\n(Chỉ tài khoản Windows này mở được)",
            ["settings.btn_remove_pwd"] = "Gỡ mật khẩu chính",
            ["settings.btn_set_pwd"] = "Đặt mật khẩu chính",
            ["settings.btn_save"] = "Lưu cài đặt",
            ["settings.sec_title"] = "Bảo mật",
            ["settings.sec_remove_confirm"] = "Bạn muốn gỡ mật khẩu chính và chuyển về mã hóa Windows DPAPI?",
            ["settings.sec_removed"] = "Đã gỡ mật khẩu chính.",
            ["settings.sec_set_title"] = "Đặt mật khẩu chính",
            ["settings.sec_set_msg"] = "Mật khẩu này sẽ dùng để mã hóa accounts.dat.\nHãy ghi nhớ kỹ vì không thể khôi phục nếu quên!",
            ["settings.sec_set_done"] = "Đã khóa dữ liệu bằng Mật khẩu chính thành công!",

            // ServerListForm
            ["server.title"] = "Danh sách Server",
            ["server.btn_refresh"] = "Làm mới",
            ["server.btn_next"] = "Trang sau",
            ["server.btn_lowest"] = "SV ít người nhất",
            ["server.col_job"] = "Job ID",
            ["server.col_players"] = "Người chơi",
            ["server.col_ping"] = "Ping",
            ["server.col_fps"] = "FPS",
            ["server.btn_use_job"] = "Điền Job ID",
            ["server.btn_join_now"] = "Vào server này ngay",
            ["server.invalid_place"] = "Place ID chưa hợp lệ.",
            ["server.loading"] = "Đang tải...",
            ["server.loaded_fmt"] = "Đã tải {0} server.",

            // ImportCookieForm
            ["cookie.title"] = "Nhập tài khoản bằng Cookie (.ROBLOSECURITY)",
            ["cookie.guide"] = "Dán Cookie (mỗi dòng 1 tài khoản). Hỗ trợ dán trực tiếp Cookie thô, Cookie-Editor JSON, Netscape hoặc user:pass:cookie.",
            ["cookie.ready"] = "Sẵn sàng nhập...",
            ["cookie.btn_import"] = "Kiểm tra & Nhập",
            ["cookie.none_found"] = "Không tìm thấy Cookie (.ROBLOSECURITY) nào trong nội dung đã dán.",
            ["cookie.checking_fmt"] = "Đang kiểm tra {0}/{1}...",
            ["cookie.log_ok_fmt"] = "[OK] Đã thêm: {0} (ID: {1})",
            ["cookie.log_err_fmt"] = "[LỖI] {0}",
            ["cookie.done_fmt"] = "Hoàn tất: {0}/{1} tài khoản hợp lệ.",

            // ThemeEditorForm
            ["theme.title"] = "Tùy chỉnh giao diện (Theme)",
            ["theme.lbl_presets"] = "Chế độ nhanh:",
            ["theme.btn_dark"] = "Tối theo Logo (Mặc định)",
            ["theme.btn_light"] = "Sáng cổ điển",
            ["theme.lbl_custom"] = "Tùy chỉnh từng màu:",
            ["theme.color_bg"] = "Màu nền chính (Forms)",
            ["theme.color_surface"] = "Màu nền thẻ / bảng (Card)",
            ["theme.color_input"] = "Màu ô nhập liệu (Input)",
            ["theme.color_fg"] = "Màu chữ (Foreground)",
            ["theme.color_accent"] = "Màu nhấn chính (Cam / Đỏ san hô)",
            ["theme.color_accent2"] = "Màu nhấn phụ (Xanh Cyan)",
            ["theme.color_border"] = "Màu viền (Border)",

            // PasswordDialog
            ["pwd.lbl_password"] = "Mật khẩu:",
            ["pwd.lbl_confirm"] = "Nhập lại:",
            ["pwd.btn_confirm"] = "Xác nhận",
            ["pwd.err_short"] = "Mật khẩu phải có ít nhất 4 ký tự.",
            ["pwd.err_mismatch"] = "Hai mật khẩu không khớp nhau!",

            // StorageService errors
            ["err.invalid_accounts_format"] = "Tệp accounts.dat không đúng định dạng.",
            ["err.master_password_required"] = "Cần mật khẩu chính để mở khóa dữ liệu.",
            ["err.unsupported_encryption"] = "Chế độ mã hóa không được hỗ trợ.",
            ["err.password_too_short"] = "Mật khẩu phải có ít nhất 4 ký tự.",
            ["err.invalid_encrypted_data"] = "Dữ liệu mã hóa không hợp lệ.",
            ["err.wrong_password_or_tampered"] = "Mật khẩu không đúng hoặc dữ liệu đã bị chỉnh sửa.",

            // RobloxApiService messages
            ["api.empty_cookie"] = "Cookie trống.",
            ["api.cookie_invalid_fmt"] = "HTTP {0}: Cookie hết hạn hoặc không hợp lệ.",
            ["api.conn_err_fmt"] = "Lỗi kết nối: {0}",
            ["api.no_csrf_fmt"] = "Không lấy được CSRF token (HTTP {0}). Có thể Cookie đã hết hạn.",
            ["api.no_ticket_fmt"] = "Không lấy được Auth Ticket (HTTP {0}).",
            ["api.auth_conn_err_fmt"] = "Lỗi kết nối auth.roblox.com: {0}",
            ["api.ticket_ratelimit"] = "Roblox tạm giới hạn tần suất (HTTP 429). Vui lòng đợi 1–2 phút và tăng độ trễ giữa các tab.",
            ["api.ticket_challenge"] = "Roblox yêu cầu xác minh người thật thủ công (HTTP 403). Vui lòng mở tài khoản này trong Roblox App hoặc trình duyệt để tự hoàn tất xác minh, sau đó tăng độ trễ giữa các tab.",
            ["api.empty_username"] = "Chưa nhập tên người chơi.",
            ["api.player_not_found"] = "Không tìm thấy người chơi này.",
            ["api.invalid_place_id"] = "Place ID không hợp lệ.",
            ["api.servers_load_fail_fmt"] = "Không tải được danh sách server (HTTP {0}).",

            // RobloxLauncherService messages
            ["launch.no_account"] = "Chưa chọn tài khoản.",
            ["launch.exe_not_found"] = "Không tìm thấy RobloxPlayerBeta.exe trên máy.",
            ["launch.global_exe_not_found"] = "Không tìm thấy Roblox bản quốc tế (RobloxPlayerBeta.exe). Vui lòng cài Roblox bản quốc tế (không dùng bản VNG) hoặc Bloxstrap.",
            ["launch.selected_version_not_found"] = "Không tìm thấy phiên bản Roblox đã chọn (RobloxPlayerBeta.exe). Kiểm tra lại Cài đặt → Phiên bản Roblox.",
            ["launch.err_fmt"] = "Lỗi mở Roblox: {0}",

            // RobloxAppImporterService messages
            ["importer.no_session"] = "Không tìm thấy phiên đăng nhập nào trong Roblox App. Hãy chọn 'Đăng nhập tài khoản mới qua Roblox App'.",
            ["importer.success_fmt"] = "Đã lấy thành công {0} tài khoản từ Roblox App: {1}",
            ["importer.expired"] = "Cookie trong Roblox App đã hết hạn hoặc không hợp lệ. Hãy chọn 'Đăng nhập tài khoản mới qua Roblox App'.",

            // Optimizer UI & Actions
            ["main.btn_optimize"] = "Tối ưu",
            ["multi.menu_trim_ram"] = "Giải phóng RAM ngay (Trim Working Set)",
            ["multi.menu_deep_ram"] = "Dọn sâu RAM hệ thống (Admin)",
            ["multi.menu_afk_tiles"] = "Xếp cửa sổ AFK siêu gọn (320×200)",
            ["multi.menu_afk_tiles_fmt"] = "Xếp cửa sổ AFK siêu gọn ({0}×{1})",
            ["multi.menu_restore_borders"] = "Khôi phục viền & kích thước gốc (880×640)",
            ["multi.restore_borders_done_fmt"] = "Đã khôi phục viền & kích thước bình thường cho {0} cửa sổ Roblox.",
            ["multi.restore_borders_none"] = "Không có cửa sổ Roblox ẩn viền hoặc thu nhỏ nào cần khôi phục.",
            // SettingsForm - Roblox Version selector
            ["settings.grp_version"] = "Phiên bản Roblox / Client",
            ["settings.ver_auto_global"] = "Tự động — Roblox Quốc tế (Khuyên dùng)",
            ["settings.ver_auto_bloxstrap"] = "Tự động — Bloxstrap",
            ["settings.ver_auto_fishstrap"] = "Tự động — Fishstrap",
            ["settings.ver_auto_vng"] = "Tự động — Roblox VNG",
            ["settings.ver_browse"] = "Chọn file",
            ["settings.ver_not_found"] = "Không tìm thấy trên máy — hãy chọn bản khác hoặc duyệt thủ công.",
            ["settings.ver_browse_title"] = "Chọn file RobloxPlayerBeta.exe",
            ["settings.ver_direct_hint"] = "Chọn phiên bản cụ thể sẽ tự chạy trực tiếp file exe đó.",
            ["settings.btn_optimizer"] = "Đồ họa & RAM...",

            ["opt.title"] = "Tối ưu Game & Treo máy AFK",
            ["opt.grp_presets"] = "Cấu hình nhanh",
            ["opt.preset_default"] = "Mặc định",
            ["opt.preset_balanced"] = "Cân bằng",
            ["opt.preset_low"] = "Nhẹ đa tab",
            ["opt.preset_ultra"] = "Siêu AFK",
            ["opt.sum_default"] = "Giữ nguyên cài đặt gốc của Roblox, tắt toàn bộ tùy chỉnh tối ưu.",
            ["opt.sum_balanced"] = "Tắt bóng & hiệu ứng Post-FX, đồ họa 2, giới hạn 60 FPS, tự dọn RAM mỗi 90 giây.",
            ["opt.sum_custom"] = "Cấu hình tùy chỉnh (đã thay đổi so với cấu hình nhanh).",

            ["opt.grp_graphics"] = "Đồ họa & FPS",
            ["opt.chk_shadows"] = "Tắt bóng đổ (Shadows)",
            ["opt.chk_postfx"] = "Tắt hiệu ứng Post-FX (Bloom/Blur)",
            ["opt.chk_grass"] = "Tắt cỏ & gió (Grass & Wind)",
            ["opt.chk_textures"] = "Giảm chất lượng Texture (Tiết kiệm RAM)",
            ["opt.chk_dpi"] = "Tắt DPI Scaling (Tránh render 4K)",
            ["opt.chk_mute"] = "Tắt âm thanh game (AFK)",
            ["opt.lbl_quality"] = "Mức đồ họa:",
            ["opt.quality_auto"] = "Tự động (Giữ nguyên)",
            ["opt.quality_lowest"] = "1 (Thấp nhất)",
            ["opt.quality_max"] = "10 (Tối đa)",
            ["opt.lbl_renderer"] = "Renderer:",
            ["opt.renderer_auto"] = "Tự động",
            ["opt.chk_fps"] = "Giới hạn FPS:",

            ["opt.grp_ram"] = "Tối ưu RAM & CPU trực tiếp (AFK)",
            ["opt.ram_badge_fmt"] = "Tab: {0}  •  RAM: {1:0.0} MB",
            ["opt.chk_autotrim"] = "Tự động dọn RAM (EmptyWorkingSet)",
            ["opt.chk_hard_ram_cap"] = "Giới hạn RAM mềm / tab (MB):",
            ["opt.chk_very_low_mem"] = "Ưu tiên RAM thấp",
            ["opt.lbl_interval"] = "Chu kỳ (giây):",
            ["opt.lbl_priority"] = "Ưu tiên CPU (AFK):",
            ["opt.prio_normal"] = "Bình thường",
            ["opt.prio_below"] = "Dưới bình thường (AFK)",
            ["opt.prio_idle"] = "Thấp nhất (Idle)",
            ["opt.chk_compact"] = "Xếp AFK siêu gọn:",
            ["opt.chk_borderless"] = "Ẩn viền (siêu nhỏ)",
            ["opt.btn_trim_now"] = "Dọn RAM",
            ["opt.btn_deep_ram"] = "Dọn sâu",
            ["opt.btn_afk_grid"] = "Xếp gọn",
            ["opt.btn_restore_win"] = "Mở rộng",
            ["opt.btn_clean_cache"] = "Dọn Cache",
            ["opt.btn_restore"] = "Khôi phục gốc",
            ["opt.btn_apply"] = "Áp dụng & Lưu",

            ["opt.msg_trim_none"] = "Hiện chưa có tiến trình Roblox nào đang chạy để dọn RAM.",
            ["opt.msg_trim_done_fmt"] = "Đã tối ưu RAM cho {0} tab Roblox:\n\n• Trước: {1:0.0} MB\n• Sau: {2:0.0} MB\n• Đã giải phóng: {3:0.0} MB",
            ["opt.msg_deep_ram_done_fmt"] = "Đã dọn sâu RAM toàn hệ thống!\n\n• Mức dùng RAM: {0}% → {1}%\n• RAM trống: {2:0.0} MB → {3:0.0} MB\n• Đã giải phóng thêm: +{4:0.0} MB",
            ["opt.msg_deep_ram_cancelled"] = "Bạn đã hủy quyền Administrator.",
            ["opt.msg_deep_ram_err_fmt"] = "Không thể dọn sâu RAM hệ thống:\n{0}",
            ["opt.msg_cache_done_fmt"] = "Đã dọn sạch bộ nhớ đệm tạm của Roblox:\n\n• Số file đã xóa: {0}\n• Dung lượng giải phóng: {1:0.0} MB",
            ["opt.msg_restore_confirm"] = "Khôi phục cài đặt đồ họa Roblox gốc và xóa ClientAppSettings.json tùy chỉnh?",
            ["opt.msg_restore_done"] = "Đã khôi phục cài đặt gốc của Roblox.",
            ["opt.msg_apply_done"] = "Đã lưu & áp dụng cấu hình tối ưu!\nĐã cập nhật FramerateCap & đồ họa trực tiếp vào GlobalBasicSettings_13.xml và ClientAppSettings.json cho tất cả phiên bản Roblox.\nHãy đóng và mở lại các tab Roblox đang chạy để FPS/đồ họa mới có hiệu lực.",

            // v1.1.0 AFK Automation, Max Alts & Updates
            ["main.btn_update_fmt"] = "↑ v{0}",
            ["main.tip_update_fmt"] = "Đã có phiên bản mới v{0} trên GitHub — nhấn để mở trang tải",
            ["multi.menu_max_alts"] = "Chế độ Max Alts (EcoQoS cho tab nền)",
            ["multi.menu_anti_afk"] = "Tự động Anti-AFK (Chống kick 20 phút)",
            ["multi.menu_auto_relaunch"] = "Tự mở lại tab bị văng (Watcher)",
            ["multi.menu_rename_win"] = "Đổi tiêu đề cửa sổ theo tên tài khoản",
            ["multi.menu_clear_watch_fmt"] = "Xóa danh sách theo dõi [{0}]",
            ["multi.watch_cleared"] = "Đã xóa danh sách theo dõi tự mở lại.",
            ["settings.chk_rename_win"] = "Đổi tiêu đề cửa sổ Roblox theo tên tài khoản",
            ["settings.grp_updates"] = "Cập nhật (v1.1.1 — GitHub Releases)",
            ["settings.chk_check_updates"] = "Tự kiểm tra bản mới khi mở app",
            ["settings.btn_check_updates"] = "Kiểm tra ngay",
            ["settings.btn_checking_updates"] = "Đang kiểm tra...",
            ["settings.upd_available_fmt"] = "Đã có phiên bản mới!\n\nHiện tại: v{0}\nMới nhất: v{1}\n\nMở trang GitHub Releases ngay?",
            ["settings.upd_uptodate_fmt"] = "Bạn đang dùng phiên bản mới nhất (v{0}).",
            ["settings.upd_error_fmt"] = "Không thể kiểm tra bản cập nhật:\n{0}",
            ["settings.upd_title"] = "Kiểm tra cập nhật",
            ["opt.chk_max_alts"] = "Max Alts: EcoQoS + CPU BelowNormal cho tab nền (tab đang chơi Normal)",
            ["opt.grp_afk_auto"] = "Tự động hóa AFK (Anti-AFK & Tự mở lại)",
            ["opt.afk_status_fmt"] = "Theo dõi: {0}  •  Nhịp: {1}",
            ["opt.chk_anti_afk"] = "Anti-AFK (phút):",
            ["opt.afk_mode_nudge"] = "Nhích chuột (An toàn)",
            ["opt.afk_mode_jump"] = "Nhảy (Space)",
            ["opt.afk_mode_zoom"] = "Zoom camera (I / O)",
            ["opt.btn_test_afk"] = "Thử ngay",
            ["opt.msg_afk_tested_fmt"] = "Đã gửi nhịp Anti-AFK tới {0} cửa sổ Roblox chạy nền.",
            ["opt.msg_afk_none"] = "Không có cửa sổ Roblox chạy nền nào để thử.",
            ["opt.chk_auto_relaunch"] = "Tự mở lại khi văng (kiểm tra giây):",
            ["opt.btn_clear_watch_fmt"] = "Xóa theo dõi ({0})",
            ["opt.chk_rename_win"] = "Đổi tiêu đề cửa sổ Roblox theo tên tài khoản ([Tên] - Roblox)",
            ["opt.sum_low"] = "Texture thấp, tắt cỏ/bóng/Post-FX, đồ họa 1, 30 FPS, dọn mềm, EcoQoS.",
            ["opt.sum_ultra"] = "Tối đa treo máy: 20 FPS, tắt tiếng, gọn tab, EcoQoS (an toàn chuyển map) & Anti-AFK."
        };

        public static void SetLanguage(string code)
        {
            if (string.Equals(code, "vi", StringComparison.OrdinalIgnoreCase))
                CurrentLanguage = "vi";
            else
                CurrentLanguage = "en";
        }

        public static string T(string key)
        {
            if (string.IsNullOrEmpty(key)) return string.Empty;
            var dict = CurrentLanguage == "vi" ? Vi : En;
            if (dict.TryGetValue(key, out string val)) return val;
            if (En.TryGetValue(key, out string fallback)) return fallback;
            return key;
        }

        public static string F(string key, params object[] args)
        {
            string fmt = T(key);
            try { return string.Format(fmt, args); }
            catch { return fmt; }
        }

        public static string PresenceName(int presenceType)
        {
            return presenceType switch
            {
                2 => T("presence.ingame"),
                1 => T("presence.online"),
                3 => T("presence.studio"),
                0 => T("presence.offline"),
                _ => T("presence.unknown")
            };
        }

        public static IReadOnlyDictionary<string, string> GetDictionary(string lang)
        {
            return string.Equals(lang, "vi", StringComparison.OrdinalIgnoreCase) ? Vi : En;
        }
    }
}
