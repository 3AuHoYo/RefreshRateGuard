using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("RefreshRateGuard")]
[assembly: AssemblyProduct("RefreshRateGuard")]
[assembly: AssemblyDescription("Lightweight Windows multi-monitor refresh rate guard (Material Design 3) - Codename Truman")]
[assembly: AssemblyVersion("1.1.0.0")]
[assembly: AssemblyFileVersion("1.1.0.0")]
[assembly: AssemblyInformationalVersion("1.1.0-Truman")]

namespace RefreshRateGuardApp
{
    static class Program
    {
        public const string AppVersion = "v1.1.0";
        public const string AppCodename = "Truman";

        private const string MutexName = "Local\\RefreshRateGuard_SingleInstance";
        private const string ShowEventName = "Local\\RefreshRateGuard_ShowWindow";

        private static Mutex mutex;
        private static EventWaitHandle showEvent;

        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        static void Main(string[] args)
        {
            try { SetProcessDPIAware(); } catch { }

            bool startMinimized = false;
            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    string a = args[i] == null ? "" : args[i].Trim().ToLowerInvariant();
                    if (a == "--minimized" || a == "--silent" || a == "/minimized")
                    {
                        startMinimized = true;
                    }
                }
            }

            bool createdNew;
            mutex = new Mutex(true, MutexName, out createdNew);
            if (!createdNew)
            {
                try
                {
                    EventWaitHandle existingEvent = EventWaitHandle.OpenExisting(ShowEventName);
                    existingEvent.Set();
                    existingEvent.Dispose();
                }
                catch { }
                return;
            }

            bool eventCreated;
            showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName, out eventCreated);

            try
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                using (MainForm form = new MainForm(startMinimized, showEvent))
                {
                    Application.Run(form);
                }
            }
            finally
            {
                if (showEvent != null)
                {
                    try { showEvent.Dispose(); } catch { }
                }
                if (mutex != null)
                {
                    try { mutex.ReleaseMutex(); } catch { }
                    mutex.Dispose();
                }
            }
        }
    }

    // =========================================================================
    // Trilingual Localization (English / Simplified Chinese / Traditional Chinese)
    // =========================================================================
    public static class I18n
    {
        public static string CurrentLang = "en";

        private static readonly Dictionary<string, string[]> Dict = BuildDict();

        public static string NormalizeSetting(string value)
        {
            if (string.IsNullOrEmpty(value)) return "auto";
            string v = value.Trim().ToLowerInvariant();
            if (v == "zh-cn" || v == "zh-hans" || v == "zh_cn") return "zh-CN";
            if (v == "zh-tw" || v == "zh-hk" || v == "zh-mo" || v == "zh-hant" || v == "zh_tw") return "zh-TW";
            if (v == "en" || v.StartsWith("en-")) return "en";
            return "auto";
        }

        public static string ResolveLanguage(string setting)
        {
            string norm = NormalizeSetting(setting);
            if (norm != "auto") return norm;

            string ui = "";
            try { ui = CultureInfo.CurrentUICulture.Name; } catch { }
            if (string.IsNullOrEmpty(ui))
            {
                try { ui = CultureInfo.InstalledUICulture.Name; } catch { }
            }
            return MapCultureToLang(ui);
        }

        private static string MapCultureToLang(string cultureName)
        {
            if (string.IsNullOrEmpty(cultureName)) return "en";
            string c = cultureName.ToLowerInvariant();
            if (c.StartsWith("zh-tw") || c.StartsWith("zh-hk") || c.StartsWith("zh-mo") || c.Contains("hant"))
                return "zh-TW";
            if (c.StartsWith("zh"))
                return "zh-CN";
            return "en";
        }

        public static string T(string key)
        {
            string[] entry;
            if (!Dict.TryGetValue(key, out entry)) return key;
            if (CurrentLang == "zh-CN") return entry[0];
            if (CurrentLang == "zh-TW") return entry[1];
            return entry[2];
        }

        // Array order: [0]=zh-CN, [1]=zh-TW, [2]=en
        private static Dictionary<string, string[]> BuildDict()
        {
            Dictionary<string, string[]> d = new Dictionary<string, string[]>();
            d["window_title"] = new string[] {
                "刷新率守护 v1.1.0 (Truman)",
                "更新率守護 v1.1.0 (Truman)",
                "RefreshRateGuard v1.1.0 (Truman)"
            };
            d["nav_displays"] = new string[] { "显示器", "顯示器", "Displays" };
            d["nav_settings"] = new string[] { "设置", "設定", "Settings" };
            d["nav_logs"] = new string[] { "日志", "記錄", "Logs" };

            d["tip_theme"] = new string[] { "切换浅色 / 深色主题", "切換淺色 / 深色主題", "Toggle light / dark theme" };
            d["tip_pause"] = new string[] { "暂停 / 恢复自动守护", "暫停 / 恢復自動守護", "Pause / resume guard" };

            d["title_displays"] = new string[] { "显示器守护", "顯示器守護", "Display Guard" };
            d["sub_displays"] = new string[] { "按显示器型号独立锁定目标分辨率与刷新率", "依顯示器型號獨立鎖定目標解析度與更新率", "Lock target resolution and refresh rate per monitor" };
            d["title_settings"] = new string[] { "设置与外观", "設定與外觀", "Settings & Appearance" };
            d["sub_settings"] = new string[] { "配置语言、检测策略、主题配色与图标 Logo", "設定語言、偵測策略、主題配色與圖示 Logo", "Configure language, polling policy, theme, and logo" };
            d["title_logs"] = new string[] { "运行日志", "執行記錄", "Activity Logs" };
            d["sub_logs"] = new string[] { "查看刷新率变更、防闪屏冷却与守护事件", "檢視更新率變更、防閃爍冷卻與守護事件", "Inspect refresh rate changes, cooldowns, and events" };

            d["status_active"] = new string[] { "守护运行中", "守護執行中", "Active" };
            d["status_paused"] = new string[] { "已暂停", "已暫停", "Paused" };
            d["status_cooldown_fmt"] = new string[] { "冷却中 {0}s", "冷卻中 {0}s", "Cooldown {0}s" };
            d["tray_active"] = new string[] { "守护中", "守護中", "Active" };
            d["tray_paused"] = new string[] { "已暂停", "已暫停", "Paused" };
            d["tray_cooldown"] = new string[] { "冷却中", "冷卻中", "Cooldown" };
            d["tray_p_short"] = new string[] { "主", "主", "P:" };
            d["tray_s_short"] = new string[] { "副", "副", "S:" };

            d["btn_restore_all"] = new string[] { "立即恢复全部", "立即還原全部", "Restore All" };
            d["btn_redetect"] = new string[] { "重新检测屏幕", "重新偵測螢幕", "Detect Displays" };
            d["btn_refresh"] = new string[] { "刷新状态", "重新整理", "Refresh" };
            d["btn_restore_one"] = new string[] { "恢复此屏", "還原此螢幕", "Restore" };
            d["btn_browse"] = new string[] { "自选图片...", "自選圖片...", "Browse..." };
            d["btn_open_folder"] = new string[] { "打开目录", "開啟資料夾", "Open Folder" };
            d["btn_clear_log"] = new string[] { "清空日志", "清除記錄", "Clear Logs" };

            d["hint_tray"] = new string[] {
                "点击窗口 × 缩回托盘继续守护 · 右键托盘可彻底退出",
                "點擊視窗 × 縮回系統匣繼續守護 · 右鍵圖示可徹底結束",
                "Close to hide in tray · Right-click tray icon to exit"
            };

            d["role_primary"] = new string[] { "主屏", "主螢幕", "Primary" };
            d["role_secondary"] = new string[] { "副屏", "副螢幕", "Secondary" };
            d["lbl_target_res"] = new string[] { "目标分辨率", "目標解析度", "Resolution" };
            d["lbl_target_hz"] = new string[] { "目标刷新率", "目標更新率", "Refresh" };

            d["card_policy"] = new string[] { "守护策略", "守護策略", "Guard Policy" };
            d["card_logo"] = new string[] { "应用图标 Logo", "應用程式圖示 Logo", "App Logo" };
            d["card_logs"] = new string[] { "guard.log · 最近 200 条记录", "guard.log · 最近 200 筆記錄", "guard.log · Last 200 entries" };

            d["set_lang_title"] = new string[] { "界面语言", "介面語言", "Language" };
            d["set_lang_sub"] = new string[] { "默认自动跟随 Windows 系统显示语言", "預設自動跟隨 Windows 系統顯示語言", "Auto-detects Windows display language by default" };
            d["lang_auto"] = new string[] { "自动检测", "自動偵測", "Auto-detect" };

            d["set_poll_title"] = new string[] { "后台检测间隔", "背景偵測間隔", "Check interval" };
            d["set_poll_sub"] = new string[] { "定期校验各已启用屏幕的当前刷新率", "定期檢查各已啟用螢幕的目前更新率", "Periodically verify refresh rate on enabled displays" };
            d["sec_unit"] = new string[] { "{0} 秒", "{0} 秒", "{0} s" };

            d["set_flicker_title"] = new string[] { "防闪屏冷却保护", "防閃爍冷卻保護", "Anti-flicker cooldown" };
            d["set_flicker_sub"] = new string[] { "20 秒内同屏连续回退 2 次则冷却 30 秒", "20 秒內同螢幕連續重置 2 次則冷卻 30 秒", "Pause 30s if reverted twice within 20s" };

            d["set_res_title"] = new string[] { "同时锁定目标分辨率", "同時鎖定目標解析度", "Lock target resolution" };
            d["set_res_sub"] = new string[] { "分辨率被改动时一并恢复（全屏游戏切低分建议关闭）", "解析度變更時一併還原（全螢幕遊戲建議關閉）", "Also restore resolution (off for fullscreen games)" };

            d["set_auto_title"] = new string[] { "开机自动静默启动", "開機自動靜默啟動", "Start silently with Windows" };
            d["set_auto_sub"] = new string[] { "登录 Windows 后自动缩回右下角系统托盘", "登入 Windows 後自動縮回右下角系統匣", "Launch minimized to system tray on sign-in" };

            d["logo_0"] = new string[] { "守护盾", "守護盾", "Shield" };
            d["logo_1"] = new string[] { "流畅帧", "流暢影格", "Frames" };
            d["logo_2"] = new string[] { "高刷表", "高刷儀表", "Gauge" };
            d["logo_3"] = new string[] { "简约 Hz", "簡約 Hz", "Minimal Hz" };
            d["logo_4"] = new string[] { "自定义", "自訂", "Custom" };

            d["tray_open"] = new string[] { "打开主界面", "開啟主介面", "Open Window" };
            d["tray_restore"] = new string[] { "立即恢复全部屏幕", "立即還原全部螢幕", "Restore All Displays" };
            d["tray_pause"] = new string[] { "暂停自动守护", "暫停自動守護", "Pause Guard" };
            d["tray_resume"] = new string[] { "恢复自动守护", "恢復自動守護", "Resume Guard" };
            d["tray_exit"] = new string[] { "退出程序", "結束程式", "Exit" };

            d["dlg_logo_title"] = new string[] { "选择自定义图标 / Logo 图片", "選擇自訂圖示 / Logo 圖片", "Select custom icon / logo image" };
            d["dlg_logo_filter"] = new string[] {
                "图标或图片文件|*.ico;*.png;*.jpg;*.jpeg;*.bmp|所有文件|*.*",
                "圖示或圖片檔案|*.ico;*.png;*.jpg;*.jpeg;*.bmp|所有檔案|*.*",
                "Icon or Image Files|*.ico;*.png;*.jpg;*.jpeg;*.bmp|All Files|*.*"
            };
            d["err_title"] = new string[] { "错误", "錯誤", "Error" };
            d["err_logo"] = new string[] { "加载自定义图标失败：", "載入自訂圖示失敗：", "Failed to load custom logo: " };
            d["err_autostart"] = new string[] { "设置开机自启失败：", "設定開機自動啟動失敗：", "Failed to update startup shortcut: " };

            d["ver_footer"] = new string[] {
                "v1.1.0 · 代号 Truman",
                "v1.1.0 · 代號 Truman",
                "v1.1.0 · Codename Truman"
            };
            return d;
        }
    }

    // =========================================================================
    // Material Design 3 Color Tokens (Light & Dark Tonal Palettes)
    // =========================================================================
    public class M3Theme
    {
        public bool IsDark;
        public Color Surface;
        public Color SurfaceContainerLow;
        public Color SurfaceContainer;
        public Color SurfaceContainerHighest;
        public Color SurfaceCard;
        public Color Primary;
        public Color OnPrimary;
        public Color PrimaryContainer;
        public Color OnPrimaryContainer;
        public Color SecondaryContainer;
        public Color OnSecondaryContainer;
        public Color SuccessContainer;
        public Color OnSuccessContainer;
        public Color SuccessDot;
        public Color WarningContainer;
        public Color OnWarningContainer;
        public Color WarningDot;
        public Color OnSurface;
        public Color OnSurfaceVariant;
        public Color Outline;
        public Color OutlineVariant;
        public Color HoverOverlay;
        public Color PressOverlay;

        public static M3Theme Light()
        {
            M3Theme t = new M3Theme();
            t.IsDark = false;
            t.Surface = Color.FromArgb(247, 249, 252);
            t.SurfaceContainerLow = Color.FromArgb(240, 244, 249);
            t.SurfaceContainer = Color.FromArgb(233, 238, 246);
            t.SurfaceContainerHighest = Color.FromArgb(221, 227, 234);
            t.SurfaceCard = Color.FromArgb(255, 255, 255);
            t.Primary = Color.FromArgb(11, 87, 208);
            t.OnPrimary = Color.FromArgb(255, 255, 255);
            t.PrimaryContainer = Color.FromArgb(211, 227, 253);
            t.OnPrimaryContainer = Color.FromArgb(4, 30, 73);
            t.SecondaryContainer = Color.FromArgb(194, 231, 255);
            t.OnSecondaryContainer = Color.FromArgb(0, 29, 53);
            t.SuccessContainer = Color.FromArgb(196, 238, 208);
            t.OnSuccessContainer = Color.FromArgb(15, 82, 35);
            t.SuccessDot = Color.FromArgb(20, 108, 46);
            t.WarningContainer = Color.FromArgb(255, 224, 178);
            t.OnWarningContainer = Color.FromArgb(122, 62, 0);
            t.WarningDot = Color.FromArgb(176, 96, 0);
            t.OnSurface = Color.FromArgb(31, 31, 31);
            t.OnSurfaceVariant = Color.FromArgb(68, 71, 70);
            t.Outline = Color.FromArgb(116, 119, 117);
            t.OutlineVariant = Color.FromArgb(196, 199, 197);
            t.HoverOverlay = Color.FromArgb(18, 0, 0, 0);
            t.PressOverlay = Color.FromArgb(32, 0, 0, 0);
            return t;
        }

        public static M3Theme Dark()
        {
            M3Theme t = new M3Theme();
            t.IsDark = true;
            t.Surface = Color.FromArgb(19, 19, 20);
            t.SurfaceContainerLow = Color.FromArgb(27, 28, 30);
            t.SurfaceContainer = Color.FromArgb(35, 37, 40);
            t.SurfaceContainerHighest = Color.FromArgb(46, 49, 54);
            t.SurfaceCard = Color.FromArgb(30, 31, 34);
            t.Primary = Color.FromArgb(168, 199, 250);
            t.OnPrimary = Color.FromArgb(6, 46, 111);
            t.PrimaryContainer = Color.FromArgb(8, 66, 160);
            t.OnPrimaryContainer = Color.FromArgb(211, 227, 253);
            t.SecondaryContainer = Color.FromArgb(0, 74, 119);
            t.OnSecondaryContainer = Color.FromArgb(194, 231, 255);
            t.SuccessContainer = Color.FromArgb(15, 82, 35);
            t.OnSuccessContainer = Color.FromArgb(196, 238, 208);
            t.SuccessDot = Color.FromArgb(109, 213, 140);
            t.WarningContainer = Color.FromArgb(92, 49, 0);
            t.OnWarningContainer = Color.FromArgb(255, 213, 153);
            t.WarningDot = Color.FromArgb(255, 183, 77);
            t.OnSurface = Color.FromArgb(227, 227, 227);
            t.OnSurfaceVariant = Color.FromArgb(196, 199, 197);
            t.Outline = Color.FromArgb(142, 145, 143);
            t.OutlineVariant = Color.FromArgb(68, 71, 70);
            t.HoverOverlay = Color.FromArgb(22, 255, 255, 255);
            t.PressOverlay = Color.FromArgb(38, 255, 255, 255);
            return t;
        }
    }

    public static class M3Graphics
    {
        public static GraphicsPath RoundedRect(RectangleF rect, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float d = radius * 2f;
            if (d > rect.Width) d = rect.Width;
            if (d > rect.Height) d = rect.Height;
            if (d <= 0.1f)
            {
                path.AddRectangle(rect);
                return path;
            }
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    // =========================================================================
    // Material 3 Custom Controls
    // =========================================================================
    public class M3Card : Panel
    {
        public int CornerRadius = 20;
        public Color CardFill = Color.White;
        public Color BorderColor = Color.FromArgb(196, 199, 197);
        public bool ShowBorder = true;

        public M3Card()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.HighQuality;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (GraphicsPath path = M3Graphics.RoundedRect(rect, CornerRadius))
            {
                using (SolidBrush br = new SolidBrush(CardFill))
                {
                    e.Graphics.FillPath(br, path);
                }
                if (ShowBorder)
                {
                    using (Pen pen = new Pen(BorderColor, 1f))
                    {
                        e.Graphics.DrawPath(pen, path);
                    }
                }
            }
        }
    }

    public enum M3ButtonVariant { Filled, Tonal, Outlined, Text }

    public class M3Button : Control
    {
        public M3ButtonVariant Variant = M3ButtonVariant.Filled;
        public M3Theme Theme = M3Theme.Light();
        private bool hovering = false;
        private bool pressing = false;

        public M3Button()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold, GraphicsUnit.Point);
        }

        protected override void OnMouseEnter(EventArgs e) { hovering = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovering = false; pressing = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { pressing = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { pressing = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.HighQuality;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            RectangleF rect = new RectangleF(0.75f, 0.75f, Width - 2f, Height - 2f);
            float radius = rect.Height / 2f;

            Color fill = Color.Transparent;
            Color fg = Theme.OnSurface;
            bool drawBorder = false;

            if (Variant == M3ButtonVariant.Filled)
            {
                fill = Theme.Primary;
                fg = Theme.OnPrimary;
            }
            else if (Variant == M3ButtonVariant.Tonal)
            {
                fill = Theme.SecondaryContainer;
                fg = Theme.OnSecondaryContainer;
            }
            else if (Variant == M3ButtonVariant.Outlined)
            {
                fg = Theme.Primary;
                drawBorder = true;
            }
            else
            {
                fg = Theme.Primary;
            }

            using (GraphicsPath path = M3Graphics.RoundedRect(rect, radius))
            {
                if (fill != Color.Transparent)
                {
                    using (SolidBrush br = new SolidBrush(fill)) e.Graphics.FillPath(br, path);
                }
                if (pressing || hovering)
                {
                    using (SolidBrush ob = new SolidBrush(pressing ? Theme.PressOverlay : Theme.HoverOverlay))
                        e.Graphics.FillPath(ob, path);
                }
                if (drawBorder)
                {
                    using (Pen pen = new Pen(Theme.Outline, 1.1f)) e.Graphics.DrawPath(pen, path);
                }
            }

            using (SolidBrush tb = new SolidBrush(Enabled ? fg : Theme.Outline))
            {
                StringFormat sf = new StringFormat();
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                e.Graphics.DrawString(Text, Font, tb, new RectangleF(0f, 0.5f, Width, Height), sf);
            }
        }
    }

    public class M3Chip : Control
    {
        public Color ChipFill = Color.FromArgb(196, 238, 208);
        public Color ChipText = Color.FromArgb(15, 82, 35);
        public Color DotColor = Color.Transparent;
        public bool ShowDot = false;

        public M3Chip()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Font = new Font("Microsoft YaHei UI", 8.25F, FontStyle.Bold, GraphicsUnit.Point);
        }

        protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.HighQuality;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (GraphicsPath path = M3Graphics.RoundedRect(rect, rect.Height / 2f))
            using (SolidBrush br = new SolidBrush(ChipFill))
            {
                e.Graphics.FillPath(br, path);
            }

            float textLeft = 0f;
            float textWidth = Width;
            if (ShowDot)
            {
                float dotSize = 7f;
                using (SolidBrush db = new SolidBrush(DotColor))
                {
                    e.Graphics.FillEllipse(db, 11f, (Height - dotSize) / 2f, dotSize, dotSize);
                }
                textLeft = 20f;
                textWidth = Width - 26f;
            }

            using (SolidBrush tb = new SolidBrush(ChipText))
            {
                StringFormat sf = new StringFormat();
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                e.Graphics.DrawString(Text, Font, tb, new RectangleF(textLeft, 0.5f, textWidth, Height), sf);
            }
        }
    }

    public class M3Switch : Control
    {
        public M3Theme Theme = M3Theme.Light();
        private bool isChecked = false;
        private bool hovering = false;

        public event EventHandler CheckedChanged;

        public bool Checked
        {
            get { return isChecked; }
            set
            {
                if (isChecked != value)
                {
                    isChecked = value;
                    Invalidate();
                }
            }
        }

        public M3Switch()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Size = new Size(48, 28);
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { hovering = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovering = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnClick(EventArgs e)
        {
            isChecked = !isChecked;
            Invalidate();
            if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
            base.OnClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.HighQuality;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

            RectangleF track = new RectangleF(1f, 1f, Width - 2.5f, Height - 2.5f);
            using (GraphicsPath path = M3Graphics.RoundedRect(track, track.Height / 2f))
            {
                if (isChecked)
                {
                    using (SolidBrush br = new SolidBrush(Theme.Primary)) e.Graphics.FillPath(br, path);
                    if (hovering)
                    {
                        using (SolidBrush ov = new SolidBrush(Theme.HoverOverlay)) e.Graphics.FillPath(ov, path);
                    }
                    float ts = 20f;
                    RectangleF thumb = new RectangleF(track.Right - ts - 3.5f, track.Y + (track.Height - ts) / 2f, ts, ts);
                    using (SolidBrush tb = new SolidBrush(Theme.OnPrimary)) e.Graphics.FillEllipse(tb, thumb);
                    using (Pen check = new Pen(Theme.Primary, 2.0f))
                    {
                        check.StartCap = LineCap.Round;
                        check.EndCap = LineCap.Round;
                        check.LineJoin = LineJoin.Round;
                        e.Graphics.DrawLines(check, new PointF[]
                        {
                            new PointF(thumb.X + 5.2f, thumb.Y + 10.2f),
                            new PointF(thumb.X + 8.6f, thumb.Y + 13.6f),
                            new PointF(thumb.X + 14.8f, thumb.Y + 6.8f)
                        });
                    }
                }
                else
                {
                    using (SolidBrush br = new SolidBrush(Theme.SurfaceContainerHighest)) e.Graphics.FillPath(br, path);
                    if (hovering)
                    {
                        using (SolidBrush ov = new SolidBrush(Theme.HoverOverlay)) e.Graphics.FillPath(ov, path);
                    }
                    using (Pen border = new Pen(Theme.Outline, 1.8f)) e.Graphics.DrawPath(border, path);
                    float ts = hovering ? 16f : 14f;
                    RectangleF thumb = new RectangleF(track.X + 6.5f - (ts - 14f) / 2f, track.Y + (track.Height - ts) / 2f, ts, ts);
                    using (SolidBrush tb = new SolidBrush(Theme.Outline)) e.Graphics.FillEllipse(tb, thumb);
                }
            }
        }
    }

    public class M3MenuColorTable : ProfessionalColorTable
    {
        private readonly M3Theme theme;
        public M3MenuColorTable(M3Theme theme) { this.theme = theme; }
        public override Color MenuBorder { get { return theme.OutlineVariant; } }
        public override Color ToolStripDropDownBackground { get { return theme.SurfaceCard; } }
        public override Color ImageMarginGradientBegin { get { return theme.SurfaceCard; } }
        public override Color ImageMarginGradientMiddle { get { return theme.SurfaceCard; } }
        public override Color ImageMarginGradientEnd { get { return theme.SurfaceCard; } }
        public override Color MenuItemSelected { get { return theme.SecondaryContainer; } }
        public override Color MenuItemBorder { get { return Color.Transparent; } }
        public override Color SeparatorDark { get { return theme.OutlineVariant; } }
        public override Color SeparatorLight { get { return Color.Transparent; } }
    }

    public class M3Select : Control
    {
        public M3Theme Theme = M3Theme.Light();
        public List<string> Items = new List<string>();
        private int selectedIndex = -1;
        private bool hovering = false;

        public event EventHandler SelectedIndexChanged;

        public int SelectedIndex
        {
            get { return selectedIndex; }
            set
            {
                if (value >= -1 && value < Items.Count)
                {
                    selectedIndex = value;
                    Invalidate();
                }
            }
        }

        public string SelectedItem
        {
            get
            {
                if (selectedIndex >= 0 && selectedIndex < Items.Count)
                    return Items[selectedIndex];
                return null;
            }
        }

        public M3Select()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Size = new Size(124, 32);
            Cursor = Cursors.Hand;
            Font = new Font("Microsoft YaHei UI", 8.75F, FontStyle.Regular, GraphicsUnit.Point);
        }

        protected override void OnMouseEnter(EventArgs e) { hovering = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovering = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnClick(EventArgs e)
        {
            if (Items.Count == 0) return;
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.ShowImageMargin = false;
            menu.Font = this.Font;
            menu.BackColor = Theme.SurfaceCard;
            menu.ForeColor = Theme.OnSurface;
            menu.Renderer = new ToolStripProfessionalRenderer(new M3MenuColorTable(Theme));
            menu.MinimumSize = new Size(Width, 0);

            for (int i = 0; i < Items.Count; i++)
            {
                int idx = i;
                ToolStripMenuItem item = new ToolStripMenuItem(Items[i]);
                item.ForeColor = (i == selectedIndex) ? Theme.Primary : Theme.OnSurface;
                item.Font = (i == selectedIndex) ? new Font(this.Font, FontStyle.Bold) : this.Font;
                item.Padding = new Padding(10, 5, 10, 5);
                item.Click += delegate(object s, EventArgs args)
                {
                    if (selectedIndex != idx)
                    {
                        selectedIndex = idx;
                        Invalidate();
                        if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
                    }
                };
                menu.Items.Add(item);
            }
            menu.Show(this, new Point(0, Height + 2));
            base.OnClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.HighQuality;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            RectangleF rect = new RectangleF(0.75f, 0.75f, Width - 2f, Height - 2f);
            using (GraphicsPath path = M3Graphics.RoundedRect(rect, 10f))
            {
                using (SolidBrush br = new SolidBrush(Theme.SurfaceCard)) e.Graphics.FillPath(br, path);
                if (hovering)
                {
                    using (SolidBrush ov = new SolidBrush(Theme.HoverOverlay)) e.Graphics.FillPath(ov, path);
                }
                using (Pen pen = new Pen(hovering ? Theme.Primary : Theme.OutlineVariant, hovering ? 1.4f : 1f))
                    e.Graphics.DrawPath(pen, path);
            }

            string txt = SelectedItem ?? "";
            using (SolidBrush tb = new SolidBrush(Theme.OnSurface))
            {
                StringFormat sf = new StringFormat();
                sf.Alignment = StringAlignment.Near;
                sf.LineAlignment = StringAlignment.Center;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                e.Graphics.DrawString(txt, Font, tb, new RectangleF(12f, 0.5f, Width - 34f, Height), sf);
            }

            float cx = Width - 16f;
            float cy = Height / 2f + 0.5f;
            using (Pen p = new Pen(Theme.OnSurfaceVariant, 1.6f))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                p.LineJoin = LineJoin.Round;
                e.Graphics.DrawLines(p, new PointF[]
                {
                    new PointF(cx - 4f, cy - 2f),
                    new PointF(cx, cy + 2.2f),
                    new PointF(cx + 4f, cy - 2f)
                });
            }
        }
    }

    public class M3NavRailItem : Control
    {
        public M3Theme Theme = M3Theme.Light();
        public int IconKind = 0;
        public bool Selected = false;
        private bool hovering = false;

        public M3NavRailItem()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Size = new Size(76, 58);
            Cursor = Cursors.Hand;
            Font = new Font("Microsoft YaHei UI", 8.25F, FontStyle.Regular, GraphicsUnit.Point);
        }

        protected override void OnMouseEnter(EventArgs e) { hovering = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovering = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.HighQuality;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            RectangleF pill = new RectangleF((Width - 56f) / 2f, 2f, 56f, 32f);
            using (GraphicsPath path = M3Graphics.RoundedRect(pill, 16f))
            {
                if (Selected)
                {
                    using (SolidBrush br = new SolidBrush(Theme.SecondaryContainer)) e.Graphics.FillPath(br, path);
                }
                if (hovering)
                {
                    using (SolidBrush ov = new SolidBrush(Theme.HoverOverlay)) e.Graphics.FillPath(ov, path);
                }
            }

            Color iconColor = Selected ? Theme.OnSecondaryContainer : Theme.OnSurfaceVariant;
            float cx = pill.X + pill.Width / 2f;
            float cy = pill.Y + pill.Height / 2f;
            using (Pen pen = new Pen(iconColor, 1.7f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;

                if (IconKind == 0)
                {
                    RectangleF scr = new RectangleF(cx - 9f, cy - 7f, 18f, 11.5f);
                    using (GraphicsPath sp = M3Graphics.RoundedRect(scr, 2f)) e.Graphics.DrawPath(pen, sp);
                    e.Graphics.DrawLine(pen, cx, cy + 4.8f, cx, cy + 7.5f);
                    e.Graphics.DrawLine(pen, cx - 5f, cy + 7.5f, cx + 5f, cy + 7.5f);
                }
                else if (IconKind == 1)
                {
                    e.Graphics.DrawLine(pen, cx - 8f, cy - 4.5f, cx + 8f, cy - 4.5f);
                    e.Graphics.DrawLine(pen, cx - 8f, cy + 4.5f, cx + 8f, cy + 4.5f);
                    using (SolidBrush sb = new SolidBrush(Selected ? Theme.SecondaryContainer : Theme.SurfaceContainerLow))
                    {
                        e.Graphics.FillEllipse(sb, cx - 5f, cy - 7.5f, 6f, 6f);
                        e.Graphics.DrawEllipse(pen, cx - 5f, cy - 7.5f, 6f, 6f);
                        e.Graphics.FillEllipse(sb, cx - 1f, cy + 1.5f, 6f, 6f);
                        e.Graphics.DrawEllipse(pen, cx - 1f, cy + 1.5f, 6f, 6f);
                    }
                }
                else
                {
                    RectangleF doc = new RectangleF(cx - 7f, cy - 8f, 14f, 16f);
                    using (GraphicsPath dp = M3Graphics.RoundedRect(doc, 2f)) e.Graphics.DrawPath(pen, dp);
                    e.Graphics.DrawLine(pen, cx - 3.8f, cy - 3.5f, cx + 3.8f, cy - 3.5f);
                    e.Graphics.DrawLine(pen, cx - 3.8f, cy + 0.5f, cx + 3.8f, cy + 0.5f);
                    e.Graphics.DrawLine(pen, cx - 3.8f, cy + 4.5f, cx + 1.2f, cy + 4.5f);
                }
            }

            Font lf = Selected ? new Font(Font, FontStyle.Bold) : Font;
            using (SolidBrush tb = new SolidBrush(Selected ? Theme.OnSurface : Theme.OnSurfaceVariant))
            {
                StringFormat sf = new StringFormat();
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                e.Graphics.DrawString(Text, lf, tb, new RectangleF(0f, 36f, Width, 20f), sf);
            }
            if (Selected) lf.Dispose();
        }
    }

    public class M3CircleIconButton : Control
    {
        public M3Theme Theme = M3Theme.Light();
        public int GlyphKind = 0; // 0=moon, 1=sun, 2=pause, 3=play
        private bool hovering = false;

        public M3CircleIconButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Size = new Size(40, 40);
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { hovering = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovering = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.HighQuality;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

            RectangleF rect = new RectangleF(2f, 2f, Width - 4.5f, Height - 4.5f);
            using (SolidBrush bg = new SolidBrush(Theme.SurfaceContainer)) e.Graphics.FillEllipse(bg, rect);
            if (hovering)
            {
                using (SolidBrush ov = new SolidBrush(Theme.HoverOverlay)) e.Graphics.FillEllipse(ov, rect);
            }

            float cx = Width / 2f;
            float cy = Height / 2f;
            using (Pen p = new Pen(Theme.OnSurfaceVariant, 1.8f))
            using (SolidBrush b = new SolidBrush(Theme.OnSurfaceVariant))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                if (GlyphKind == 0)
                {
                    e.Graphics.FillEllipse(b, cx - 6.5f, cy - 6.5f, 13f, 13f);
                    using (SolidBrush cut = new SolidBrush(hovering ? BlendHover(Theme) : Theme.SurfaceContainer))
                        e.Graphics.FillEllipse(cut, cx - 2.2f, cy - 8.2f, 11.5f, 11.5f);
                }
                else if (GlyphKind == 1)
                {
                    e.Graphics.FillEllipse(b, cx - 4.2f, cy - 4.2f, 8.4f, 8.4f);
                    for (int i = 0; i < 8; i++)
                    {
                        double rad = i * Math.PI / 4.0;
                        e.Graphics.DrawLine(p,
                            cx + (float)(Math.Cos(rad) * 6.5), cy + (float)(Math.Sin(rad) * 6.5),
                            cx + (float)(Math.Cos(rad) * 8.6), cy + (float)(Math.Sin(rad) * 8.6));
                    }
                }
                else if (GlyphKind == 2)
                {
                    e.Graphics.FillRectangle(b, cx - 5f, cy - 5.5f, 3.4f, 11f);
                    e.Graphics.FillRectangle(b, cx + 1.6f, cy - 5.5f, 3.4f, 11f);
                }
                else
                {
                    e.Graphics.FillPolygon(b, new PointF[]
                    {
                        new PointF(cx - 4f, cy - 6f),
                        new PointF(cx + 6f, cy),
                        new PointF(cx - 4f, cy + 6f)
                    });
                }
            }
        }

        private Color BlendHover(M3Theme t)
        {
            if (t.IsDark)
                return Color.FromArgb(Math.Min(255, t.SurfaceContainer.R + 18), Math.Min(255, t.SurfaceContainer.G + 18), Math.Min(255, t.SurfaceContainer.B + 18));
            return Color.FromArgb(Math.Max(0, t.SurfaceContainer.R - 14), Math.Max(0, t.SurfaceContainer.G - 14), Math.Max(0, t.SurfaceContainer.B - 14));
        }
    }

    public class M3LogoTile : Control
    {
        public M3Theme Theme = M3Theme.Light();
        public int StyleIndex = 0;
        public Bitmap PreviewBitmap;
        public bool Selected = false;
        private bool hovering = false;

        public M3LogoTile()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Size = new Size(98, 84);
            Cursor = Cursors.Hand;
            Font = new Font("Microsoft YaHei UI", 8F, FontStyle.Regular, GraphicsUnit.Point);
        }

        protected override void OnMouseEnter(EventArgs e) { hovering = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovering = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.HighQuality;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            RectangleF rect = new RectangleF(1.25f, 1.25f, Width - 3f, Height - 3f);
            using (GraphicsPath path = M3Graphics.RoundedRect(rect, 14f))
            {
                using (SolidBrush bg = new SolidBrush(Selected ? Theme.PrimaryContainer : Theme.SurfaceContainerLow))
                    e.Graphics.FillPath(bg, path);
                if (hovering && !Selected)
                {
                    using (SolidBrush ov = new SolidBrush(Theme.HoverOverlay)) e.Graphics.FillPath(ov, path);
                }
                using (Pen pen = new Pen(Selected ? Theme.Primary : Theme.OutlineVariant, Selected ? 2.2f : 1f))
                    e.Graphics.DrawPath(pen, path);
            }

            if (PreviewBitmap != null)
            {
                e.Graphics.DrawImage(PreviewBitmap, new RectangleF((Width - 36f) / 2f, 10f, 36f, 36f));
            }

            Color fg = Selected ? Theme.OnPrimaryContainer : Theme.OnSurfaceVariant;
            Font f = Selected ? new Font(Font, FontStyle.Bold) : Font;
            using (SolidBrush tb = new SolidBrush(fg))
            {
                StringFormat sf = new StringFormat();
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                e.Graphics.DrawString(Text, f, tb, new RectangleF(2f, 49f, Width - 4f, 24f), sf);
            }
            if (Selected) f.Dispose();
        }
    }

    // =========================================================================
    // Main Application Form (Material Design 3 · v1.0.1 Truman)
    // =========================================================================
    public class MainForm : Form
    {
        private const int DefaultPollSeconds = 10;

        private const int ENUM_CURRENT_SETTINGS = -1;
        private const int DISPLAY_DEVICE_ATTACHED_TO_DESKTOP = 0x1;
        private const int DISPLAY_DEVICE_PRIMARY_DEVICE = 0x4;
        private const int DM_BITSPERPEL = 0x00040000;
        private const int DM_PELSWIDTH = 0x00080000;
        private const int DM_PELSHEIGHT = 0x00100000;
        private const int DM_DISPLAYFREQUENCY = 0x00400000;
        private const int CDS_UPDATEREGISTRY = 0x00000001;
        private const int DISP_CHANGE_SUCCESSFUL = 0;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private struct DISPLAY_DEVICE
        {
            public int cb;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string DeviceName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string DeviceString;
            public int StateFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string DeviceID;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string DeviceKey;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private struct DEVMODE
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string dmDeviceName;
            public short dmSpecVersion;
            public short dmDriverVersion;
            public short dmSize;
            public short dmDriverExtra;
            public int dmFields;
            public int dmPositionX;
            public int dmPositionY;
            public int dmDisplayOrientation;
            public int dmDisplayFixedOutput;
            public short dmColor;
            public short dmDuplex;
            public short dmYResolution;
            public short dmTTOption;
            public short dmCollate;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string dmFormName;
            public short dmLogPixels;
            public int dmBitsPerPel;
            public int dmPelsWidth;
            public int dmPelsHeight;
            public int dmDisplayFlags;
            public int dmDisplayFrequency;
            public int dmICMMethod;
            public int dmICMIntent;
            public int dmMediaType;
            public int dmDitherType;
            public int dmReserved1;
            public int dmReserved2;
            public int dmPanningWidth;
            public int dmPanningHeight;
        }

        private class MonitorInfo
        {
            public string Key;
            public string DeviceName;
            public string AdapterName;
            public bool IsPrimary;
            public int CurWidth;
            public int CurHeight;
            public int CurHz;
            public int CurBpp;
            public Dictionary<string, List<int>> ModesByRes = new Dictionary<string, List<int>>();
            public List<string> SortedResolutions = new List<string>();
        }

        private class MonitorRule
        {
            public string Key;
            public bool Enabled = true;
            public int TargetWidth;
            public int TargetHeight;
            public int TargetHz;

            public DateTime LastRestoreUtc = DateTime.MinValue;
            public int RapidDropCount = 0;
            public DateTime CooldownUntilUtc = DateTime.MinValue;
        }

        private class MonitorCardUi
        {
            public MonitorInfo Info;
            public MonitorRule Rule;
            public M3Card Card;
            public M3Chip ChipRole;
            public Label LblTitle;
            public M3Chip ChipCurrent;
            public M3Switch SwEnabled;
            public Label LblRes;
            public M3Select SelRes;
            public Label LblHz;
            public M3Select SelHz;
            public M3Button BtnRestoreOne;
            public bool SuppressEvents = false;
        }

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern bool EnumDisplayDevices(string lpDevice, uint iDevNum, ref DISPLAY_DEVICE lpDisplayDevice, uint dwFlags);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern bool EnumDisplaySettings(string lpszDeviceName, int iModeNum, ref DEVMODE lpDevMode);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern int ChangeDisplaySettingsEx(string lpszDeviceName, ref DEVMODE lpDevMode, IntPtr hwnd, uint dwflags, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool DestroyIcon(IntPtr hIcon);

        [DllImport("dwmapi.dll", PreserveSig = true)]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hwnd, string pszSubAppName, string pszSubIdList);

        private readonly string baseDir;
        private readonly string logFile;
        private readonly string settingsFile;
        private readonly string exePath;
        private readonly string startupLinkPath;
        private readonly EventWaitHandle showEvent;
        private readonly bool startMinimized;

        private Thread showListenerThread;
        private volatile bool stopListener = false;

        private NotifyIcon notifyIcon;
        private ToolStripMenuItem trayOpenItem;
        private ToolStripMenuItem trayRestoreItem;
        private ToolStripMenuItem trayPauseItem;
        private ToolStripMenuItem trayExitItem;
        private Icon currentIcon;
        private IntPtr currentIconHandle = IntPtr.Zero;
        private Bitmap currentPreviewBitmap;

        private System.Windows.Forms.Timer debounceTimer;
        private System.Windows.Forms.Timer pollTimer;

        private M3Theme theme;
        private int activeTab = 0;

        // Shell Controls
        private Panel pnlRail;
        private PictureBox picLogo;
        private M3NavRailItem[] navItems = new M3NavRailItem[3];
        private M3CircleIconButton btnThemeToggle;
        private M3CircleIconButton btnQuickPause;
        private ToolTip toolTip;

        private Panel pnlContent;
        private Panel pnlHeader;
        private Label lblPageTitle;
        private Label lblPageSub;
        private M3Chip chipGlobalStatus;
        private M3Button btnRestoreAll;

        // Pages
        private Panel pnlPageMonitors;
        private Panel pnlMonitorScroll;
        private M3Button btnRedetect;
        private M3Button btnRefresh;
        private Label lblMonitorHint;

        private Panel pnlPageSettings;
        private M3Card cardPolicy;
        private Label lblPolicyTitle;
        private Label[] policyTitles = new Label[5];
        private Label[] policySubs = new Label[5];
        private Panel[] policyDividers = new Panel[4];
        private M3Select selLanguage;
        private M3Select selPoll;
        private M3Switch swAntiFlicker;
        private M3Switch swEnforceRes;
        private M3Switch swAutoStart;
        private M3Card cardLogo;
        private Label lblLogoTitle;
        private M3LogoTile[] logoTiles = new M3LogoTile[5];
        private M3Button btnPickLogo;
        private Label lblVersionFooter;

        private Panel pnlPageLogs;
        private M3Card cardLogs;
        private Label lblLogsTitle;
        private M3Button btnOpenFolder;
        private M3Button btnClearLog;
        private Panel pnlLogInner;
        private TextBox txtLog;

        // Data & Settings
        private readonly Dictionary<string, MonitorRule> rules = new Dictionary<string, MonitorRule>(StringComparer.OrdinalIgnoreCase);
        private readonly List<MonitorCardUi> monitorCards = new List<MonitorCardUi>();
        private List<MonitorInfo> currentMonitors = new List<MonitorInfo>();

        private string languageSetting = "auto"; // auto | zh-CN | zh-TW | en
        private int pollSeconds = DefaultPollSeconds;
        private bool antiFlickerEnabled = true;
        private bool enforceResolution = false;
        private int logoStyle = 0;
        private string customLogoPath = "";
        private bool darkMode = false;

        private bool isPaused = false;
        private bool allowExit = false;
        private bool allowShowWindow = true;
        private bool isInitializingUi = true;
        private bool isCleanedUp = false;
        private string pendingReason = "event";

        public MainForm(bool startMinimized, EventWaitHandle showEvent)
        {
            this.startMinimized = startMinimized;
            this.allowShowWindow = !startMinimized;
            this.showEvent = showEvent;

            baseDir = AppDomain.CurrentDomain.BaseDirectory;
            logFile = Path.Combine(baseDir, "guard.log");
            settingsFile = Path.Combine(baseDir, "settings.ini");
            exePath = Application.ExecutablePath;
            startupLinkPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.Startup),
                "RefreshRateGuard.lnk"
            );

            LoadSettings();
            I18n.CurrentLang = I18n.ResolveLanguage(languageSetting);
            theme = darkMode ? M3Theme.Dark() : M3Theme.Light();

            currentMonitors = DiscoverMonitors();
            EnsureRulesForMonitors(currentMonitors);

            BuildUi();
            BuildTray();
            ApplyThemeToAll();
            ApplyLogoAssets();
            RefreshLogoTilePreviews();

            IntPtr h = this.Handle;
            if (h == IntPtr.Zero) throw new InvalidOperationException("Failed to create window handle.");
            SyncTitleBarTheme();

            debounceTimer = new System.Windows.Forms.Timer();
            debounceTimer.Interval = 2500;
            debounceTimer.Tick += new EventHandler(OnDebounceTick);

            pollTimer = new System.Windows.Forms.Timer();
            pollTimer.Interval = pollSeconds * 1000;
            pollTimer.Tick += new EventHandler(OnPollTick);

            SystemEvents.DisplaySettingsChanged += new EventHandler(OnDisplaySettingsChanged);
            SystemEvents.SessionSwitch += new SessionSwitchEventHandler(OnSessionSwitch);

            StartShowWindowListener();

            LoadExistingLogIntoBox();
            RebuildMonitorCards();
            ApplyLanguage();
            SelectTab(0);
            isInitializingUi = false;

            SaveSettings();
            WriteLog(string.Format("GUARD_STARTED {0} ({1}): {2} (poll={3}s, theme={4}, logo={5}, lang={6}/{7}, mode={8})",
                Program.AppVersion, Program.AppCodename, BuildMonitorLogSummary(currentMonitors),
                pollSeconds, darkMode ? "dark" : "light", logoStyle, languageSetting, I18n.CurrentLang,
                startMinimized ? "tray" : "gui"));
            UpdateStatusUi();

            pollTimer.Start();
            CheckAndRestoreAll("startup", false, null);
        }

        protected override void SetVisibleCore(bool value)
        {
            if (!allowShowWindow && value)
            {
                if (!IsHandleCreated) CreateHandle();
                value = false;
            }
            base.SetVisibleCore(value);
        }

        private void SyncTitleBarTheme()
        {
            try
            {
                int val = darkMode ? 1 : 0;
                DwmSetWindowAttribute(Handle, 20, ref val, 4);
            }
            catch { }
            try
            {
                string sbTheme = darkMode ? "DarkMode_Explorer" : "Explorer";
                if (pnlMonitorScroll != null && pnlMonitorScroll.IsHandleCreated)
                    SetWindowTheme(pnlMonitorScroll.Handle, sbTheme, null);
                if (txtLog != null && txtLog.IsHandleCreated)
                    SetWindowTheme(txtLog.Handle, sbTheme, null);
            }
            catch { }
        }

        private void BuildUi()
        {
            this.ClientSize = new Size(740, 588);
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.MinimizeBox = true;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.ShowInTaskbar = !startMinimized;
            this.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);

            toolTip = new ToolTip();

            // Left Material 3 Navigation Rail
            pnlRail = new Panel();
            pnlRail.Location = new Point(0, 0);
            pnlRail.Size = new Size(88, 588);

            picLogo = new PictureBox();
            picLogo.Location = new Point(24, 18);
            picLogo.Size = new Size(40, 40);
            picLogo.SizeMode = PictureBoxSizeMode.Zoom;
            picLogo.BackColor = Color.Transparent;
            pnlRail.Controls.Add(picLogo);

            for (int i = 0; i < 3; i++)
            {
                int tabIdx = i;
                M3NavRailItem item = new M3NavRailItem();
                item.IconKind = i;
                item.Location = new Point(6, 86 + i * 68);
                item.Click += delegate(object s, EventArgs e) { SelectTab(tabIdx); };
                navItems[i] = item;
                pnlRail.Controls.Add(item);
            }

            btnThemeToggle = new M3CircleIconButton();
            btnThemeToggle.Location = new Point(24, 480);
            btnThemeToggle.Click += new EventHandler(OnToggleThemeClick);
            pnlRail.Controls.Add(btnThemeToggle);

            btnQuickPause = new M3CircleIconButton();
            btnQuickPause.Location = new Point(24, 530);
            btnQuickPause.Click += new EventHandler(OnTogglePauseClick);
            pnlRail.Controls.Add(btnQuickPause);

            this.Controls.Add(pnlRail);

            // Right Content Area
            pnlContent = new Panel();
            pnlContent.Location = new Point(88, 0);
            pnlContent.Size = new Size(652, 588);
            this.Controls.Add(pnlContent);

            // Top App Bar
            pnlHeader = new Panel();
            pnlHeader.Location = new Point(0, 0);
            pnlHeader.Size = new Size(652, 74);

            lblPageTitle = new Label();
            lblPageTitle.Font = new Font("Microsoft YaHei UI", 14.5F, FontStyle.Bold, GraphicsUnit.Point);
            lblPageTitle.Location = new Point(24, 15);
            lblPageTitle.AutoSize = true;
            pnlHeader.Controls.Add(lblPageTitle);

            lblPageSub = new Label();
            lblPageSub.Font = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Regular, GraphicsUnit.Point);
            lblPageSub.Location = new Point(26, 45);
            lblPageSub.AutoSize = true;
            pnlHeader.Controls.Add(lblPageSub);

            chipGlobalStatus = new M3Chip();
            chipGlobalStatus.ShowDot = true;
            chipGlobalStatus.Size = new Size(116, 30);
            chipGlobalStatus.Location = new Point(368, 22);
            pnlHeader.Controls.Add(chipGlobalStatus);

            btnRestoreAll = new M3Button();
            btnRestoreAll.Variant = M3ButtonVariant.Filled;
            btnRestoreAll.Size = new Size(134, 36);
            btnRestoreAll.Location = new Point(494, 19);
            btnRestoreAll.Click += new EventHandler(OnManualRestoreAllClick);
            pnlHeader.Controls.Add(btnRestoreAll);

            pnlContent.Controls.Add(pnlHeader);

            BuildMonitorsPage();
            BuildSettingsPage();
            BuildLogsPage();
        }

        private void BuildMonitorsPage()
        {
            pnlPageMonitors = new Panel();
            pnlPageMonitors.Location = new Point(0, 74);
            pnlPageMonitors.Size = new Size(652, 514);

            pnlMonitorScroll = new Panel();
            pnlMonitorScroll.Location = new Point(20, 6);
            pnlMonitorScroll.Size = new Size(612, 438);
            pnlMonitorScroll.AutoScroll = true;
            pnlPageMonitors.Controls.Add(pnlMonitorScroll);

            btnRedetect = new M3Button();
            btnRedetect.Variant = M3ButtonVariant.Outlined;
            btnRedetect.Size = new Size(136, 36);
            btnRedetect.Location = new Point(24, 460);
            btnRedetect.Click += new EventHandler(OnRedetectClick);
            pnlPageMonitors.Controls.Add(btnRedetect);

            btnRefresh = new M3Button();
            btnRefresh.Variant = M3ButtonVariant.Text;
            btnRefresh.Size = new Size(88, 36);
            btnRefresh.Location = new Point(168, 460);
            btnRefresh.Click += new EventHandler(OnRefreshClick);
            pnlPageMonitors.Controls.Add(btnRefresh);

            lblMonitorHint = new Label();
            lblMonitorHint.Font = new Font("Microsoft YaHei UI", 8.1F, FontStyle.Regular, GraphicsUnit.Point);
            lblMonitorHint.TextAlign = ContentAlignment.MiddleRight;
            lblMonitorHint.Location = new Point(260, 466);
            lblMonitorHint.Size = new Size(368, 24);
            pnlPageMonitors.Controls.Add(lblMonitorHint);

            pnlContent.Controls.Add(pnlPageMonitors);
        }

        private void BuildSettingsPage()
        {
            pnlPageSettings = new Panel();
            pnlPageSettings.Location = new Point(0, 74);
            pnlPageSettings.Size = new Size(652, 514);

            // Card: Guard Policy (5 rows)
            cardPolicy = new M3Card();
            cardPolicy.CornerRadius = 20;
            cardPolicy.Location = new Point(24, 6);
            cardPolicy.Size = new Size(604, 304);

            lblPolicyTitle = new Label();
            lblPolicyTitle.Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold, GraphicsUnit.Point);
            lblPolicyTitle.Location = new Point(22, 13);
            lblPolicyTitle.AutoSize = true;
            cardPolicy.Controls.Add(lblPolicyTitle);

            for (int i = 0; i < 5; i++)
            {
                int ry = 38 + i * 52;
                Label t = new Label();
                t.Font = new Font("Microsoft YaHei UI", 9.25F, FontStyle.Regular, GraphicsUnit.Point);
                t.Location = new Point(22, ry + 5);
                t.AutoSize = true;
                policyTitles[i] = t;
                cardPolicy.Controls.Add(t);

                Label s = new Label();
                s.Font = new Font("Microsoft YaHei UI", 8.1F, FontStyle.Regular, GraphicsUnit.Point);
                s.Location = new Point(22, ry + 26);
                s.AutoSize = true;
                policySubs[i] = s;
                cardPolicy.Controls.Add(s);

                if (i < 4)
                {
                    Panel div = new Panel();
                    div.Location = new Point(22, ry + 50);
                    div.Size = new Size(560, 1);
                    policyDividers[i] = div;
                    cardPolicy.Controls.Add(div);
                }
            }

            // Row 0: Language
            selLanguage = new M3Select();
            selLanguage.Size = new Size(148, 32);
            selLanguage.Location = new Point(434, 46);
            selLanguage.SelectedIndexChanged += new EventHandler(OnLanguageSelectionChanged);
            cardPolicy.Controls.Add(selLanguage);

            // Row 1: Poll interval
            selPoll = new M3Select();
            selPoll.Size = new Size(104, 32);
            selPoll.Location = new Point(478, 98);
            selPoll.SelectedIndexChanged += new EventHandler(OnGlobalSettingChanged);
            cardPolicy.Controls.Add(selPoll);

            // Row 2: Anti-flicker
            swAntiFlicker = new M3Switch();
            swAntiFlicker.Location = new Point(534, 154);
            swAntiFlicker.Checked = antiFlickerEnabled;
            swAntiFlicker.CheckedChanged += new EventHandler(OnGlobalSettingChanged);
            cardPolicy.Controls.Add(swAntiFlicker);

            // Row 3: Enforce resolution
            swEnforceRes = new M3Switch();
            swEnforceRes.Location = new Point(534, 206);
            swEnforceRes.Checked = enforceResolution;
            swEnforceRes.CheckedChanged += new EventHandler(OnGlobalSettingChanged);
            cardPolicy.Controls.Add(swEnforceRes);

            // Row 4: Auto start
            swAutoStart = new M3Switch();
            swAutoStart.Location = new Point(534, 258);
            swAutoStart.Checked = File.Exists(startupLinkPath);
            swAutoStart.CheckedChanged += new EventHandler(OnAutoStartChanged);
            cardPolicy.Controls.Add(swAutoStart);

            pnlPageSettings.Controls.Add(cardPolicy);

            // Card: Logo Gallery
            cardLogo = new M3Card();
            cardLogo.CornerRadius = 20;
            cardLogo.Location = new Point(24, 324);
            cardLogo.Size = new Size(604, 148);

            lblLogoTitle = new Label();
            lblLogoTitle.Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold, GraphicsUnit.Point);
            lblLogoTitle.Location = new Point(22, 14);
            lblLogoTitle.AutoSize = true;
            cardLogo.Controls.Add(lblLogoTitle);

            btnPickLogo = new M3Button();
            btnPickLogo.Variant = M3ButtonVariant.Outlined;
            btnPickLogo.Size = new Size(108, 30);
            btnPickLogo.Location = new Point(474, 10);
            btnPickLogo.Click += new EventHandler(OnPickCustomLogoClick);
            cardLogo.Controls.Add(btnPickLogo);

            for (int i = 0; i < 5; i++)
            {
                int idx = i;
                M3LogoTile tile = new M3LogoTile();
                tile.StyleIndex = i;
                tile.Size = new Size(98, 84);
                tile.Location = new Point(22 + i * 114, 48);
                tile.Selected = (logoStyle == i);
                tile.Click += delegate(object s, EventArgs e) { OnLogoTileClick(idx); };
                logoTiles[i] = tile;
                cardLogo.Controls.Add(tile);
            }

            pnlPageSettings.Controls.Add(cardLogo);

            lblVersionFooter = new Label();
            lblVersionFooter.Font = new Font("Microsoft YaHei UI", 8.25F, FontStyle.Regular, GraphicsUnit.Point);
            lblVersionFooter.TextAlign = ContentAlignment.MiddleCenter;
            lblVersionFooter.Location = new Point(24, 480);
            lblVersionFooter.Size = new Size(604, 22);
            pnlPageSettings.Controls.Add(lblVersionFooter);

            pnlContent.Controls.Add(pnlPageSettings);
        }

        private void BuildLogsPage()
        {
            pnlPageLogs = new Panel();
            pnlPageLogs.Location = new Point(0, 74);
            pnlPageLogs.Size = new Size(652, 514);

            cardLogs = new M3Card();
            cardLogs.CornerRadius = 20;
            cardLogs.Location = new Point(24, 6);
            cardLogs.Size = new Size(604, 482);

            lblLogsTitle = new Label();
            lblLogsTitle.Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold, GraphicsUnit.Point);
            lblLogsTitle.Location = new Point(22, 18);
            lblLogsTitle.AutoSize = true;
            cardLogs.Controls.Add(lblLogsTitle);

            btnOpenFolder = new M3Button();
            btnOpenFolder.Variant = M3ButtonVariant.Tonal;
            btnOpenFolder.Size = new Size(106, 32);
            btnOpenFolder.Location = new Point(374, 13);
            btnOpenFolder.Click += new EventHandler(OnOpenFolderClick);
            cardLogs.Controls.Add(btnOpenFolder);

            btnClearLog = new M3Button();
            btnClearLog.Variant = M3ButtonVariant.Outlined;
            btnClearLog.Size = new Size(98, 32);
            btnClearLog.Location = new Point(488, 13);
            btnClearLog.Click += new EventHandler(OnClearLogClick);
            cardLogs.Controls.Add(btnClearLog);

            pnlLogInner = new Panel();
            pnlLogInner.Location = new Point(20, 56);
            pnlLogInner.Size = new Size(564, 406);
            pnlLogInner.Padding = new Padding(10);

            txtLog = new TextBox();
            txtLog.Dock = DockStyle.Fill;
            txtLog.Multiline = true;
            txtLog.ReadOnly = true;
            txtLog.BorderStyle = BorderStyle.None;
            txtLog.ScrollBars = ScrollBars.Vertical;
            txtLog.Font = new Font("Consolas", 8.5F, FontStyle.Regular, GraphicsUnit.Point);
            pnlLogInner.Controls.Add(txtLog);
            cardLogs.Controls.Add(pnlLogInner);

            pnlPageLogs.Controls.Add(cardLogs);
            pnlContent.Controls.Add(pnlPageLogs);
        }

        private void PopulateLanguageSelect()
        {
            if (selLanguage == null) return;
            bool prev = isInitializingUi;
            isInitializingUi = true;
            selLanguage.Items.Clear();
            selLanguage.Items.Add(I18n.T("lang_auto"));
            selLanguage.Items.Add("简体中文");
            selLanguage.Items.Add("繁體中文");
            selLanguage.Items.Add("English");

            string norm = I18n.NormalizeSetting(languageSetting);
            if (norm == "zh-CN") selLanguage.SelectedIndex = 1;
            else if (norm == "zh-TW") selLanguage.SelectedIndex = 2;
            else if (norm == "en") selLanguage.SelectedIndex = 3;
            else selLanguage.SelectedIndex = 0;
            selLanguage.Invalidate();
            isInitializingUi = prev;
        }

        private void PopulatePollSelect()
        {
            if (selPoll == null) return;
            bool prev = isInitializingUi;
            isInitializingUi = true;
            selPoll.Items.Clear();
            selPoll.Items.Add(string.Format(I18n.T("sec_unit"), 5));
            selPoll.Items.Add(string.Format(I18n.T("sec_unit"), 10));
            selPoll.Items.Add(string.Format(I18n.T("sec_unit"), 15));
            selPoll.Items.Add(string.Format(I18n.T("sec_unit"), 30));

            if (pollSeconds <= 5) selPoll.SelectedIndex = 0;
            else if (pollSeconds <= 10) selPoll.SelectedIndex = 1;
            else if (pollSeconds <= 15) selPoll.SelectedIndex = 2;
            else selPoll.SelectedIndex = 3;
            selPoll.Invalidate();
            isInitializingUi = prev;
        }

        private void ApplyLanguage()
        {
            this.Text = I18n.T("window_title");

            navItems[0].Text = I18n.T("nav_displays"); navItems[0].Invalidate();
            navItems[1].Text = I18n.T("nav_settings"); navItems[1].Invalidate();
            navItems[2].Text = I18n.T("nav_logs"); navItems[2].Invalidate();

            toolTip.SetToolTip(btnThemeToggle, I18n.T("tip_theme"));
            toolTip.SetToolTip(btnQuickPause, I18n.T("tip_pause"));

            btnRestoreAll.Text = I18n.T("btn_restore_all");
            btnRedetect.Text = I18n.T("btn_redetect");
            btnRefresh.Text = I18n.T("btn_refresh");
            lblMonitorHint.Text = I18n.T("hint_tray");

            lblPolicyTitle.Text = I18n.T("card_policy");
            policyTitles[0].Text = I18n.T("set_lang_title");
            policySubs[0].Text = I18n.T("set_lang_sub");
            policyTitles[1].Text = I18n.T("set_poll_title");
            policySubs[1].Text = I18n.T("set_poll_sub");
            policyTitles[2].Text = I18n.T("set_flicker_title");
            policySubs[2].Text = I18n.T("set_flicker_sub");
            policyTitles[3].Text = I18n.T("set_res_title");
            policySubs[3].Text = I18n.T("set_res_sub");
            policyTitles[4].Text = I18n.T("set_auto_title");
            policySubs[4].Text = I18n.T("set_auto_sub");

            PopulateLanguageSelect();
            PopulatePollSelect();

            lblLogoTitle.Text = I18n.T("card_logo");
            btnPickLogo.Text = I18n.T("btn_browse");
            for (int i = 0; i < 5; i++)
            {
                logoTiles[i].Text = I18n.T("logo_" + i);
                logoTiles[i].Invalidate();
            }
            lblVersionFooter.Text = I18n.T("ver_footer");

            lblLogsTitle.Text = I18n.T("card_logs");
            btnOpenFolder.Text = I18n.T("btn_open_folder");
            btnClearLog.Text = I18n.T("btn_clear_log");

            if (trayOpenItem != null) trayOpenItem.Text = I18n.T("tray_open");
            if (trayRestoreItem != null) trayRestoreItem.Text = I18n.T("tray_restore");
            if (trayExitItem != null) trayExitItem.Text = I18n.T("tray_exit");

            for (int i = 0; i < monitorCards.Count; i++)
            {
                MonitorCardUi ui = monitorCards[i];
                ui.ChipRole.Text = ui.Info.IsPrimary ? I18n.T("role_primary") : I18n.T("role_secondary");
                ui.ChipRole.Invalidate();
                ui.LblRes.Text = I18n.T("lbl_target_res");
                ui.LblHz.Text = I18n.T("lbl_target_hz");
                ui.BtnRestoreOne.Text = I18n.T("btn_restore_one");
                ui.BtnRestoreOne.Invalidate();
            }

            UpdateTabHeader();
            UpdateStatusUi();
        }

        private void UpdateTabHeader()
        {
            if (activeTab == 0)
            {
                lblPageTitle.Text = I18n.T("title_displays");
                lblPageSub.Text = I18n.T("sub_displays");
            }
            else if (activeTab == 1)
            {
                lblPageTitle.Text = I18n.T("title_settings");
                lblPageSub.Text = I18n.T("sub_settings");
            }
            else
            {
                lblPageTitle.Text = I18n.T("title_logs");
                lblPageSub.Text = I18n.T("sub_logs");
            }
        }

        private void SelectTab(int index)
        {
            activeTab = index;
            for (int i = 0; i < 3; i++)
            {
                navItems[i].Selected = (i == index);
                navItems[i].Invalidate();
            }

            pnlPageMonitors.Visible = (index == 0);
            pnlPageSettings.Visible = (index == 1);
            pnlPageLogs.Visible = (index == 2);

            UpdateTabHeader();
            if (index == 0) RefreshMonitorCardsData();
            else if (index == 1) RefreshLogoTilePreviews();
        }

        private void ApplyThemeToAll()
        {
            this.BackColor = theme.Surface;
            pnlRail.BackColor = theme.SurfaceContainerLow;
            pnlContent.BackColor = theme.Surface;
            pnlHeader.BackColor = theme.Surface;
            pnlPageMonitors.BackColor = theme.Surface;
            pnlMonitorScroll.BackColor = theme.Surface;
            pnlPageSettings.BackColor = theme.Surface;
            pnlPageLogs.BackColor = theme.Surface;

            lblPageTitle.ForeColor = theme.OnSurface;
            lblPageSub.ForeColor = theme.OnSurfaceVariant;
            lblMonitorHint.ForeColor = theme.OnSurfaceVariant;
            lblVersionFooter.ForeColor = theme.OnSurfaceVariant;

            btnRestoreAll.Theme = theme; btnRestoreAll.Invalidate();
            btnRedetect.Theme = theme; btnRedetect.Invalidate();
            btnRefresh.Theme = theme; btnRefresh.Invalidate();

            for (int i = 0; i < 3; i++)
            {
                navItems[i].Theme = theme;
                navItems[i].Invalidate();
            }

            btnThemeToggle.Theme = theme;
            btnThemeToggle.GlyphKind = theme.IsDark ? 1 : 0;
            btnThemeToggle.Invalidate();

            btnQuickPause.Theme = theme;
            btnQuickPause.GlyphKind = isPaused ? 3 : 2;
            btnQuickPause.Invalidate();

            cardPolicy.CardFill = theme.SurfaceCard;
            cardPolicy.BorderColor = theme.OutlineVariant;
            cardPolicy.Invalidate();
            lblPolicyTitle.ForeColor = theme.Primary;

            for (int i = 0; i < 5; i++)
            {
                policyTitles[i].ForeColor = theme.OnSurface;
                policySubs[i].ForeColor = theme.OnSurfaceVariant;
            }
            for (int i = 0; i < 4; i++)
            {
                policyDividers[i].BackColor = theme.OutlineVariant;
            }

            selLanguage.Theme = theme; selLanguage.Invalidate();
            selPoll.Theme = theme; selPoll.Invalidate();
            swAntiFlicker.Theme = theme; swAntiFlicker.Invalidate();
            swEnforceRes.Theme = theme; swEnforceRes.Invalidate();
            swAutoStart.Theme = theme; swAutoStart.Invalidate();

            cardLogo.CardFill = theme.SurfaceCard;
            cardLogo.BorderColor = theme.OutlineVariant;
            cardLogo.Invalidate();
            lblLogoTitle.ForeColor = theme.Primary;
            btnPickLogo.Theme = theme; btnPickLogo.Invalidate();

            for (int i = 0; i < logoTiles.Length; i++)
            {
                logoTiles[i].Theme = theme;
                logoTiles[i].Selected = (logoStyle == i);
                logoTiles[i].Invalidate();
            }

            cardLogs.CardFill = theme.SurfaceCard;
            cardLogs.BorderColor = theme.OutlineVariant;
            cardLogs.Invalidate();
            lblLogsTitle.ForeColor = theme.Primary;
            btnOpenFolder.Theme = theme; btnOpenFolder.Invalidate();
            btnClearLog.Theme = theme; btnClearLog.Invalidate();
            pnlLogInner.BackColor = theme.SurfaceContainerLow;
            txtLog.BackColor = theme.SurfaceContainerLow;
            txtLog.ForeColor = theme.OnSurface;

            for (int i = 0; i < monitorCards.Count; i++)
                ApplyThemeToMonitorCard(monitorCards[i]);

            UpdateStatusUi();
            SyncTitleBarTheme();
        }

        private void ApplyThemeToMonitorCard(MonitorCardUi ui)
        {
            ui.Card.CardFill = theme.SurfaceCard;
            ui.Card.BorderColor = theme.OutlineVariant;
            ui.Card.Invalidate();

            ui.LblTitle.ForeColor = theme.OnSurface;
            ui.LblRes.ForeColor = theme.OnSurfaceVariant;
            ui.LblHz.ForeColor = theme.OnSurfaceVariant;

            ui.ChipRole.ChipFill = ui.Info.IsPrimary ? theme.PrimaryContainer : theme.SurfaceContainer;
            ui.ChipRole.ChipText = ui.Info.IsPrimary ? theme.OnPrimaryContainer : theme.OnSurfaceVariant;
            ui.ChipRole.Invalidate();

            ui.SwEnabled.Theme = theme; ui.SwEnabled.Invalidate();
            ui.SelRes.Theme = theme; ui.SelRes.Invalidate();
            ui.SelHz.Theme = theme; ui.SelHz.Invalidate();
            ui.BtnRestoreOne.Theme = theme; ui.BtnRestoreOne.Invalidate();

            UpdateMonitorCardStatusChip(ui);
        }

        private void BuildTray()
        {
            ContextMenuStrip menu = new ContextMenuStrip();

            trayOpenItem = new ToolStripMenuItem(I18n.T("tray_open"));
            trayOpenItem.Font = new Font(menu.Font, FontStyle.Bold);
            trayOpenItem.Click += new EventHandler(OnShowWindowMenuClick);
            menu.Items.Add(trayOpenItem);

            trayRestoreItem = new ToolStripMenuItem(I18n.T("tray_restore"));
            trayRestoreItem.Click += new EventHandler(OnManualRestoreAllClick);
            menu.Items.Add(trayRestoreItem);

            trayPauseItem = new ToolStripMenuItem(I18n.T("tray_pause"));
            trayPauseItem.Click += new EventHandler(OnTogglePauseClick);
            menu.Items.Add(trayPauseItem);

            menu.Items.Add(new ToolStripSeparator());

            trayExitItem = new ToolStripMenuItem(I18n.T("tray_exit"));
            trayExitItem.Click += new EventHandler(OnExitClick);
            menu.Items.Add(trayExitItem);

            notifyIcon = new NotifyIcon();
            notifyIcon.ContextMenuStrip = menu;
            notifyIcon.Visible = true;
            notifyIcon.MouseClick += new MouseEventHandler(OnTrayMouseClick);
            notifyIcon.DoubleClick += new EventHandler(OnShowWindowMenuClick);
            SetTooltip("RefreshRateGuard");
        }

        private void ApplyLogoAssets()
        {
            Bitmap newPreview = CreateLogoBitmap(80, logoStyle, customLogoPath, isPaused);
            Bitmap iconBmp = CreateLogoBitmap(32, logoStyle, customLogoPath, isPaused);
            IntPtr newHandle = iconBmp.GetHicon();
            Icon newIcon = Icon.FromHandle(newHandle);
            iconBmp.Dispose();

            Icon oldIcon = currentIcon;
            IntPtr oldHandle = currentIconHandle;
            this.Icon = newIcon;
            if (notifyIcon != null) notifyIcon.Icon = newIcon;
            currentIcon = newIcon;
            currentIconHandle = newHandle;

            if (oldIcon != null) oldIcon.Dispose();
            if (oldHandle != IntPtr.Zero) DestroyIcon(oldHandle);

            if (picLogo != null && !picLogo.IsDisposed)
            {
                Image oldImg = picLogo.Image;
                picLogo.Image = newPreview;
                if (currentPreviewBitmap != null && currentPreviewBitmap != oldImg)
                    currentPreviewBitmap.Dispose();
                if (oldImg != null) oldImg.Dispose();
                currentPreviewBitmap = newPreview;
            }
            else
            {
                newPreview.Dispose();
            }
        }

        private void RefreshLogoTilePreviews()
        {
            for (int i = 0; i < logoTiles.Length; i++)
            {
                M3LogoTile tile = logoTiles[i];
                if (tile == null || tile.IsDisposed) continue;
                Bitmap old = tile.PreviewBitmap;
                if (i == 4 && (string.IsNullOrEmpty(customLogoPath) || !File.Exists(customLogoPath)))
                    tile.PreviewBitmap = CreateCustomPlaceholderBitmap(72, theme);
                else
                    tile.PreviewBitmap = CreateLogoBitmap(72, i, customLogoPath, false);
                tile.Selected = (logoStyle == i);
                tile.Invalidate();
                if (old != null) old.Dispose();
            }
        }

        private static Bitmap CreateCustomPlaceholderBitmap(int size, M3Theme t)
        {
            Bitmap bmp = new Bitmap(size, size);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.HighQuality;
                g.Clear(Color.Transparent);
                float pad = size * 0.06f;
                RectangleF rect = new RectangleF(pad, pad, size - pad * 2f, size - pad * 2f);
                using (GraphicsPath path = M3Graphics.RoundedRect(rect, size * 0.22f))
                using (Pen pen = new Pen(t.Outline, Math.Max(2f, size * 0.055f)))
                {
                    pen.DashStyle = DashStyle.Dash;
                    g.DrawPath(pen, path);
                }
                float cx = size / 2f;
                float cy = size / 2f;
                float arm = size * 0.18f;
                using (Pen p = new Pen(t.Primary, Math.Max(2.5f, size * 0.075f)))
                {
                    p.StartCap = LineCap.Round;
                    p.EndCap = LineCap.Round;
                    g.DrawLine(p, cx - arm, cy, cx + arm, cy);
                    g.DrawLine(p, cx, cy - arm, cx, cy + arm);
                }
            }
            return bmp;
        }

        public static Bitmap CreateLogoBitmap(int size, int style, string customPath, bool paused)
        {
            Bitmap bmp = new Bitmap(size, size);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.HighQuality;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                g.Clear(Color.Transparent);

                float pad = size * 0.04f;
                RectangleF card = new RectangleF(pad, pad, size - pad * 2f, size - pad * 2f);
                float radius = size * 0.24f;

                bool drewCustom = false;
                if (style == 4 && !string.IsNullOrEmpty(customPath) && File.Exists(customPath))
                {
                    try
                    {
                        byte[] bytes = File.ReadAllBytes(customPath);
                        using (MemoryStream ms = new MemoryStream(bytes))
                        {
                            string ext = Path.GetExtension(customPath).ToLowerInvariant();
                            if (ext == ".ico")
                            {
                                using (Icon ic = new Icon(ms, size, size))
                                using (Bitmap raw = ic.ToBitmap())
                                {
                                    DrawClippedImage(g, raw, card, radius);
                                    drewCustom = true;
                                }
                            }
                            else
                            {
                                using (Image img = Image.FromStream(ms))
                                {
                                    DrawClippedImage(g, img, card, radius);
                                    drewCustom = true;
                                }
                            }
                        }
                    }
                    catch { drewCustom = false; }
                }

                if (!drewCustom)
                {
                    int effective = (style == 4) ? 0 : style;
                    if (effective == 0)
                    {
                        using (GraphicsPath bgPath = M3Graphics.RoundedRect(card, radius))
                        using (LinearGradientBrush bg = new LinearGradientBrush(card, Color.FromArgb(26, 115, 232), Color.FromArgb(11, 87, 208), 135f))
                        {
                            g.FillPath(bg, bgPath);
                        }

                        GraphicsPath shield = new GraphicsPath();
                        float cx = size * 0.50f;
                        shield.StartFigure();
                        shield.AddLine(cx, size * 0.18f, size * 0.77f, size * 0.28f);
                        shield.AddBezier(size * 0.77f, size * 0.28f, size * 0.78f, size * 0.57f, size * 0.67f, size * 0.73f, cx, size * 0.83f);
                        shield.AddBezier(cx, size * 0.83f, size * 0.33f, size * 0.73f, size * 0.22f, size * 0.57f, size * 0.23f, size * 0.28f);
                        shield.CloseFigure();

                        using (SolidBrush sFill = new SolidBrush(Color.FromArgb(46, 255, 255, 255)))
                        using (Pen sPen = new Pen(Color.White, Math.Max(1.6f, size * 0.068f)))
                        {
                            sPen.LineJoin = LineJoin.Round;
                            g.FillPath(sFill, shield);
                            g.DrawPath(sPen, shield);
                        }
                        shield.Dispose();

                        using (Pen pulse = new Pen(Color.White, Math.Max(1.6f, size * 0.068f)))
                        {
                            pulse.StartCap = LineCap.Round;
                            pulse.EndCap = LineCap.Round;
                            pulse.LineJoin = LineJoin.Round;
                            g.DrawLines(pulse, new PointF[]
                            {
                                new PointF(size * 0.31f, size * 0.51f),
                                new PointF(size * 0.40f, size * 0.51f),
                                new PointF(size * 0.455f, size * 0.37f),
                                new PointF(size * 0.535f, size * 0.63f),
                                new PointF(size * 0.595f, size * 0.51f),
                                new PointF(size * 0.69f, size * 0.51f)
                            });
                        }
                    }
                    else if (effective == 1)
                    {
                        using (GraphicsPath bgPath = M3Graphics.RoundedRect(card, radius))
                        using (LinearGradientBrush bg = new LinearGradientBrush(card, Color.FromArgb(79, 70, 229), Color.FromArgb(124, 58, 237), 45f))
                        {
                            g.FillPath(bg, bgPath);
                        }
                        float fw = size * 0.40f;
                        float fh = size * 0.42f;
                        float fr = size * 0.07f;

                        using (GraphicsPath p1 = M3Graphics.RoundedRect(new RectangleF(size * 0.16f, size * 0.21f, fw, fh), fr))
                        using (SolidBrush b1 = new SolidBrush(Color.FromArgb(85, 255, 255, 255)))
                            g.FillPath(b1, p1);

                        using (GraphicsPath p2 = M3Graphics.RoundedRect(new RectangleF(size * 0.30f, size * 0.29f, fw, fh), fr))
                        using (SolidBrush b2 = new SolidBrush(Color.FromArgb(160, 255, 255, 255)))
                            g.FillPath(b2, p2);

                        RectangleF f3 = new RectangleF(size * 0.44f, size * 0.37f, fw, fh);
                        using (GraphicsPath p3 = M3Graphics.RoundedRect(f3, fr))
                        using (SolidBrush b3 = new SolidBrush(Color.White))
                            g.FillPath(b3, p3);

                        using (SolidBrush accent = new SolidBrush(Color.FromArgb(99, 102, 241)))
                        {
                            g.FillPolygon(accent, new PointF[]
                            {
                                new PointF(f3.X + fw * 0.38f, f3.Y + fh * 0.28f),
                                new PointF(f3.X + fw * 0.72f, f3.Y + fh * 0.50f),
                                new PointF(f3.X + fw * 0.38f, f3.Y + fh * 0.72f)
                            });
                        }
                    }
                    else if (effective == 2)
                    {
                        using (GraphicsPath bgPath = M3Graphics.RoundedRect(card, radius))
                        using (SolidBrush bg = new SolidBrush(Color.FromArgb(30, 32, 37)))
                        using (Pen border = new Pen(Color.FromArgb(52, 58, 70), Math.Max(1f, size * 0.03f)))
                        {
                            g.FillPath(bg, bgPath);
                            g.DrawPath(border, bgPath);
                        }
                        RectangleF arcRect = new RectangleF(size * 0.18f, size * 0.23f, size * 0.64f, size * 0.64f);
                        float stroke = Math.Max(2f, size * 0.10f);
                        using (Pen track = new Pen(Color.FromArgb(58, 65, 78), stroke))
                        {
                            track.StartCap = LineCap.Round;
                            track.EndCap = LineCap.Round;
                            g.DrawArc(track, arcRect, 155f, 230f);
                        }
                        using (LinearGradientBrush grad = new LinearGradientBrush(arcRect, Color.FromArgb(6, 182, 212), Color.FromArgb(52, 211, 153), 0f))
                        using (Pen activeArc = new Pen(grad, stroke))
                        {
                            activeArc.StartCap = LineCap.Round;
                            activeArc.EndCap = LineCap.Round;
                            g.DrawArc(activeArc, arcRect, 200f, 185f);
                        }
                        float pivX = size * 0.50f;
                        float pivY = size * 0.57f;
                        using (Pen needle = new Pen(Color.White, Math.Max(1.6f, size * 0.07f)))
                        {
                            needle.StartCap = LineCap.Round;
                            needle.EndCap = LineCap.Round;
                            g.DrawLine(needle, pivX, pivY, size * 0.68f, size * 0.38f);
                        }
                        float hub = size * 0.14f;
                        using (SolidBrush hb = new SolidBrush(Color.White))
                            g.FillEllipse(hb, pivX - hub / 2f, pivY - hub / 2f, hub, hub);
                        RectangleF baseBar = new RectangleF(size * 0.32f, size * 0.74f, size * 0.36f, size * 0.07f);
                        using (GraphicsPath bp = M3Graphics.RoundedRect(baseBar, size * 0.035f))
                        using (SolidBrush bb = new SolidBrush(Color.FromArgb(75, 85, 99)))
                            g.FillPath(bb, bp);
                    }
                    else
                    {
                        using (GraphicsPath bgPath = M3Graphics.RoundedRect(card, radius))
                        using (SolidBrush bg = new SolidBrush(Color.FromArgb(211, 227, 253)))
                        using (Pen border = new Pen(Color.FromArgb(168, 199, 250), Math.Max(1f, size * 0.03f)))
                        {
                            g.FillPath(bg, bgPath);
                            g.DrawPath(border, bgPath);
                        }
                        using (Font f = new Font("Segoe UI", size * 0.42f, FontStyle.Bold, GraphicsUnit.Pixel))
                        using (SolidBrush tb = new SolidBrush(Color.FromArgb(11, 87, 208)))
                        {
                            StringFormat sf = new StringFormat();
                            sf.Alignment = StringAlignment.Center;
                            sf.LineAlignment = StringAlignment.Center;
                            g.DrawString("Hz", f, tb, new RectangleF(0f, size * 0.12f, size, size * 0.58f), sf);
                        }
                        RectangleF bar = new RectangleF(size * 0.25f, size * 0.71f, size * 0.50f, size * 0.095f);
                        using (GraphicsPath bp = M3Graphics.RoundedRect(bar, size * 0.048f))
                        using (LinearGradientBrush accent = new LinearGradientBrush(bar, Color.FromArgb(11, 87, 208), Color.FromArgb(14, 165, 233), 0f))
                            g.FillPath(accent, bp);
                    }
                }

                if (paused)
                {
                    float bs = size * 0.38f;
                    RectangleF badge = new RectangleF(size - bs - 1f, size - bs - 1f, bs, bs);
                    using (SolidBrush bBg = new SolidBrush(Color.FromArgb(100, 110, 125)))
                    using (Pen bBorder = new Pen(Color.White, Math.Max(1f, size * 0.045f)))
                    {
                        g.FillEllipse(bBg, badge);
                        g.DrawEllipse(bBorder, badge);
                    }
                    float barW = bs * 0.16f;
                    float barH = bs * 0.44f;
                    float barY = badge.Y + (bs - barH) / 2f;
                    using (SolidBrush wb = new SolidBrush(Color.White))
                    {
                        g.FillRectangle(wb, badge.X + bs * 0.28f, barY, barW, barH);
                        g.FillRectangle(wb, badge.X + bs * 0.56f, barY, barW, barH);
                    }
                }
            }
            return bmp;
        }

        private static void DrawClippedImage(Graphics g, Image img, RectangleF rect, float radius)
        {
            using (GraphicsPath path = M3Graphics.RoundedRect(rect, radius))
            {
                Region oldClip = g.Clip;
                g.SetClip(path);
                g.DrawImage(img, rect);
                g.Clip = oldClip;
            }
        }

        // =====================================================================
        // Monitor Discovery & Cards
        // =====================================================================
        private List<MonitorInfo> DiscoverMonitors()
        {
            List<MonitorInfo> list = new List<MonitorInfo>();
            for (uint i = 0; i < 32; i++)
            {
                DISPLAY_DEVICE d = new DISPLAY_DEVICE();
                d.cb = Marshal.SizeOf(d);
                if (!EnumDisplayDevices(null, i, ref d, 0)) break;
                if ((d.StateFlags & DISPLAY_DEVICE_ATTACHED_TO_DESKTOP) == 0) continue;

                DEVMODE cur = new DEVMODE();
                cur.dmSize = (short)Marshal.SizeOf(cur);
                if (!EnumDisplaySettings(d.DeviceName, ENUM_CURRENT_SETTINGS, ref cur)) continue;

                DISPLAY_DEVICE monDev = new DISPLAY_DEVICE();
                monDev.cb = Marshal.SizeOf(monDev);
                string key = "";
                if (EnumDisplayDevices(d.DeviceName, 0, ref monDev, 0) && !string.IsNullOrEmpty(monDev.DeviceID))
                {
                    string[] parts = monDev.DeviceID.Split('\\');
                    if (parts.Length >= 2 && !string.IsNullOrEmpty(parts[1]))
                        key = parts[1].Trim();
                }
                if (string.IsNullOrEmpty(key))
                    key = d.DeviceName.Replace("\\", "").Replace(".", "");

                string uniqueKey = key;
                int suffix = 2;
                while (ContainsMonitorKey(list, uniqueKey))
                {
                    uniqueKey = key + "_" + suffix;
                    suffix++;
                }

                MonitorInfo info = new MonitorInfo();
                info.Key = uniqueKey;
                info.DeviceName = d.DeviceName;
                info.AdapterName = d.DeviceString;
                info.IsPrimary = (d.StateFlags & DISPLAY_DEVICE_PRIMARY_DEVICE) != 0;
                info.CurWidth = cur.dmPelsWidth;
                info.CurHeight = cur.dmPelsHeight;
                info.CurHz = cur.dmDisplayFrequency;
                info.CurBpp = cur.dmBitsPerPel > 0 ? cur.dmBitsPerPel : 32;

                DEVMODE m = new DEVMODE();
                m.dmSize = (short)Marshal.SizeOf(m);
                for (int j = 0; EnumDisplaySettings(d.DeviceName, j, ref m); j++)
                {
                    if (m.dmPelsWidth < 1024 || m.dmPelsHeight < 720) continue;
                    string rk = m.dmPelsWidth + "x" + m.dmPelsHeight;
                    List<int> hzList;
                    if (!info.ModesByRes.TryGetValue(rk, out hzList))
                    {
                        hzList = new List<int>();
                        info.ModesByRes[rk] = hzList;
                    }
                    if (!hzList.Contains(m.dmDisplayFrequency))
                        hzList.Add(m.dmDisplayFrequency);
                }

                string curRk = info.CurWidth + "x" + info.CurHeight;
                if (!info.ModesByRes.ContainsKey(curRk))
                    info.ModesByRes[curRk] = new List<int> { info.CurHz };
                else if (!info.ModesByRes[curRk].Contains(info.CurHz))
                    info.ModesByRes[curRk].Add(info.CurHz);

                foreach (KeyValuePair<string, List<int>> kv in info.ModesByRes)
                {
                    kv.Value.Sort();
                    info.SortedResolutions.Add(kv.Key);
                }

                info.SortedResolutions.Sort(delegate(string a, string b)
                {
                    int aw, ah, bw, bh;
                    ParseResolution(a, out aw, out ah);
                    ParseResolution(b, out bw, out bh);
                    int cmp = (bw * bh).CompareTo(aw * ah);
                    if (cmp != 0) return cmp;
                    return bw.CompareTo(aw);
                });

                list.Add(info);
            }

            list.Sort(delegate(MonitorInfo a, MonitorInfo b)
            {
                if (a.IsPrimary != b.IsPrimary) return a.IsPrimary ? -1 : 1;
                return string.Compare(a.DeviceName, b.DeviceName, StringComparison.OrdinalIgnoreCase);
            });
            return list;
        }

        private static bool ContainsMonitorKey(List<MonitorInfo> list, string key)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i].Key, key, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        private static bool ParseResolution(string text, out int w, out int h)
        {
            w = 0; h = 0;
            if (string.IsNullOrEmpty(text)) return false;
            string[] parts = text.Replace('×', 'x').Split('x');
            if (parts.Length != 2) return false;
            return int.TryParse(parts[0].Trim(), out w) && int.TryParse(parts[1].Trim(), out h);
        }

        private void EnsureRulesForMonitors(List<MonitorInfo> monitors)
        {
            for (int i = 0; i < monitors.Count; i++)
            {
                MonitorInfo mon = monitors[i];
                MonitorRule rule;
                if (!rules.TryGetValue(mon.Key, out rule))
                {
                    rule = new MonitorRule();
                    rule.Key = mon.Key;
                    rule.Enabled = true;
                    rule.TargetWidth = mon.CurWidth;
                    rule.TargetHeight = mon.CurHeight;
                    List<int> hzList = mon.ModesByRes[mon.CurWidth + "x" + mon.CurHeight];
                    rule.TargetHz = hzList[hzList.Count - 1];
                    rules[mon.Key] = rule;
                }
                else
                {
                    string rk = rule.TargetWidth + "x" + rule.TargetHeight;
                    if (!mon.ModesByRes.ContainsKey(rk))
                    {
                        rule.TargetWidth = mon.CurWidth;
                        rule.TargetHeight = mon.CurHeight;
                        rk = mon.CurWidth + "x" + mon.CurHeight;
                    }
                    List<int> hzList = mon.ModesByRes[rk];
                    if (!hzList.Contains(rule.TargetHz))
                        rule.TargetHz = hzList[hzList.Count - 1];
                }
            }
        }

        private void RebuildMonitorCards()
        {
            if (pnlMonitorScroll == null || pnlMonitorScroll.IsDisposed) return;
            pnlMonitorScroll.SuspendLayout();
            pnlMonitorScroll.Controls.Clear();
            monitorCards.Clear();

            int cardW = currentMonitors.Count > 3 ? 586 : 604;
            int y = 2;

            for (int i = 0; i < currentMonitors.Count; i++)
            {
                MonitorInfo mon = currentMonitors[i];
                MonitorRule rule = rules[mon.Key];

                M3Card card = new M3Card();
                card.CornerRadius = 20;
                card.Location = new Point(4, y);
                card.Size = new Size(cardW, 118);

                MonitorCardUi ui = new MonitorCardUi();
                ui.Info = mon;
                ui.Rule = rule;
                ui.Card = card;
                ui.SuppressEvents = true;

                M3Chip chipRole = new M3Chip();
                chipRole.Text = mon.IsPrimary ? I18n.T("role_primary") : I18n.T("role_secondary");
                chipRole.Size = new Size(76, 24);
                chipRole.Location = new Point(20, 19);
                ui.ChipRole = chipRole;
                card.Controls.Add(chipRole);

                Label lblTitle = new Label();
                lblTitle.Text = mon.Key + " · " + mon.DeviceName.Replace(@"\\.\", "");
                lblTitle.Font = new Font("Microsoft YaHei UI", 10.5F, FontStyle.Bold, GraphicsUnit.Point);
                lblTitle.Location = new Point(104, 18);
                lblTitle.AutoSize = true;
                ui.LblTitle = lblTitle;
                card.Controls.Add(lblTitle);

                M3Chip chipCur = new M3Chip();
                chipCur.ShowDot = true;
                chipCur.Size = new Size(156, 26);
                chipCur.Location = new Point(cardW - 228, 18);
                ui.ChipCurrent = chipCur;
                card.Controls.Add(chipCur);

                M3Switch sw = new M3Switch();
                sw.Location = new Point(cardW - 64, 17);
                sw.Checked = rule.Enabled;
                ui.SwEnabled = sw;
                card.Controls.Add(sw);

                Label lblRes = new Label();
                lblRes.Text = I18n.T("lbl_target_res");
                lblRes.Font = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Regular, GraphicsUnit.Point);
                lblRes.Location = new Point(20, 72);
                lblRes.AutoSize = true;
                ui.LblRes = lblRes;
                card.Controls.Add(lblRes);

                M3Select selRes = new M3Select();
                selRes.Size = new Size(134, 34);
                selRes.Location = new Point(98, 65);
                string tResKey = rule.TargetWidth + "x" + rule.TargetHeight;
                int selIdx = 0;
                for (int r = 0; r < mon.SortedResolutions.Count; r++)
                {
                    string rk = mon.SortedResolutions[r];
                    selRes.Items.Add(rk.Replace("x", "×"));
                    if (rk == tResKey) selIdx = r;
                }
                if (selRes.Items.Count > 0) selRes.SelectedIndex = selIdx;
                ui.SelRes = selRes;
                card.Controls.Add(selRes);

                Label lblHz = new Label();
                lblHz.Text = I18n.T("lbl_target_hz");
                lblHz.Font = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Regular, GraphicsUnit.Point);
                lblHz.Location = new Point(250, 72);
                lblHz.AutoSize = true;
                ui.LblHz = lblHz;
                card.Controls.Add(lblHz);

                M3Select selHz = new M3Select();
                selHz.Size = new Size(106, 34);
                selHz.Location = new Point(324, 65);
                ui.SelHz = selHz;
                PopulateCardHzSelect(ui, tResKey, rule.TargetHz);
                card.Controls.Add(selHz);

                M3Button btnOne = new M3Button();
                btnOne.Variant = M3ButtonVariant.Tonal;
                btnOne.Text = I18n.T("btn_restore_one");
                btnOne.Size = new Size(104, 34);
                btnOne.Location = new Point(cardW - 122, 65);
                ui.BtnRestoreOne = btnOne;
                card.Controls.Add(btnOne);

                MonitorCardUi cap = ui;
                sw.CheckedChanged += delegate(object s, EventArgs e)
                {
                    if (cap.SuppressEvents) return;
                    cap.Rule.Enabled = cap.SwEnabled.Checked;
                    SaveSettings();
                    UpdateMonitorCardStatusChip(cap);
                    WriteLog(string.Format("RULE_UPDATED: {0} enabled={1} target={2}x{3}@{4}Hz",
                        cap.Rule.Key, cap.Rule.Enabled, cap.Rule.TargetWidth, cap.Rule.TargetHeight, cap.Rule.TargetHz));
                };

                selRes.SelectedIndexChanged += delegate(object s, EventArgs e)
                {
                    if (cap.SuppressEvents || cap.SelRes.SelectedItem == null) return;
                    string rk = cap.SelRes.SelectedItem.Replace("×", "x");
                    int w, h;
                    if (!ParseResolution(rk, out w, out h)) return;
                    cap.Rule.TargetWidth = w;
                    cap.Rule.TargetHeight = h;

                    cap.SuppressEvents = true;
                    int newHz = PopulateCardHzSelect(cap, rk, cap.Rule.TargetHz);
                    cap.Rule.TargetHz = newHz;
                    cap.SuppressEvents = false;

                    SaveSettings();
                    UpdateMonitorCardStatusChip(cap);
                    WriteLog(string.Format("RULE_UPDATED: {0} target={1}x{2}@{3}Hz",
                        cap.Rule.Key, cap.Rule.TargetWidth, cap.Rule.TargetHeight, cap.Rule.TargetHz));
                };

                selHz.SelectedIndexChanged += delegate(object s, EventArgs e)
                {
                    if (cap.SuppressEvents || cap.SelHz.SelectedItem == null) return;
                    int hz;
                    string raw = cap.SelHz.SelectedItem.Replace("Hz", "").Trim();
                    if (!int.TryParse(raw, out hz)) return;
                    cap.Rule.TargetHz = hz;

                    SaveSettings();
                    UpdateMonitorCardStatusChip(cap);
                    WriteLog(string.Format("RULE_UPDATED: {0} target={1}x{2}@{3}Hz",
                        cap.Rule.Key, cap.Rule.TargetWidth, cap.Rule.TargetHeight, cap.Rule.TargetHz));
                };

                btnOne.Click += delegate(object s, EventArgs e)
                {
                    CheckAndRestoreAll("manual-single", true, cap.Info.Key);
                };

                ui.SuppressEvents = false;
                ApplyThemeToMonitorCard(ui);
                monitorCards.Add(ui);
                pnlMonitorScroll.Controls.Add(card);
                y += 132;
            }

            pnlMonitorScroll.ResumeLayout();
        }

        private int PopulateCardHzSelect(MonitorCardUi ui, string resKey, int preferredHz)
        {
            List<int> hzList;
            if (!ui.Info.ModesByRes.TryGetValue(resKey, out hzList) || hzList.Count == 0)
                hzList = new List<int> { preferredHz > 0 ? preferredHz : 60 };

            ui.SelHz.Items.Clear();
            int selIdx = hzList.Count - 1;
            for (int i = 0; i < hzList.Count; i++)
            {
                ui.SelHz.Items.Add(hzList[i] + " Hz");
                if (hzList[i] == preferredHz) selIdx = i;
            }
            ui.SelHz.SelectedIndex = selIdx;
            ui.SelHz.Invalidate();
            return hzList[selIdx];
        }

        private void UpdateMonitorCardStatusChip(MonitorCardUi ui)
        {
            MonitorInfo m = ui.Info;
            MonitorRule r = ui.Rule;
            ui.ChipCurrent.Text = string.Format("{0}×{1} · {2}Hz", m.CurWidth, m.CurHeight, m.CurHz);
            if (!r.Enabled)
            {
                ui.ChipCurrent.ChipFill = theme.SurfaceContainer;
                ui.ChipCurrent.ChipText = theme.OnSurfaceVariant;
                ui.ChipCurrent.DotColor = theme.Outline;
            }
            else if (m.CurWidth == r.TargetWidth && m.CurHeight == r.TargetHeight && m.CurHz >= r.TargetHz)
            {
                ui.ChipCurrent.ChipFill = theme.SuccessContainer;
                ui.ChipCurrent.ChipText = theme.OnSuccessContainer;
                ui.ChipCurrent.DotColor = theme.SuccessDot;
            }
            else
            {
                ui.ChipCurrent.ChipFill = theme.WarningContainer;
                ui.ChipCurrent.ChipText = theme.OnWarningContainer;
                ui.ChipCurrent.DotColor = theme.WarningDot;
            }
            ui.ChipCurrent.Invalidate();
        }

        private void RefreshMonitorCardsData()
        {
            List<MonitorInfo> latest = DiscoverMonitors();
            bool changed = latest.Count != currentMonitors.Count;
            if (!changed)
            {
                for (int i = 0; i < latest.Count; i++)
                {
                    if (!string.Equals(latest[i].Key, currentMonitors[i].Key, StringComparison.OrdinalIgnoreCase) ||
                        !string.Equals(latest[i].DeviceName, currentMonitors[i].DeviceName, StringComparison.OrdinalIgnoreCase) ||
                        latest[i].IsPrimary != currentMonitors[i].IsPrimary)
                    {
                        changed = true;
                        break;
                    }
                }
            }

            currentMonitors = latest;
            EnsureRulesForMonitors(currentMonitors);

            if (changed)
            {
                RebuildMonitorCards();
                return;
            }

            for (int i = 0; i < monitorCards.Count; i++)
            {
                MonitorCardUi ui = monitorCards[i];
                for (int j = 0; j < currentMonitors.Count; j++)
                {
                    if (string.Equals(currentMonitors[j].Key, ui.Info.Key, StringComparison.OrdinalIgnoreCase))
                    {
                        ui.Info = currentMonitors[j];
                        break;
                    }
                }
                UpdateMonitorCardStatusChip(ui);
            }
        }

        private void UpdateStatusUi()
        {
            int maxCooldown = 0;
            DateTime now = DateTime.UtcNow;
            for (int i = 0; i < currentMonitors.Count; i++)
            {
                MonitorRule r;
                if (rules.TryGetValue(currentMonitors[i].Key, out r) && r.Enabled && now < r.CooldownUntilUtc)
                {
                    int left = (int)Math.Ceiling((r.CooldownUntilUtc - now).TotalSeconds);
                    if (left > maxCooldown) maxCooldown = left;
                }
            }

            if (isPaused)
            {
                chipGlobalStatus.Text = I18n.T("status_paused");
                chipGlobalStatus.ChipFill = theme.SurfaceContainerHighest;
                chipGlobalStatus.ChipText = theme.OnSurfaceVariant;
                chipGlobalStatus.DotColor = theme.Outline;
                if (trayPauseItem != null) trayPauseItem.Text = I18n.T("tray_resume");
                btnQuickPause.GlyphKind = 3;
            }
            else if (maxCooldown > 0)
            {
                chipGlobalStatus.Text = string.Format(I18n.T("status_cooldown_fmt"), maxCooldown);
                chipGlobalStatus.ChipFill = theme.WarningContainer;
                chipGlobalStatus.ChipText = theme.OnWarningContainer;
                chipGlobalStatus.DotColor = theme.WarningDot;
                if (trayPauseItem != null) trayPauseItem.Text = I18n.T("tray_pause");
                btnQuickPause.GlyphKind = 2;
            }
            else
            {
                chipGlobalStatus.Text = I18n.T("status_active");
                chipGlobalStatus.ChipFill = theme.SuccessContainer;
                chipGlobalStatus.ChipText = theme.OnSuccessContainer;
                chipGlobalStatus.DotColor = theme.SuccessDot;
                if (trayPauseItem != null) trayPauseItem.Text = I18n.T("tray_pause");
                btnQuickPause.GlyphKind = 2;
            }
            chipGlobalStatus.Invalidate();
            btnQuickPause.Invalidate();

            StringBuilder sb = new StringBuilder();
            sb.Append(isPaused ? I18n.T("tray_paused") : (maxCooldown > 0 ? I18n.T("tray_cooldown") : I18n.T("tray_active")));
            if (currentMonitors.Count > 0)
            {
                sb.Append(" | ");
                for (int i = 0; i < currentMonitors.Count; i++)
                {
                    if (i > 0) sb.Append(" ");
                    sb.Append(currentMonitors[i].IsPrimary ? I18n.T("tray_p_short") : I18n.T("tray_s_short"));
                    sb.Append(currentMonitors[i].CurHz);
                    sb.Append("Hz");
                }
            }
            SetTooltip(sb.ToString());
        }

        private string BuildMonitorLogSummary(List<MonitorInfo> monitors)
        {
            List<string> parts = new List<string>();
            for (int i = 0; i < monitors.Count; i++)
            {
                MonitorInfo m = monitors[i];
                MonitorRule r;
                if (rules.TryGetValue(m.Key, out r))
                {
                    parts.Add(string.Format("{0}({1}):{2}x{3}@{4}Hz->target={5}x{6}@{7}Hz",
                        m.Key, m.IsPrimary ? "P" : "S", m.CurWidth, m.CurHeight, m.CurHz,
                        r.TargetWidth, r.TargetHeight, r.TargetHz));
                }
            }
            return string.Join(" | ", parts.ToArray());
        }

        // =====================================================================
        // Core Display Restore Engine
        // =====================================================================
        private void CheckAndRestoreAll(string reason, bool force, string onlyKey)
        {
            if (isCleanedUp) return;
            if (isPaused && !force)
            {
                UpdateStatusUi();
                return;
            }

            currentMonitors = DiscoverMonitors();
            EnsureRulesForMonitors(currentMonitors);

            for (int i = 0; i < currentMonitors.Count; i++)
            {
                MonitorInfo mon = currentMonitors[i];
                if (!string.IsNullOrEmpty(onlyKey) && !string.Equals(mon.Key, onlyKey, StringComparison.OrdinalIgnoreCase))
                    continue;

                MonitorRule rule;
                if (!rules.TryGetValue(mon.Key, out rule)) continue;
                if (!rule.Enabled && string.IsNullOrEmpty(onlyKey)) continue;

                RestoreSingleMonitor(mon, rule, reason, force);
            }

            if (Visible && activeTab == 0) RefreshMonitorCardsData();
            UpdateStatusUi();
        }

        private void RestoreSingleMonitor(MonitorInfo mon, MonitorRule rule, string reason, bool force)
        {
            string curDesc = string.Format("{0}x{1}@{2}Hz", mon.CurWidth, mon.CurHeight, mon.CurHz);
            string targetResKey = rule.TargetWidth + "x" + rule.TargetHeight;
            string targetDesc = string.Format("{0}x{1}@{2}Hz", rule.TargetWidth, rule.TargetHeight, rule.TargetHz);

            bool resMatches = (mon.CurWidth == rule.TargetWidth && mon.CurHeight == rule.TargetHeight);
            bool hzMatches = (mon.CurHz >= rule.TargetHz);

            if (resMatches && hzMatches)
            {
                if (rule.LastRestoreUtc != DateTime.MinValue && (DateTime.UtcNow - rule.LastRestoreUtc).TotalSeconds >= 15.0)
                {
                    rule.RapidDropCount = 0;
                    rule.CooldownUntilUtc = DateTime.MinValue;
                }
                if (force)
                    WriteLog(string.Format("OK ({0}): {1} ({2}) already at {3}", reason, mon.Key, mon.DeviceName, curDesc));
                return;
            }

            if (!resMatches && !enforceResolution && !force) return;

            if (!force && antiFlickerEnabled)
            {
                if (DateTime.UtcNow < rule.CooldownUntilUtc) return;
                if (rule.LastRestoreUtc != DateTime.MinValue && (DateTime.UtcNow - rule.LastRestoreUtc).TotalSeconds < 20.0)
                {
                    rule.RapidDropCount++;
                    if (rule.RapidDropCount >= 2)
                    {
                        rule.CooldownUntilUtc = DateTime.UtcNow.AddSeconds(30.0);
                        rule.RapidDropCount = 0;
                        WriteLog(string.Format("COOLDOWN: {0} ({1}) reverted twice within 20s, waiting 30s", mon.Key, mon.DeviceName));
                        return;
                    }
                }
                else
                {
                    rule.RapidDropCount = 0;
                }
            }
            else if (force)
            {
                rule.RapidDropCount = 0;
                rule.CooldownUntilUtc = DateTime.MinValue;
            }

            List<int> supportedHz;
            if (!mon.ModesByRes.TryGetValue(targetResKey, out supportedHz) || !supportedHz.Contains(rule.TargetHz))
            {
                WriteLog(string.Format("ERROR ({0}): {1} ({2}) does not support {3}", reason, mon.Key, mon.DeviceName, targetDesc));
                return;
            }

            DEVMODE dm = new DEVMODE();
            dm.dmSize = (short)Marshal.SizeOf(dm);
            if (!EnumDisplaySettings(mon.DeviceName, ENUM_CURRENT_SETTINGS, ref dm))
            {
                WriteLog(string.Format("ERROR ({0}): EnumDisplaySettings failed for {1} ({2})", reason, mon.Key, mon.DeviceName));
                return;
            }

            dm.dmBitsPerPel = mon.CurBpp;
            dm.dmPelsWidth = rule.TargetWidth;
            dm.dmPelsHeight = rule.TargetHeight;
            dm.dmDisplayFrequency = rule.TargetHz;
            dm.dmFields = DM_BITSPERPEL | DM_PELSWIDTH | DM_PELSHEIGHT | DM_DISPLAYFREQUENCY;
            rule.LastRestoreUtc = DateTime.UtcNow;

            int rc = ChangeDisplaySettingsEx(mon.DeviceName, ref dm, IntPtr.Zero, CDS_UPDATEREGISTRY, IntPtr.Zero);
            if (rc == DISP_CHANGE_SUCCESSFUL)
            {
                WriteLog(string.Format("CHANGED ({0}): {1} ({2}) {3} -> {4} (rc={5})", reason, mon.Key, mon.DeviceName, curDesc, targetDesc, rc));
                mon.CurWidth = rule.TargetWidth;
                mon.CurHeight = rule.TargetHeight;
                mon.CurHz = rule.TargetHz;
            }
            else
            {
                WriteLog(string.Format("ERROR ({0}): {1} ({2}) {3} -> {4} failed (rc={5})", reason, mon.Key, mon.DeviceName, curDesc, targetDesc, rc));
            }
        }

        // =====================================================================
        // Settings, Logging & Handlers
        // =====================================================================
        private void LoadSettings()
        {
            try
            {
                if (!File.Exists(settingsFile)) return;
                string[] lines = File.ReadAllLines(settingsFile, Encoding.UTF8);
                string section = "Guard";
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i].Trim();
                    if (line.Length == 0 || line.StartsWith("#")) continue;
                    if (line.StartsWith("[") && line.EndsWith("]"))
                    {
                        section = line.Substring(1, line.Length - 2).Trim();
                        continue;
                    }
                    int idx = line.IndexOf('=');
                    if (idx <= 0) continue;
                    string key = line.Substring(0, idx).Trim();
                    string val = line.Substring(idx + 1).Trim();
                    int intVal;

                    if (string.Equals(section, "Guard", StringComparison.OrdinalIgnoreCase))
                    {
                        if (key == "Language")
                            languageSetting = I18n.NormalizeSetting(val);
                        else if (key == "PollSeconds" && int.TryParse(val, out intVal) && intVal >= 3 && intVal <= 300)
                            pollSeconds = intVal;
                        else if (key == "AntiFlicker")
                            antiFlickerEnabled = (val == "1" || val.Equals("true", StringComparison.OrdinalIgnoreCase));
                        else if (key == "EnforceResolution")
                            enforceResolution = (val == "1" || val.Equals("true", StringComparison.OrdinalIgnoreCase));
                        else if (key == "LogoStyle" && int.TryParse(val, out intVal) && intVal >= 0 && intVal <= 4)
                            logoStyle = intVal;
                        else if (key == "CustomLogoPath")
                            customLogoPath = val;
                        else if (key == "DarkMode")
                            darkMode = (val == "1" || val.Equals("true", StringComparison.OrdinalIgnoreCase));
                    }
                    else if (section.StartsWith("Monitor.", StringComparison.OrdinalIgnoreCase))
                    {
                        string monKey = section.Substring("Monitor.".Length).Trim();
                        if (string.IsNullOrEmpty(monKey)) continue;
                        MonitorRule rule;
                        if (!rules.TryGetValue(monKey, out rule))
                        {
                            rule = new MonitorRule();
                            rule.Key = monKey;
                            rules[monKey] = rule;
                        }
                        if (key == "Enabled")
                            rule.Enabled = (val == "1" || val.Equals("true", StringComparison.OrdinalIgnoreCase));
                        else if (key == "TargetWidth" && int.TryParse(val, out intVal) && intVal >= 640)
                            rule.TargetWidth = intVal;
                        else if (key == "TargetHeight" && int.TryParse(val, out intVal) && intVal >= 480)
                            rule.TargetHeight = intVal;
                        else if (key == "TargetHz" && int.TryParse(val, out intVal) && intVal >= 24 && intVal <= 1000)
                            rule.TargetHz = intVal;
                    }
                }
            }
            catch { }
        }

        private void SaveSettings()
        {
            try
            {
                List<string> lines = new List<string>();
                lines.Add("[Guard]");
                lines.Add("Language=" + languageSetting);
                lines.Add("PollSeconds=" + pollSeconds);
                lines.Add("AntiFlicker=" + (antiFlickerEnabled ? "1" : "0"));
                lines.Add("EnforceResolution=" + (enforceResolution ? "1" : "0"));
                lines.Add("LogoStyle=" + logoStyle);
                lines.Add("CustomLogoPath=" + (customLogoPath ?? ""));
                lines.Add("DarkMode=" + (darkMode ? "1" : "0"));

                foreach (KeyValuePair<string, MonitorRule> kv in rules)
                {
                    MonitorRule r = kv.Value;
                    lines.Add("");
                    lines.Add("[Monitor." + r.Key + "]");
                    lines.Add("Enabled=" + (r.Enabled ? "1" : "0"));
                    lines.Add("TargetWidth=" + r.TargetWidth);
                    lines.Add("TargetHeight=" + r.TargetHeight);
                    lines.Add("TargetHz=" + r.TargetHz);
                }
                File.WriteAllLines(settingsFile, lines.ToArray(), new UTF8Encoding(false));
            }
            catch { }
        }

        private int GetSelectedPollSeconds()
        {
            if (selPoll == null) return DefaultPollSeconds;
            switch (selPoll.SelectedIndex)
            {
                case 0: return 5;
                case 1: return 10;
                case 2: return 15;
                case 3: return 30;
                default: return DefaultPollSeconds;
            }
        }

        private void SetAutoStartShortcut(bool enable)
        {
            if (enable)
            {
                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                if (shellType == null) throw new InvalidOperationException("WScript.Shell unavailable");
                object shell = Activator.CreateInstance(shellType);
                object shortcut = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { startupLinkPath });
                Type scType = shortcut.GetType();
                scType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { exePath });
                scType.InvokeMember("Arguments", BindingFlags.SetProperty, null, shortcut, new object[] { "--minimized" });
                scType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { baseDir.TrimEnd('\\') });
                scType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, new object[] { "RefreshRateGuard v1.1.0 (Truman)" });
                scType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
                Marshal.FinalReleaseComObject(shortcut);
                Marshal.FinalReleaseComObject(shell);
            }
            else
            {
                if (File.Exists(startupLinkPath)) File.Delete(startupLinkPath);
            }
        }

        private void LoadExistingLogIntoBox()
        {
            if (txtLog == null) return;
            try
            {
                if (File.Exists(logFile))
                {
                    string[] lines = File.ReadAllLines(logFile, Encoding.UTF8);
                    txtLog.Text = string.Join(Environment.NewLine, lines);
                    if (txtLog.Text.Length > 0) txtLog.AppendText(Environment.NewLine);
                    txtLog.SelectionStart = txtLog.Text.Length;
                    txtLog.ScrollToCaret();
                }
            }
            catch { }
        }

        private void WriteLog(string message)
        {
            string line = "[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "] " + message;
            try
            {
                List<string> lines = new List<string>();
                if (File.Exists(logFile)) lines.AddRange(File.ReadAllLines(logFile, Encoding.UTF8));
                lines.Add(line);
                if (lines.Count > 200) lines = lines.GetRange(lines.Count - 200, 200);
                File.WriteAllLines(logFile, lines.ToArray(), new UTF8Encoding(false));
            }
            catch { }

            SafeBeginInvoke(new MethodInvoker(delegate
            {
                if (txtLog == null || txtLog.IsDisposed) return;
                if (txtLog.TextLength > 24000) txtLog.Clear();
                txtLog.AppendText(line + Environment.NewLine);
                txtLog.SelectionStart = txtLog.TextLength;
                txtLog.ScrollToCaret();
            }));
        }

        private void SetTooltip(string text)
        {
            if (notifyIcon == null) return;
            if (string.IsNullOrEmpty(text)) { notifyIcon.Text = "RefreshRateGuard"; return; }
            notifyIcon.Text = text.Length > 63 ? text.Substring(0, 63) : text;
        }

        private void StartShowWindowListener()
        {
            showListenerThread = new Thread(delegate()
            {
                while (!stopListener)
                {
                    try
                    {
                        if (showEvent.WaitOne(500))
                        {
                            if (stopListener) break;
                            SafeBeginInvoke(new MethodInvoker(delegate { ShowMainWindow(); }));
                        }
                    }
                    catch { break; }
                }
            });
            showListenerThread.IsBackground = true;
            showListenerThread.Start();
        }

        private void ShowMainWindow()
        {
            if (isCleanedUp || IsDisposed) return;
            allowShowWindow = true;
            if (!ShowInTaskbar) ShowInTaskbar = true;
            RefreshMonitorCardsData();
            UpdateStatusUi();
            if (!Visible) Show();
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            BringToFront();
            Activate();
        }

        private void SafeBeginInvoke(MethodInvoker action)
        {
            if (isCleanedUp || IsDisposed || !IsHandleCreated) return;
            try
            {
                if (InvokeRequired) BeginInvoke(action);
                else action();
            }
            catch { }
        }

        private void ScheduleDebouncedCheck(string reason)
        {
            if (isCleanedUp || isPaused) return;
            SafeBeginInvoke(new MethodInvoker(delegate
            {
                if (isCleanedUp || isPaused) return;
                pendingReason = reason;
                debounceTimer.Stop();
                debounceTimer.Start();
            }));
        }

        private void OnDisplaySettingsChanged(object sender, EventArgs e)
        {
            SafeBeginInvoke(new MethodInvoker(delegate
            {
                if (Visible && activeTab == 0) RefreshMonitorCardsData();
            }));
            ScheduleDebouncedCheck("DisplaySettingsChanged");
        }

        private void OnSessionSwitch(object sender, SessionSwitchEventArgs e)
        {
            if (e.Reason == SessionSwitchReason.SessionUnlock || e.Reason == SessionSwitchReason.ConsoleConnect)
                ScheduleDebouncedCheck("SessionUnlock");
        }

        private void OnDebounceTick(object sender, EventArgs e)
        {
            debounceTimer.Stop();
            CheckAndRestoreAll(pendingReason, false, null);
        }

        private void OnPollTick(object sender, EventArgs e)
        {
            if (Visible && activeTab == 0) RefreshMonitorCardsData();
            CheckAndRestoreAll("poll", false, null);
        }

        private void OnLanguageSelectionChanged(object sender, EventArgs e)
        {
            if (isInitializingUi) return;
            switch (selLanguage.SelectedIndex)
            {
                case 0: languageSetting = "auto"; break;
                case 1: languageSetting = "zh-CN"; break;
                case 2: languageSetting = "zh-TW"; break;
                case 3: languageSetting = "en"; break;
                default: languageSetting = "auto"; break;
            }
            I18n.CurrentLang = I18n.ResolveLanguage(languageSetting);
            ApplyLanguage();
            SaveSettings();
            WriteLog("LANG_CHANGED: setting=" + languageSetting + ", active=" + I18n.CurrentLang);
        }

        private void OnGlobalSettingChanged(object sender, EventArgs e)
        {
            if (isInitializingUi) return;
            pollSeconds = GetSelectedPollSeconds();
            if (pollTimer != null) pollTimer.Interval = pollSeconds * 1000;

            antiFlickerEnabled = swAntiFlicker.Checked;
            if (!antiFlickerEnabled)
            {
                foreach (KeyValuePair<string, MonitorRule> kv in rules)
                {
                    kv.Value.CooldownUntilUtc = DateTime.MinValue;
                    kv.Value.RapidDropCount = 0;
                }
            }
            enforceResolution = swEnforceRes.Checked;
            SaveSettings();
            UpdateStatusUi();
            WriteLog(string.Format("SETTINGS_UPDATED: poll={0}s, antiFlicker={1}, enforceRes={2}",
                pollSeconds, antiFlickerEnabled, enforceResolution));
        }

        private void OnLogoTileClick(int idx)
        {
            if (idx == 4 && (string.IsNullOrEmpty(customLogoPath) || !File.Exists(customLogoPath)))
            {
                OnPickCustomLogoClick(this, EventArgs.Empty);
                return;
            }
            logoStyle = idx;
            for (int i = 0; i < logoTiles.Length; i++)
            {
                logoTiles[i].Selected = (i == logoStyle);
                logoTiles[i].Invalidate();
            }
            ApplyLogoAssets();
            SaveSettings();
            WriteLog("LOGO_CHANGED: style=" + logoStyle);
        }

        private void OnPickCustomLogoClick(object sender, EventArgs e)
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Title = I18n.T("dlg_logo_title");
                dlg.Filter = I18n.T("dlg_logo_filter");
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    string ext = Path.GetExtension(dlg.FileName).ToLowerInvariant();
                    string dst = Path.Combine(baseDir, "custom-logo" + ext);
                    File.Copy(dlg.FileName, dst, true);
                    customLogoPath = dst;
                    logoStyle = 4;
                    ApplyLogoAssets();
                    RefreshLogoTilePreviews();
                    SaveSettings();
                    WriteLog("LOGO_CUSTOM_SET: " + Path.GetFileName(dst));
                }
                catch (Exception ex)
                {
                    MessageBox.Show(I18n.T("err_logo") + ex.Message, I18n.T("err_title"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void OnAutoStartChanged(object sender, EventArgs e)
        {
            if (isInitializingUi) return;
            try
            {
                SetAutoStartShortcut(swAutoStart.Checked);
                WriteLog("AUTOSTART_UPDATED: " + (swAutoStart.Checked ? "enabled (--minimized)" : "disabled"));
            }
            catch (Exception ex)
            {
                WriteLog("ERROR (autostart): " + ex.Message);
                MessageBox.Show(I18n.T("err_autostart") + ex.Message, I18n.T("err_title"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                isInitializingUi = true;
                swAutoStart.Checked = File.Exists(startupLinkPath);
                isInitializingUi = false;
            }
        }

        private void OnToggleThemeClick(object sender, EventArgs e)
        {
            darkMode = !darkMode;
            theme = darkMode ? M3Theme.Dark() : M3Theme.Light();
            ApplyThemeToAll();
            RefreshLogoTilePreviews();
            SaveSettings();
            WriteLog("THEME_CHANGED: " + (darkMode ? "dark" : "light"));
        }

        private void OnTrayMouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) ShowMainWindow();
        }

        private void OnShowWindowMenuClick(object sender, EventArgs e) { ShowMainWindow(); }
        private void OnManualRestoreAllClick(object sender, EventArgs e) { CheckAndRestoreAll("manual-all", true, null); }

        private void OnTogglePauseClick(object sender, EventArgs e)
        {
            isPaused = !isPaused;
            if (isPaused)
            {
                debounceTimer.Stop();
                WriteLog("GUARD_PAUSED");
            }
            else
            {
                WriteLog("GUARD_RESUMED");
            }
            ApplyLogoAssets();
            UpdateStatusUi();
            if (!isPaused) CheckAndRestoreAll("resume", true, null);
        }

        private void OnRedetectClick(object sender, EventArgs e)
        {
            currentMonitors = DiscoverMonitors();
            EnsureRulesForMonitors(currentMonitors);
            RebuildMonitorCards();
            SaveSettings();
            UpdateStatusUi();
            WriteLog("MONITORS_REDETECTED: " + BuildMonitorLogSummary(currentMonitors));
        }

        private void OnRefreshClick(object sender, EventArgs e)
        {
            RefreshMonitorCardsData();
            UpdateStatusUi();
        }

        private void OnOpenFolderClick(object sender, EventArgs e)
        {
            try { Process.Start("explorer.exe", "\"" + baseDir.TrimEnd('\\') + "\""); } catch { }
        }

        private void OnClearLogClick(object sender, EventArgs e)
        {
            try
            {
                File.WriteAllText(logFile, "", new UTF8Encoding(false));
                txtLog.Clear();
                WriteLog("LOG_CLEARED");
            }
            catch { }
        }

        private void OnExitClick(object sender, EventArgs e)
        {
            allowExit = true;
            WriteLog("GUARD_EXITED");
            CleanupResources();
            Close();
            Application.Exit();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!allowExit && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
                return;
            }
            CleanupResources();
            base.OnFormClosing(e);
        }

        private void CleanupResources()
        {
            if (isCleanedUp) return;
            isCleanedUp = true;
            stopListener = true;

            try { SystemEvents.DisplaySettingsChanged -= new EventHandler(OnDisplaySettingsChanged); } catch { }
            try { SystemEvents.SessionSwitch -= new SessionSwitchEventHandler(OnSessionSwitch); } catch { }

            if (debounceTimer != null) { debounceTimer.Stop(); debounceTimer.Dispose(); debounceTimer = null; }
            if (pollTimer != null) { pollTimer.Stop(); pollTimer.Dispose(); pollTimer = null; }
            if (notifyIcon != null) { notifyIcon.Visible = false; notifyIcon.Dispose(); notifyIcon = null; }
            if (toolTip != null) { toolTip.Dispose(); toolTip = null; }

            for (int i = 0; i < logoTiles.Length; i++)
            {
                if (logoTiles[i] != null && logoTiles[i].PreviewBitmap != null)
                {
                    logoTiles[i].PreviewBitmap.Dispose();
                    logoTiles[i].PreviewBitmap = null;
                }
            }
            if (currentPreviewBitmap != null) { currentPreviewBitmap.Dispose(); currentPreviewBitmap = null; }
            if (currentIcon != null) { currentIcon.Dispose(); currentIcon = null; }
            if (currentIconHandle != IntPtr.Zero) { DestroyIcon(currentIconHandle); currentIconHandle = IntPtr.Zero; }
        }
    }
}
