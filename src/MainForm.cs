using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Text;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using System.Windows.Forms;

namespace MoysBrowser;

public enum TabKind { Start, Settings, Web }

public class TabInfo
{
    public WebView2 View = null!;
    public TabKind Kind = TabKind.Web;
    public string Url = "";
    public string Title = "Новая вкладка";
    public bool Loading;
}

public partial class MainForm : Form
{
    private readonly AppSettings _settings = AppSettings.Load();
    private CoreWebView2Environment? _env;
    private readonly List<TabInfo> _tabs = new();
    private TabInfo? _active;
    private readonly string _userData;

    // UI
    private Panel _top = null!;
    private Panel _titleBar = null!;
    private TextBox _address = null!;

    private Label _perf = null!;
    private Button _gameBtn = null!;
    private Button _boostBtn = null!;
    private FlowLayoutPanel _tabStrip = null!;
    private Panel _topLine = null!;
    private Panel _sidebar = null!;
    private Panel _flyout = null!;
    private FlowLayoutPanel _flyoutList = null!;
    private Label _flyoutTitle = null!;
    private Panel _browser = null!;
    private Button _rightFab = null!;
    private Panel _actionMenu = null!;
    private Button _bottomFab = null!;
    private Label _fpsLabel = null!;
    private Label _toast = null!;
    private System.Windows.Forms.Timer _perfTimer = null!;
    private Button _minBtn = null!;
    private Button _maxBtn = null!;
    private Button _closeBtn = null!;
    private Panel _hint = null!;
    private Label _hintTitle = null!;
    private Label _hintDesc = null!;
    private Button _newTabBtn = null!;
    private Button _settingsBtn = null!;

    private int _latestFps;
    private string _flyoutSection = "";

    public MainForm()
    {
        _userData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MoysBrowser", "WebView2");
        Text = "MoysBrowser — Game Browser";
        Size = new Size(1280, 820);
        MinimumSize = new Size(720, 480);
        StartPosition = FormStartPosition.Manual; // позиционируем сами (монитор курсора / сохранённые координаты)
        BackColor = ColorFromHex(_settings.BackgroundColor);
        Font = new Font("Segoe UI", 10);
        DoubleBuffered = true;
        try { Icon = new Icon(GetType().Assembly.GetManifestResourceStream("MoysBrowser.app.ico")!); } catch { }
        FormBorderStyle = FormBorderStyle.None;
        InitUI();
        LoadBounds();
        FormClosing += (s, e) => SaveBounds();
        ApplyAccent();
        _ = Boot();
    }

    #region UI build
    private void InitUI()
    {
        // Порядок добавления КРИТИЧЕН: WinForms докирует от ПОСЛЕДНЕГО контрола к ПЕРВОМУ.
        // TitleBar → Top → TopLine → TabStrip → Sidebar → Flyout → Browser(Fill)
        _browser = new Panel { Dock = DockStyle.Fill, BackColor = ColorFromHex("#000") };

        _titleBar = new Panel { Dock = DockStyle.Top, Height = 30, BackColor = ColorFromHex("#0a0a0c") };
        var tbTitle = new Label { Text = "MoysBrowser", ForeColor = ColorFromHex("#cfcfd6"), Font = new Font("Segoe UI", 11, FontStyle.Bold), AutoSize = true, Left = 12, Top = 6 };
        _titleBar.Controls.Add(tbTitle);
        _minBtn = IconBtn("\u2013", 44, 26); _minBtn.Dock = DockStyle.Right; _minBtn.Click += (s, e) => WindowState = FormWindowState.Minimized;
        _maxBtn = IconBtn("\u25A1", 44, 26); _maxBtn.Dock = DockStyle.Right; _maxBtn.Click += (s, e) => ToggleMaximize();
        _closeBtn = IconBtn("\u2715", 44, 26); _closeBtn.Dock = DockStyle.Right; _closeBtn.Click += (s, e) => Close();
        _titleBar.Controls.Add(_minBtn); _titleBar.Controls.Add(_maxBtn); _titleBar.Controls.Add(_closeBtn);
        EnableDrag(_titleBar);
        _titleBar.DoubleClick += (s, e) => ToggleMaximize();

        // Тулбар — простой Panel без TableLayoutPanel
        _top = new Panel { Dock = DockStyle.Top, Height = 44, BackColor = ColorFromHex("#121216"), Padding = new Padding(4) };
        int bw = 36, bh = 34;

        var menu = IconBtn("\u2630", bw, bh); menu.Location = new Point(4, 5); menu.Click += (s, e) => ToggleSidebar();
        var back = IconBtn("\u25C0", bw, bh); back.Location = new Point(44, 5); back.Click += (s, e) => _active?.View.GoBack();
        var forward = IconBtn("\u25B6", bw, bh); forward.Location = new Point(84, 5); forward.Click += (s, e) => _active?.View.GoForward();
        var home = IconBtn("\u2302", bw, bh); home.Location = new Point(124, 5); home.Click += (s, e) => GoHome();
        var reload = IconBtn("\u21BB", bw, bh); reload.Location = new Point(164, 5); reload.Click += (s, e) => _active?.View.Reload();

        _address = new TextBox { BorderStyle = BorderStyle.None, BackColor = ColorFromHex("#0e0e12"), ForeColor = ColorFromHex("#ffffff"), Font = new Font("Segoe UI", 11f) };
        _address.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { NavigateAddress(_address.Text); e.SuppressKeyPress = true; } };
        var addrWrap = new Panel { BackColor = ColorFromHex("#0e0e12"), Location = new Point(208, 5) };
        addrWrap.Padding = new Padding(8, 0, 8, 0);
        _address.Dock = DockStyle.Fill; addrWrap.Controls.Add(_address);

        _perf = new Label { ForeColor = ColorFromHex("#00ff88"), Font = new Font("Segoe UI", 9, FontStyle.Bold), Text = "CPU —  RAM —", TextAlign = ContentAlignment.MiddleRight, AutoSize = false, Width = 130, Height = bh };
        _perf.Anchor = AnchorStyles.Top | AnchorStyles.Right;

        _gameBtn = Btn("GAME", 84, bh, "#1a1a20"); _gameBtn.Click += (s, e) => ToggleGameMode();
        _gameBtn.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _boostBtn = Btn("RAM", 70, bh, "#1a1a20"); _boostBtn.Click += (s, e) => RamBoost();
        _boostBtn.Anchor = AnchorStyles.Top | AnchorStyles.Right;

        _newTabBtn = IconBtn("+", bw, bh); _newTabBtn.Click += (s, e) => _ = CreateTab("", TabKind.Start, true);
        _newTabBtn.Anchor = AnchorStyles.Top | AnchorStyles.Right;

        _settingsBtn = IconBtn("\u2699", bw, bh); _settingsBtn.Click += (s, e) => OpenSettings();
        _settingsBtn.Anchor = AnchorStyles.Top | AnchorStyles.Right;

        _top.Controls.AddRange(new Control[] { menu, back, forward, home, reload, addrWrap, _newTabBtn, _gameBtn, _boostBtn, _settingsBtn, _perf });
        EnableDrag(_top);

        _topLine = new Panel { Dock = DockStyle.Top, Height = 2, BackColor = ColorFromHex("#00ff88") };

        _tabStrip = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 34, BackColor = ColorFromHex("#0d0d10"), AutoSize = false, FlowDirection = FlowDirection.LeftToRight, WrapContents = false };
        _tabStrip.MouseDown += DragMove;
        _tabStrip.DoubleClick += (s, e) => ToggleMaximize();
        var tabPrev = IconBtn("\u25C0", 30, 32, "#16161c"); tabPrev.Click += (s, e) => SwitchTab(-1);
        var tabNext = IconBtn("\u25B6", 30, 32, "#16161c"); tabNext.Click += (s, e) => SwitchTab(1);
        _tabStrip.Controls.Add(tabPrev); _tabStrip.Controls.Add(tabNext);

        _sidebar = new Panel { Dock = DockStyle.Left, Width = 56, BackColor = ColorFromHex("#0e0e12") };
        BuildSidebar();

        _flyout = new Panel { Dock = DockStyle.Left, Width = 300, BackColor = ColorFromHex("#121216"), Visible = false, BorderStyle = BorderStyle.FixedSingle };
        _flyoutTitle = new Label { Dock = DockStyle.Top, Height = 40, ForeColor = ColorFromHex("#e8e8ee"), Font = new Font("Segoe UI", 13, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(12, 0, 0, 0) };
        var closeFly = IconBtn("\u2715"); closeFly.Dock = DockStyle.Top; closeFly.Click += (s, e) => _flyout.Visible = false;
        _flyoutList = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, WrapContents = false, FlowDirection = FlowDirection.TopDown, Padding = new Padding(10) };
        _flyout.Controls.AddRange(new Control[] { _flyoutTitle, closeFly, _flyoutList });

        _fpsLabel = new Label { AutoSize = true, BackColor = Color.FromArgb(180, 0, 0, 0), ForeColor = ColorFromHex("#19c37d"), Font = new Font("Consolas", 11, FontStyle.Bold), Text = "FPS —", Visible = false, Padding = new Padding(6, 2, 6, 2) };
        _fpsLabel.Anchor = AnchorStyles.Top | AnchorStyles.Right;

        _rightFab = MakeRound(IconBtn("\u2699", 44, 44, "#19c37d")); _rightFab.Anchor = AnchorStyles.Right | AnchorStyles.Top; _rightFab.Click += (s, e) => _actionMenu.Visible = !_actionMenu.Visible;
        _actionMenu = new Panel { Width = 150, BackColor = ColorFromHex("#16161c"), Visible = false, BorderStyle = BorderStyle.FixedSingle };
        _actionMenu.Anchor = AnchorStyles.Right | AnchorStyles.Top;
        BuildActionMenu();

        _bottomFab = MakeRound(Btn("\uD83C\uDFAE", 48, 48, "#1a1a20")); _bottomFab.Anchor = AnchorStyles.Bottom | AnchorStyles.Right; _bottomFab.Click += (s, e) => ToggleGameMode();

        _toast = new Label { AutoSize = true, BackColor = Color.FromArgb(230, 20, 20, 26), ForeColor = ColorFromHex("#e8e8ee"), Font = new Font("Segoe UI", 11), Visible = false, Padding = new Padding(12, 8, 12, 8) };
        _toast.Anchor = AnchorStyles.Bottom;

        _hint = new Panel { Width = 220, Height = 56, BackColor = ColorFromHex("#16161c"), BorderStyle = BorderStyle.FixedSingle, Visible = false };
        _hintTitle = new Label { Left = 10, Top = 7, Width = 200, ForeColor = ColorFromHex("#19c37d"), Font = new Font("Segoe UI", 11, FontStyle.Bold), Text = "" };
        _hintDesc = new Label { Left = 10, Top = 27, Width = 200, ForeColor = ColorFromHex("#b8b8c0"), Font = new Font("Segoe UI", 9), Text = "" };
        _hint.Controls.AddRange(new Control[] { _hintTitle, _hintDesc });

        // Порядок AddRange: WinForms докирует от последнего к первому.
        // Browser(Fill) первый в списке = docks последний. TitleBar последний = docks первый.
        Controls.AddRange(new Control[] {
            _browser, _flyout, _sidebar, _tabStrip, _topLine, _top, _titleBar,
            _fpsLabel, _rightFab, _actionMenu, _bottomFab, _toast, _hint
        });

        Resize += LayoutTop;
        LayoutTop(null, null);
    }

    private void BuildActionMenu()
    {
        var items = new (string, Action)[]
        {
            ("📸 Скриншот", () => Snapshot()),
            ("🔝 Наверх", () => ScrollTop()),
            ("🔇 Мут", () => MuteAll()),
            ("\uD83E\uDDF9 RAM Boost", () => RamBoost()),
            ("📊 FPS", () => { _settings.ShowFps = !_settings.ShowFps; _settings.Save(); ApplyFps(); Toast("FPS оверлей: " + (_settings.ShowFps ? "вкл" : "выкл")); }),
            ("🏠 Домой", () => GoHome()),
        };
        foreach (var (label, act) in items)
        {
            var b = new Button { Text = label, Width = 142, Height = 34, FlatStyle = FlatStyle.Flat, BackColor = ColorFromHex("#1d1d24"), ForeColor = ColorFromHex("#e8e8ee"), TextAlign = ContentAlignment.MiddleLeft };
            b.FlatAppearance.BorderSize = 0; b.Click += (s, e) => { act(); _actionMenu.Visible = false; };
            _actionMenu.Controls.Add(b);
        }
        _actionMenu.Height = items.Length * 34 + 4;
    }

    private void BuildSidebar()
    {
        var items = new (string, string, string, Action)[]
        {
            ("\u2302", "Главная", "Домой и стартовая страница", () => GoHome()),
            ("\uD83D\uDD16", "Закладки", "Сохранённые сайты", () => OpenFlyout("bookmarks")),
            ("\u23F7", "История", "История посещений", () => OpenFlyout("history")),
            ("\u2B07", "Загрузки", "Список загрузок", () => OpenFlyout("downloads")),
            ("\u2B50", "Сайты", "Редактировать быстрые сайты", () => OpenFlyout("sites")),
            ("\u2699", "Настройки", "Поисковик, тема, Game Mode", () => OpenSettings()),
        };
        int y = 6;
        foreach (var (icon, title, desc, act) in items)
        {
            var b = new Button { Text = icon, Width = 44, Height = 44, Top = y, Left = 6, FlatStyle = FlatStyle.Flat, BackColor = ColorFromHex("#16161c"), ForeColor = ColorFromHex("#cfcfd6"), Font = new Font("Segoe UI", 14) };
            b.FlatAppearance.BorderSize = 0;
            b.Click += (s, e) => act();
            b.MouseEnter += (s, e) => ShowHint(title, desc, b.Top);
            b.MouseLeave += (s, e) => HideHint();
            _sidebar.Controls.Add(b);
            y += 50;
        }
    }

    private void ShowHint(string title, string desc, int top)
    {
        _hintTitle.Text = title;
        _hintDesc.Text = desc;
        _hint.Left = _sidebar.Visible ? _sidebar.Width : 0;
        _hint.Top = top;
        _hint.Visible = true;
        _hint.BringToFront();
    }
    private void HideHint() => _hint.Visible = false;
    #endregion

    #region Layout
    private void LayoutTop(object? s, EventArgs? e)
    {
        int topH = _titleBar.Height + _top.Height;
        int r = ClientSize.Width - 8;
        _perf.Left = r - _perf.Width; _perf.Top = 5;
        _settingsBtn.Left = r - _perf.Width - 4 - 36; _settingsBtn.Top = 5;
        _boostBtn.Left = _settingsBtn.Left - 4 - _boostBtn.Width; _boostBtn.Top = 5;
        _gameBtn.Left = _boostBtn.Left - 4 - _gameBtn.Width; _gameBtn.Top = 5;
        _newTabBtn.Left = _gameBtn.Left - 4 - 36; _newTabBtn.Top = 5;
        int addrRight = _newTabBtn.Left - 4;
        var addrWrap = _address.Parent!;
        addrWrap.Width = Math.Max(100, addrRight - addrWrap.Left);
        _rightFab.Top = topH + 16; _rightFab.Left = Width - 60;
        _actionMenu.Top = topH + 16 + 48; _actionMenu.Left = Width - 166;
        _bottomFab.Left = Width - 64; _bottomFab.Top = Height - 70;
        _fpsLabel.Left = Width - _fpsLabel.Width - 14; _fpsLabel.Top = topH + 16;
        _toast.Left = (Width - _toast.Width) / 2; _toast.Top = Height - 70;
    }

    [System.Runtime.InteropServices.DllImport("user32")]
    private static extern int ReleaseCapture();
    [System.Runtime.InteropServices.DllImport("user32")]
    private static extern int SendMessage(IntPtr h, int m, int w, int l);
    private void DragMove(object? s, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            ReleaseCapture();
            SendMessage(Handle, 0xA1, 0x2, 0);
        }
    }

    private void ToggleMaximize() =>
        WindowState = (WindowState == FormWindowState.Maximized) ? FormWindowState.Normal : FormWindowState.Maximized;

    // Перетаскивание окна за верхние полосы (шапку).
    // Важно: обработчик вешается на сами панели, т.к. WM_NCHITTEST перехватывается дочерними
    // контролами и до WndProc формы не доходит. Кнопки/поле ввода — дочерние контролы, у них
    // своего MouseDown нет, поэтому drag не сработает при клике по ним (можно спокойно печатать).
    private void EnableDrag(Control c) => c.MouseDown += DragMove;

    // Запуск на том мониторе, где курсор, либо в сохранённых координатах
    private void LoadBounds()
    {
        if (_settings.WindowLeft >= 0 && _settings.WindowWidth > 0)
        {
            Left = _settings.WindowLeft; Top = _settings.WindowTop;
            Width = _settings.WindowWidth; Height = _settings.WindowHeight;
        }
        else
        {
            var wa = Screen.FromPoint(Cursor.Position).WorkingArea;
            Left = wa.Left + Math.Max(0, (wa.Width - Width) / 2);
            Top = wa.Top + Math.Max(0, (wa.Height - Height) / 2);
        }
        if (_settings.WindowMax) WindowState = FormWindowState.Maximized;
    }
    private void SaveBounds()
    {
        if (WindowState == FormWindowState.Maximized) _settings.WindowMax = true;
        else { _settings.WindowMax = false; _settings.WindowLeft = Left; _settings.WindowTop = Top; _settings.WindowWidth = Width; _settings.WindowHeight = Height; }
        _settings.Save();
    }
    #endregion

    #region Boot / tabs
    private async Task Boot()
    {
        string args = "--disable-background-networking --disable-features=Translate,MediaRouter,BackForwardCache --disable-extensions --aggressive-cache-discard --disable-background-timer-throttling --autoplay-policy=no-user-gesture-required";
        if (_settings.EcoMode) args += " --disable-gpu --disable-software-rasterizer";
        _env = await CoreWebView2Environment.CreateAsync(null, _userData, new CoreWebView2EnvironmentOptions(args));
        await CreateTab("", TabKind.Start, true);
        _perfTimer = new System.Windows.Forms.Timer { Interval = 1000 };
        _perfTimer.Tick += PerfTick; _perfTimer.Start();
    }

    private async Task<TabInfo> CreateTab(string url, TabKind kind, bool activate)
    {
        var wv = new WebView2 { Dock = DockStyle.Fill };
        var tab = new TabInfo { View = wv, Kind = kind, Url = url, Title = kind == TabKind.Start ? "Minecrasoft" : "Новая вкладка" };
        wv.Tag = tab;
        wv.Visible = false;
        wv.CoreWebView2InitializationCompleted += (s, e) =>
        {
            if (!e.IsSuccess) { tab.Title = "Ошибка WebView2"; return; }
            Configure(wv);
            switch (tab.Kind)
            {
                case TabKind.Start: wv.CoreWebView2.NavigateToString(StartHtml()); break;
                case TabKind.Settings: wv.CoreWebView2.NavigateToString(SettingsHtml()); break;
                default: if (!string.IsNullOrEmpty(tab.Url)) wv.CoreWebView2.Navigate(tab.Url); break;
            }
        };
        _browser.Controls.Add(wv);
        _tabs.Add(tab);
        if (activate) Activate(tab);
        await wv.EnsureCoreWebView2Async(_env);
        RenderTabStrip();
        return tab;
    }

    private void Configure(WebView2 wv)
    {
        var c = wv.CoreWebView2;
        var tab = (TabInfo)wv.Tag;
        c.Settings.AreDefaultContextMenusEnabled = true;
        c.Settings.IsStatusBarEnabled = false;
        c.Settings.IsGeneralAutofillEnabled = false;
        c.Settings.AreHostObjectsAllowed = false;
        c.WebMessageReceived += (s, e) => OnMessage(wv, e.TryGetWebMessageAsString());
        c.SourceChanged += (s, e) => { if (IsActive(wv) && tab.Kind != TabKind.Start) _address.Text = c.Source ?? ""; };
        c.NavigationCompleted += (s, e) =>
        {
            var tab = (TabInfo)wv.Tag;
            tab.Url = c.Source ?? "";
            tab.Title = c.DocumentTitle;
            RenderTabStrip();
        };
        c.NewWindowRequested += (s, e) =>
        {
            e.Handled = true;
            if (!string.IsNullOrEmpty(e.Uri)) _ = CreateTab(e.Uri, TabKind.Web, true);
        };
        c.DownloadStarting += (s, e) =>
        {
            try
            {
                var name = Path.GetFileName(e.ResultFilePath);
                var dir = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) + "\\Downloads";
                Directory.CreateDirectory(dir);
                e.ResultFilePath = Path.Combine(dir, name);
                e.Handled = true;
                var dl = new DownloadInfo { FileName = name, Url = e.DownloadOperation?.Uri ?? "", When = DateTime.Now };
                _settings.Downloads.Insert(0, dl);
                _settings.Save();
                Toast("Загрузка начата: " + name);
                if (_flyoutSection == "downloads") OpenFlyout("downloads");
            }
            catch { }
        };
        // FPS sampler injected into every page
        _ = c.AddScriptToExecuteOnDocumentCreatedAsync(
            "window.__fpsOn=false;(function(){var c=0,l=performance.now();function f(t){c++;if(t-l>=1000){var fps=Math.round(c*1000/(t-l));c=0;l=t;if(window.__fpsOn&&window.chrome&&window.chrome.webview){window.chrome.webview.postMessage(JSON.stringify({a:'fps',v:fps}));}}requestAnimationFrame(f);}requestAnimationFrame(f);})();");
        // game overlay state
        if (_settings.GameMode) _ = c.ExecuteScriptAsync("var ov=document.getElementById('gameOverlay');if(ov)ov.style.display='flex';");
        // dark mode for all sites
        if (_settings.DarkModeAllSites) _ = c.AddScriptToExecuteOnDocumentCreatedAsync("document.documentElement.style.cssText+='color-scheme:dark!important;filter:brightness(0.85) contrast(1.1) saturate(0.9);'");
        // adblock filter (checked at runtime)
        c.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All);
        c.WebResourceRequested += (s, e) =>
        {
            if (_settings.AdBlock && AdBlock.IsBlocked(e.Request.Uri))
            {
                e.Response = c.Environment.CreateWebResourceResponse(null, 403, "Blocked", "");
            }
        };
    }

    private void Activate(TabInfo tab)
    {
        _active = tab;
        foreach (var t in _tabs) t.View.Visible = (t == tab);
        if (tab.Kind == TabKind.Start) _address.Text = "";
        else _address.Text = tab.View.CoreWebView2?.Source ?? tab.Url;
        SetFpsOn(tab, _settings.ShowFps);
        RenderTabStrip();
    }

    // Переключение на соседнюю вкладку по стрелкам ◀ ▶
    private void SwitchTab(int dir)
    {
        if (_tabs.Count == 0) return;
        int i = _tabs.IndexOf(_active);
        if (i < 0) i = 0;
        int n = (_tabs.Count + i + dir) % _tabs.Count;
        Activate(_tabs[n]);
    }

    private void RenderTabStrip()
    {
        _tabStrip.Controls.Clear();
        var tabPrev = IconBtn("\u25C0", 30, 32, "#16161c"); tabPrev.Click += (s, e) => SwitchTab(-1);
        var tabNext = IconBtn("\u25B6", 30, 32, "#16161c"); tabNext.Click += (s, e) => SwitchTab(1);
        _tabStrip.Controls.Add(tabPrev); _tabStrip.Controls.Add(tabNext);
        foreach (var t in _tabs)
        {
            bool active = t == _active;
            var tab = new Panel { Width = 180, Height = 30, BackColor = active ? ColorFromHex("#1d1d24") : ColorFromHex("#101014"), Margin = new Padding(2, 2, 2, 2) };
            if (active) tab.BackColor = ColorFromHex(_settings.Accent);
            var icon = new Label { Left = 6, Top = 8, Width = 16, Text = t.Kind == TabKind.Settings ? "\u2699" : t.Kind == TabKind.Start ? "\u2302" : "\uD83C\uDF10", ForeColor = active ? ColorFromHex("#0a0a0c") : ColorFromHex("#888"), Font = new Font("Segoe UI", 10) };
            var title = new Label { Left = 24, Top = 7, Width = 130, Text = (t.Title.Length > 16 ? t.Title[..16] + "..." : t.Title), ForeColor = active ? ColorFromHex("#0a0a0c") : ColorFromHex("#dcdce2"), AutoEllipsis = true, Font = new Font("Segoe UI", 9, active ? FontStyle.Bold : FontStyle.Regular) };
            title.Click += (s, e) => Activate(t);
            var close = new Label { Text = "\u2715", Left = 158, Top = 7, Width = 18, ForeColor = active ? ColorFromHex("#0a0a0c") : ColorFromHex("#666"), Cursor = Cursors.Hand, Font = new Font("Segoe UI", 8) };
            close.Click += (s, e) =>
            {
                if (_tabs.Count <= 1) { if (t.Kind != TabKind.Start) _ = CreateTab("", TabKind.Start, true); else return; }
                _browser.Controls.Remove(t.View); t.View.Dispose(); _tabs.Remove(t);
                if (_active == t) Activate(_tabs[^1]);
                RenderTabStrip();
            };
            tab.Controls.AddRange(new Control[] { icon, title, close });
            _tabStrip.Controls.Add(tab);
        }
    }
    #endregion

    #region Navigation
    private void NavigateAddress(string text)
    {
        if (_active == null) return;
        text = text.Trim();
        if (string.IsNullOrEmpty(text)) return;
        if (text.Equals("settings://", StringComparison.OrdinalIgnoreCase)) { OpenSettings(); return; }
        if (IsLikelyUrl(text)) Navigate(_active, NormalizeUrl(text));
        else
        {
            var eng = SearchEngines.Get(_settings.SearchEngine);
            Navigate(_active, eng.BuildQuery(text));
        }
    }

    private void Navigate(TabInfo tab, string url)
    {
        if (url == "settings://") { OpenSettings(); return; }
        if (tab.Kind == TabKind.Start || tab.Kind == TabKind.Settings)
        {
            tab.Kind = TabKind.Web; tab.Url = url;
            tab.View.CoreWebView2?.Navigate(url);
        }
        else { tab.Url = url; tab.View.CoreWebView2?.Navigate(url); }
        if (tab == _active) _address.Text = url;
    }

    private void GoHome()
    {
        if (_settings.HomePage == "start" || string.IsNullOrWhiteSpace(_settings.HomePage))
            _ = CreateTab("", TabKind.Start, true);
        else
            NavigateAddress(_settings.HomePage);
    }

    private static bool IsLikelyUrl(string s) =>
        s.Contains('.') && !s.Contains(' ') && (s.StartsWith("http", StringComparison.OrdinalIgnoreCase) || s.StartsWith("file", StringComparison.OrdinalIgnoreCase) || s.IndexOf('.') > 0);

    private static string NormalizeUrl(string s)
    {
        if (s.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || s.StartsWith("https://", StringComparison.OrdinalIgnoreCase) || s.StartsWith("file:", StringComparison.OrdinalIgnoreCase)) return s;
        return "https://" + s;
    }
    #endregion

    #region Messages
    private void OnMessage(WebView2 wv, string? msg)
    {
        if (msg == null) return;
        using var doc = System.Text.Json.JsonDocument.Parse(msg);
        if (!doc.RootElement.TryGetProperty("a", out var aEl)) return;
        var a = aEl.GetString();
        var tab = (TabInfo)wv.Tag;
        string? Str(string k) => doc.RootElement.TryGetProperty(k, out var v) ? v.GetString() : null;
        object Val(string k)
        {
            if (doc.RootElement.TryGetProperty(k, out var v))
                return v.ValueKind == System.Text.Json.JsonValueKind.True ? true :
                       v.ValueKind == System.Text.Json.JsonValueKind.False ? false : (object)v.GetString()!;
            return "";
        }
        switch (a)
        {
            case "getEngines":
                Post(wv, new { a = "engines", list = SearchEngines.All.Select(e => e.Name).ToArray(), current = _settings.SearchEngine });
                break;
            case "getAccent":
                Post(wv, new { a = "accent", color = _settings.Accent });
                break;
            case "getCustomSites":
                Post(wv, new { a = "customSites", sites = _settings.CustomSites.Select(s => new { s.Title, s.Url, s.Icon }).ToList() });
                break;
            case "getSettings":
                Post(wv, new { a = "settings", s = _settings, engines = SearchEngines.All.Select(e => e.Name).ToArray() });
                break;
            case "search":
                {
                    var q = Str("q") ?? "";
                    var eng = SearchEngines.Get(_settings.SearchEngine);
                    Navigate(tab, eng.BuildQuery(q));
                }
                break;
            case "goto":
                {
                    var u = Str("url") ?? "";
                    if (u == "settings://") OpenSettings();
                    else Navigate(tab, u);
                }
                break;
            case "engine":
                { var n = Str("name"); if (n != null) { _settings.SearchEngine = n; _settings.Save(); SyncEngineCombo(); } }
                break;
            case "fps":
                if (doc.RootElement.TryGetProperty("v", out var ve)) { _latestFps = ve.GetInt32(); if (_settings.ShowFps) _fpsLabel.Text = "FPS " + _latestFps; }
                break;
            case "update":
                { var k = Str("key"); if (k != null) ApplySetting(k, Val("value")); }
                break;
            case "action":
                { var n = Str("name"); if (n != null) DoAction(n); }
                break;
        }
    }

    private void ApplySetting(string key, object value)
    {
        bool b = value is bool ? (bool)value : value.ToString() == "True";
        switch (key)
        {
            case "SearchEngine": _settings.SearchEngine = value.ToString()!; SyncEngineCombo(); Toast("Поисковик: " + _settings.SearchEngine); break;
            case "Accent": _settings.Accent = value.ToString()!; ApplyAccent(); Toast("Акцентный цвет обновлён"); break;
            case "GameMode": _settings.GameMode = b; UpdateGameUI(); if (b) { Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.AboveNormal; Toast("Game Mode ВКЛ"); } else { Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.Normal; Toast("Game Mode ВЫКЛ"); } break;
            case "EcoMode": _settings.EcoMode = b; Toast("Eco Mode применится после перезапуска"); break;
            case "AdBlock": _settings.AdBlock = b; Toast(b ? "Блокировщик рекламы ВКЛ" : "Блокировщик рекламы ВЫКЛ"); break;
            case "ShowFps": _settings.ShowFps = b; ApplyFps(); Toast(b ? "FPS оверлей ВКЛ" : "FPS оверлей ВЫКЛ"); break;
            case "VpnDemo": _settings.VpnDemo = b; Toast(b ? "VPN (демо) ВКЛ" : "VPN (демо) ВЫКЛ"); break;
            case "HomePage": _settings.HomePage = value.ToString()!; Toast("Домашняя страница: " + _settings.HomePage); break;
            case "RunOnStartup": _settings.RunOnStartup = b; ApplyAutostart(b); break;
            case "BackgroundColor": _settings.BackgroundColor = value.ToString()!; BackColor = ColorFromHex(_settings.BackgroundColor); Toast("Фон обновлён"); break;
            case "DarkModeAllSites": _settings.DarkModeAllSites = b; Toast(b ? "Тёмный режим для всех сайтов ВКЛ" : "Тёмный режим для всех сайтов ВЫКЛ"); break;
        }
        _settings.Save();
    }

    private void DoAction(string name)
    {
        switch (name)
        {
            case "clearHistory": _settings.History.Clear(); _settings.Save(); Toast("История очищена"); if (_flyoutSection == "history") OpenFlyout("history"); break;
            case "clearCache": try { _ = _active?.View.CoreWebView2?.CallDevToolsProtocolMethodAsync("Network.clearBrowserCache", "{}"); } catch { } Toast("Кэш очищен"); break;
            case "saveClose": _settings.Save(); Toast("Настройки сохранены"); if (_active != null && _active.Kind == TabKind.Settings) { _browser.Controls.Remove(_active.View); _active.View.Dispose(); _tabs.Remove(_active); if (_tabs.Count > 0) Activate(_tabs[^1]); RenderTabStrip(); } break;
            case "close": if (_active != null && _active.Kind == TabKind.Settings) { _browser.Controls.Remove(_active.View); _active.View.Dispose(); _tabs.Remove(_active); if (_tabs.Count > 0) Activate(_tabs[^1]); RenderTabStrip(); } break;
        }
    }
    #endregion

    #region Sidebar / flyout / settings
    private void ToggleSidebar() => _sidebar.Visible = !_sidebar.Visible;

    private void OpenFlyout(string section)
    {
        _flyoutSection = section;
        _flyoutList.Controls.Clear();
        _flyoutTitle.Text = section switch { "bookmarks" => "\uD83D\uDD16 Закладки", "history" => "\u23F7 История", "downloads" => "\u2B07 Загрузки", "sites" => "\u2B50 Быстрые сайты", _ => "" };
        if (section == "bookmarks")
        {
            if (_settings.Bookmarks.Count == 0) AddFlyoutInfo("Закладок пока нет.");
            foreach (var b in _settings.Bookmarks)
            {
                var row = FlyoutRow(b.Title, b.Url, () => { _active!.View.CoreWebView2?.Navigate(b.Url); _flyout.Visible = false; });
                var del = new Button { Text = "\u2715", Left = 250, Top = 10, Width = 22, Height = 22, FlatStyle = FlatStyle.Flat, BackColor = ColorFromHex("#2a1a1a"), ForeColor = ColorFromHex("#ff4444") };
                del.FlatAppearance.BorderSize = 0; del.Click += (s, e2) => { _settings.Bookmarks.Remove(b); _settings.Save(); OpenFlyout("bookmarks"); Toast("Закладка удалена"); };
                row.Controls.Add(del);
                _flyoutList.Controls.Add(row);
            }
            var add = new Button { Text = "\uFF0B Добавить текущую", Width = 260, Height = 30, FlatStyle = FlatStyle.Flat, BackColor = ColorFromHex("#1d1d24"), ForeColor = ColorFromHex("#e8e8ee") };
            add.FlatAppearance.BorderSize = 0; add.Click += (s, e) => { if (_active != null && !string.IsNullOrEmpty(_active.Url)) { _settings.Bookmarks.Add(new Bookmark { Title = _active.Title, Url = _active.Url }); _settings.Save(); OpenFlyout("bookmarks"); Toast("Закладка добавлена"); } };
            _flyoutList.Controls.Add(add);
        }
        else if (section == "history")
        {
            if (_settings.History.Count == 0) AddFlyoutInfo("История пуста.");
            foreach (var h in _settings.History.Take(100))
            {
                var row = FlyoutRow(h.Title + "  \u00B7  " + h.When.ToString("g"), h.Url, () => { _active!.View.CoreWebView2?.Navigate(h.Url); _flyout.Visible = false; });
                _flyoutList.Controls.Add(row);
            }
        }
        else if (section == "downloads")
        {
            if (_settings.Downloads.Count == 0) AddFlyoutInfo("Загрузок пока нет.");
            foreach (var dl in _settings.Downloads.Take(50))
            {
                var sizeStr = dl.Size > 0 ? $" / {dl.Size / 1024} KB" : "";
                var status = dl.Completed ? "\u2705" : "\u23F3";
                var row = FlyoutRow(status + " " + dl.FileName, dl.Url + sizeStr, () => { try { Process.Start(new ProcessStartInfo { FileName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) + "\\Downloads", dl.FileName), UseShellExecute = true }); } catch { } });
                var del = new Button { Text = "\u2715", Left = 250, Top = 10, Width = 22, Height = 22, FlatStyle = FlatStyle.Flat, BackColor = ColorFromHex("#2a1a1a"), ForeColor = ColorFromHex("#ff4444") };
                del.FlatAppearance.BorderSize = 0; del.Click += (s, e2) => { _settings.Downloads.Remove(dl); _settings.Save(); OpenFlyout("downloads"); };
                row.Controls.Add(del);
                _flyoutList.Controls.Add(row);
            }
        }
        else if (section == "sites")
        {
            if (_settings.CustomSites.Count == 0) AddFlyoutInfo("Пока нет своих сайтов. Добавьте ниже.");
            foreach (var site in _settings.CustomSites)
            {
                var row = FlyoutRow(site.Title, site.Url, () => { _active!.View.CoreWebView2?.Navigate(site.Url); _flyout.Visible = false; });
                var del = new Button { Text = "\u2715", Left = 250, Top = 10, Width = 22, Height = 22, FlatStyle = FlatStyle.Flat, BackColor = ColorFromHex("#2a1a1a"), ForeColor = ColorFromHex("#ff4444") };
                del.FlatAppearance.BorderSize = 0; del.Click += (s, e2) => { _settings.CustomSites.Remove(site); _settings.Save(); OpenFlyout("sites"); Toast("Сайт удалён"); };
                row.Controls.Add(del);
                _flyoutList.Controls.Add(row);
            }
            var addBtn = new Button { Text = "\uFF0B Добавить текущий сайт", Width = 260, Height = 30, FlatStyle = FlatStyle.Flat, BackColor = ColorFromHex("#1d1d24"), ForeColor = ColorFromHex("#e8e8ee") };
            addBtn.FlatAppearance.BorderSize = 0; addBtn.Click += (s, e) => { if (_active != null && !string.IsNullOrEmpty(_active.Url)) { _settings.CustomSites.Add(new CustomSite { Title = _active.Title, Url = _active.Url }); _settings.Save(); OpenFlyout("sites"); SendSitesToStartPages(); Toast("Сайт добавлен на стартовую"); } };
            _flyoutList.Controls.Add(addBtn);
        }
        _flyout.Visible = true;
    }

    private void OpenSettings() => _ = CreateTab("settings://", TabKind.Settings, true);

    private Panel FlyoutRow(string title, string sub, Action onClick)
    {
        var p = new Panel { Width = 276, Height = 46, BackColor = ColorFromHex("#191920"), Margin = new Padding(0, 0, 0, 6), Cursor = Cursors.Hand };
        var t = new Label { Left = 10, Top = 6, Width = 256, Text = title, ForeColor = ColorFromHex("#e8e8ee") };
        var s = new Label { Left = 10, Top = 24, Width = 256, Text = sub, ForeColor = ColorFromHex("#888"), Font = new Font("Segoe UI", 8) };
        p.Controls.AddRange(new Control[] { t, s });
        p.Click += (s2, e2) => onClick();
        return p;
    }

    private void AddFlyoutInfo(string text)
    {
        var l = new Label { Text = text, ForeColor = ColorFromHex("#888"), Width = 270, Margin = new Padding(0, 0, 0, 6) };
        _flyoutList.Controls.Add(l);
    }
    #endregion

    #region Gaming / perf
    private void ToggleGameMode()
    {
        _settings.GameMode = !_settings.GameMode;
        _settings.Save();
        UpdateGameUI();
        if (_settings.GameMode)
        {
            Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.AboveNormal;
            foreach (var t in _tabs)
                if (t.View.CoreWebView2 != null)
                    Post(t.View, new { a = "gameOverlay", on = true });
            Toast("Game Mode ВКЛ — приоритет повышен, оверлеи активны");
        }
        else
        {
            Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.Normal;
            foreach (var t in _tabs)
                if (t.View.CoreWebView2 != null)
                    Post(t.View, new { a = "gameOverlay", on = false });
            Toast("Game Mode ВЫКЛ");
        }
    }

    private void UpdateGameUI()
    {
        _gameBtn.BackColor = _settings.GameMode ? ColorFromHex(_settings.Accent) : ColorFromHex("#1a1a20");
        _gameBtn.ForeColor = _settings.GameMode ? ColorFromHex("#06120c") : ColorFromHex("#e8e8ee");
        _bottomFab.BackColor = _settings.GameMode ? ColorFromHex(_settings.Accent) : ColorFromHex("#1a1a20");
        if (_settings.GameMode) Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.AboveNormal;
        else Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.Normal;
    }

    private void ApplyFps()
    {
        _fpsLabel.Visible = _settings.ShowFps;
        if (_active != null) SetFpsOn(_active, _settings.ShowFps);
    }

    private void SetFpsOn(TabInfo tab, bool on) => Post(tab.View, new { a = "fpsOn", v = on });

    private void RamBoost()
    {
        long before = Perf.RamMB();
        Perf.Boost();
        foreach (var t in _tabs)
            if (t.View.CoreWebView2 != null)
                try { t.View.CoreWebView2.PostWebMessageAsString("{}"); } catch { }
        Toast($"RAM: {before} MB \u2192 очищено");
        LayoutTop(null, null);
    }

    private void SendSitesToStartPages()
    {
        var sites = _settings.CustomSites.Select(s => new { s.Title, s.Url, s.Icon }).ToList();
        foreach (var t in _tabs)
            if (t.Kind == TabKind.Start && t.View.CoreWebView2 != null)
                Post(t.View, new { a = "customSites", sites = sites });
    }

    private void PerfTick(object? s, EventArgs? e)
    {
        double cpu = Perf.CpuPercent();
        long ram = Perf.RamMB();
        Perf.TabCount = _tabs.Count;
        _perf.Text = $"CPU {cpu:0}%  RAM {ram} MB  Вкл {_tabs.Count}";
        // push to start pages
        foreach (var t in _tabs)
            if (t.Kind == TabKind.Start && t.View.CoreWebView2 != null)
                Post(t.View, new { a = "perf", cpu = Math.Round(cpu), ram = ram, tabs = _tabs.Count });
        if (_settings.ShowFps) _fpsLabel.Text = "FPS " + _latestFps;
        UpdateHistoryIfWeb();
        LayoutTop(null, null);
    }

    private DateTime _lastHist = DateTime.MinValue;
    private void UpdateHistoryIfWeb()
    {
        if (_active == null || _active.Kind != TabKind.Web) return;
        if ((DateTime.Now - _lastHist).TotalSeconds < 5) return;
        _lastHist = DateTime.Now;
        var url = _active.View.CoreWebView2?.Source;
        if (string.IsNullOrEmpty(url)) return;
        if (_settings.History.Any(h => h.Url == url)) return;
        _settings.History.Insert(0, new HistoryItem { Title = _active.Title, Url = url, When = DateTime.Now });
        if (_settings.History.Count > 500) _settings.History.RemoveAt(_settings.History.Count - 1);
        _settings.Save();
    }
    #endregion

    #region Misc actions
    private void Snapshot()
    {
        if (_active?.View.CoreWebView2 == null) return;
        var dir = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) + "\\Pictures\\MoysBrowser";
        Directory.CreateDirectory(dir);
        var file = Path.Combine(dir, "shot_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png");
        _ = _active.View.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,
            new FileStream(file, FileMode.Create));
        Toast("Скриншот: " + Path.GetFileName(file));
    }

    private void ScrollTop()
    {
        _active?.View.CoreWebView2?.ExecuteScriptAsync("window.scrollTo({top:0,behavior:'smooth'})");
    }

    private void MuteAll()
    {
        // toggle mute via process-level; WebView2 has no simple global mute, emulate with media pause
        _active?.View.CoreWebView2?.ExecuteScriptAsync("document.querySelectorAll('video,audio').forEach(function(m){m.muted=!m.muted;});");
        Toast("Медиа переключено");
    }

    private void SyncEngineCombo()
    {
        // Выбор поисковика теперь только в Настройках; здесь синхронизировать нечего.
    }

    private void ApplyAccent()
    {
        var c = ColorFromHex(_settings.Accent);
        _rightFab.BackColor = c;
        _rightFab.ForeColor = ColorFromHex("#06120c");
        _topLine.BackColor = c;
        _perf.ForeColor = c;
        _gameBtn.FlatAppearance.MouseOverBackColor = Color.FromArgb(40, c);
        _boostBtn.FlatAppearance.MouseOverBackColor = Color.FromArgb(40, c);
        UpdateGameUI();
        foreach (var t in _tabs)
            if (t.View.CoreWebView2 != null)
                Post(t.View, new { a = "accent", color = _settings.Accent });
    }

    private void ApplyAutostart(bool on)
    {
        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true);
            if (key == null) return;
            if (on) key.SetValue("MoysBrowser", '"' + Application.ExecutablePath + '"');
            else key.DeleteValue("MoysBrowser", false);
            Toast(on ? "Автозапуск Windows включён" : "Автозапуск Windows выключен");
        }
        catch (Exception ex) { Toast("Автозапуск: " + ex.Message); }
    }

    private Label _toastLabel => _toast;
    private System.Windows.Forms.Timer? _toastTimer;
    private void Toast(string text)
    {
        _toast.Text = text;
        _toast.Visible = true;
        LayoutTop(null, null);
        _toastTimer?.Stop();
        _toastTimer = new System.Windows.Forms.Timer { Interval = 2200 };
        _toastTimer.Tick += (s, e) => { _toast.Visible = false; _toastTimer.Stop(); };
        _toastTimer.Start();
    }
    #endregion

    #region Helpers
    private bool IsActive(WebView2 wv) => _active != null && _active.View == wv;
    private void Post(WebView2 wv, object obj) => wv.CoreWebView2?.PostWebMessageAsString(System.Text.Json.JsonSerializer.Serialize(obj));
    private static Button Btn(string text, int w, int h, string bg)
    {
        var b = new Button { Text = text, Width = w, Height = h, FlatStyle = FlatStyle.Flat, BackColor = ColorFromHex(bg), ForeColor = ColorFromHex("#e8e8ee") };
        b.FlatAppearance.BorderSize = 0;
        return b;
    }
    private static Button IconBtn(string text, int w = 38, int h = 34, string bg = "#1a1a20")
    {
        var b = new Button
        {
            Text = text, Width = w, Height = h,
            FlatStyle = FlatStyle.Flat,
            BackColor = ColorFromHex(bg),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 13f, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleCenter,
        };
        b.FlatAppearance.BorderSize = 0;
        b.MouseEnter += (s, e) => b.BackColor = ColorFromHex("#2a2a32");
        b.MouseLeave += (s, e) => b.BackColor = ColorFromHex(bg);
        b.MouseDown += (s, e) => b.BackColor = ColorFromHex("#33333c");
        return b;
    }
    private static T MakeRound<T>(T b) where T : Control
    {
        using var gp = new GraphicsPath();
        gp.AddEllipse(0, 0, b.Width, b.Height);
        b.Region = new Region(gp);
        return b;
    }
    private static Color ColorFromHex(string hex)
    {
        hex = hex.TrimStart('#');
        if (hex.Length == 6) return Color.FromArgb(255, Convert.ToInt32(hex[..2], 16), Convert.ToInt32(hex.Substring(2, 2), 16), Convert.ToInt32(hex.Substring(4, 2), 16));
        return Color.Black;
    }

    private string StartHtml()
    {
        var html = ReadAsset("start.html");
        return html.Replace("__ACCENT__", _settings.Accent);
    }
    private string SettingsHtml()
    {
        var html = ReadAsset("settings.html");
        return html.Replace("__ACCENT__", _settings.Accent);
    }
    private static string ReadAsset(string name)
    {
        var asm = Assembly.GetExecutingAssembly();
        using var s = asm.GetManifestResourceStream("MoysBrowser.assets." + name);
        if (s == null) return "<html><body style='background:#000;color:#fff'>asset not found: " + name + "</body></html>";
        using var r = new StreamReader(s);
        return r.ReadToEnd();
    }
    #endregion
}
