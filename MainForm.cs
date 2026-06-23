using WanNengPaste.Models;
using WanNengPaste.Native;
using WanNengPaste.Services;

namespace WanNengPaste;

public partial class MainForm : Form
{
    private readonly ConfigService _configService;
    private readonly HistoryService _historyService;
    private readonly ClipboardService _clipboardService;
    private readonly GlobalHotkeyService _hotkeyService;
    private readonly KeyboardSimulator _simulator;
    private AppConfig _config;

    private CancellationTokenSource? _typingCts;
    private volatile bool _isTyping = false;

    private string? _capturingHotkeyTarget = null;

    private TextBox _textBox = null!;
    private TrackBar _speedTrackBar = null!;
    private NumericUpDown _speedNumeric = null!;
    private Label _speedLabel = null!;
    private Label _statusLabel = null!;
    private Button _stopButton = null!;
    private Label _startHotkeyLabel = null!;
    private Button _startHotkeyButton = null!;
    private Label _stopHotkeyLabel = null!;
    private Button _stopHotkeyButton = null!;
    private ListBox _historyListBox = null!;
    private Button _clearHistoryButton = null!;

    public MainForm(ConfigService configService, HistoryService historyService, AppConfig config)
    {
        _configService = configService;
        _historyService = historyService;
        _config = config;
        _clipboardService = new ClipboardService();
        _hotkeyService = new GlobalHotkeyService();
        _simulator = new KeyboardSimulator();

        InitializeComponent();
    }

    #region UI

    private void InitializeComponent()
    {
        this.Text = "万能粘贴";
        this.Size = new Size(_config.WindowWidth, _config.WindowHeight);
        this.MinimumSize = new Size(420, 480);

        if (_config.WindowX >= 0 && _config.WindowY >= 0)
            this.Location = new Point(_config.WindowX, _config.WindowY);
        else
            this.StartPosition = FormStartPosition.CenterScreen;

        this.FormClosed += MainForm_FormClosed;
        this.Resize += MainForm_Resize;
        this.Load += MainForm_Load;
        this.KeyDown += MainForm_KeyDown;
        this.KeyPreview = true;

        var mainPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(12),
            ColumnCount = 2,
            RowCount = 7
        };
        mainPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        mainPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        mainPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        mainPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        mainPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        mainPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        mainPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        mainPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        mainPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

        // Row 0
        var inputLabel = new Label
        {
            Text = "待粘贴内容 (实时同步剪贴板, 可手动编辑)",
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 4)
        };
        mainPanel.Controls.Add(inputLabel, 0, 0);
        mainPanel.SetColumnSpan(inputLabel, 2);

        // Row 1
        _textBox = new TextBox
        {
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft YaHei UI", 10.5f),
            Margin = new Padding(0, 0, 0, 8)
        };
        mainPanel.Controls.Add(_textBox, 0, 1);
        mainPanel.SetColumnSpan(_textBox, 2);

        // Row 2: speed
        var speedPanel = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 0, 0, 8) };
        speedPanel.Controls.Add(new Label { Text = "打字速度:", AutoSize = true, Margin = new Padding(0, 5, 0, 0) });

        _speedTrackBar = new TrackBar { Minimum = 10, Maximum = 500, Value = _config.TypingDelayMs, TickFrequency = 50, Width = 200 };
        _speedTrackBar.ValueChanged += SpeedTrackBar_ValueChanged;
        speedPanel.Controls.Add(_speedTrackBar);

        _speedNumeric = new NumericUpDown { Minimum = 10, Maximum = 500, Value = _config.TypingDelayMs, Width = 58, Margin = new Padding(4, 3, 0, 0) };
        _speedNumeric.ValueChanged += SpeedNumeric_ValueChanged;
        speedPanel.Controls.Add(_speedNumeric);

        _speedLabel = new Label { Text = FormatSpeedText(_config.TypingDelayMs), AutoSize = true, Margin = new Padding(4, 5, 0, 0) };
        speedPanel.Controls.Add(_speedLabel);
        speedPanel.Controls.Add(new Label { Text = "ms", AutoSize = true, Margin = new Padding(2, 5, 0, 0) });

        _statusLabel = new Label
        {
            Text = "空闲",
            AutoSize = true,
            ForeColor = Color.Gray,
            Font = new Font("Microsoft YaHei UI", 9f),
            Margin = new Padding(12, 5, 0, 0)
        };
        speedPanel.Controls.Add(_statusLabel);

        _stopButton = new Button
        {
            Text = "停止",
            Size = new Size(68, 25),
            Margin = new Padding(8, 3, 0, 0),
            BackColor = Color.IndianRed,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold)
        };
        _stopButton.FlatAppearance.BorderSize = 0;
        _stopButton.Click += (s, e) => StopTyping();
        speedPanel.Controls.Add(_stopButton);

        mainPanel.Controls.Add(speedPanel, 0, 2);
        mainPanel.SetColumnSpan(speedPanel, 2);

        // Row 3: start hotkey
        var startPanel = BuildHotkeyRow("启动快捷键:", ref _startHotkeyLabel, ref _startHotkeyButton, "start");
        mainPanel.Controls.Add(startPanel, 0, 3);
        mainPanel.SetColumnSpan(startPanel, 2);

        // Row 4: stop hotkey
        var stopPanel = BuildHotkeyRow("停止快捷键:", ref _stopHotkeyLabel, ref _stopHotkeyButton, "stop");
        mainPanel.Controls.Add(stopPanel, 0, 4);
        mainPanel.SetColumnSpan(stopPanel, 2);

        // Row 5: history label
        var historyLabel = new Label
        {
            Text = "粘贴历史 (仅保留最近 5 条, 双击回填)",
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 4)
        };
        mainPanel.Controls.Add(historyLabel, 0, 5);
        mainPanel.SetColumnSpan(historyLabel, 2);

        // Row 6: history list + clear
        _historyListBox = new ListBox
        {
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft YaHei UI", 9.5f),
            Margin = new Padding(0)
        };
        _historyListBox.DoubleClick += HistoryListBox_DoubleClick;
        mainPanel.Controls.Add(_historyListBox, 0, 6);

        _clearHistoryButton = new Button
        {
            Text = "清空历史",
            Size = new Size(80, 28),
            Margin = new Padding(8, 0, 0, 0),
            Anchor = AnchorStyles.Top
        };
        _clearHistoryButton.Click += ClearHistoryButton_Click;
        mainPanel.Controls.Add(_clearHistoryButton, 1, 6);

        this.Controls.Add(mainPanel);
    }

    private FlowLayoutPanel BuildHotkeyRow(string title, ref Label valueLabel, ref Button btn, string target)
    {
        var panel = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 0, 0, 6) };
        panel.Controls.Add(new Label { Text = title, AutoSize = true, Margin = new Padding(0, 6, 0, 0) });

        var hotkeyText = target == "start" ? _config.StartHotkey : _config.StopHotkey;
        valueLabel = new Label
        {
            Text = hotkeyText,
            AutoSize = true,
            ForeColor = Color.DarkBlue,
            Font = new Font("Microsoft YaHei UI", 10f, FontStyle.Bold),
            Margin = new Padding(2, 6, 0, 0)
        };
        panel.Controls.Add(valueLabel);

        btn = new Button { Text = "修改", Size = new Size(60, 26), Margin = new Padding(6, 3, 0, 0) };
        btn.Tag = target;
        btn.Click += HotkeyButton_Click;
        panel.Controls.Add(btn);

        return panel;
    }

    #endregion

    #region Form events

    private void MainForm_Load(object? sender, EventArgs e)
    {
        _hotkeyService.Initialize(this.Handle);

        var okStart = _hotkeyService.RegisterStart(_config.StartHotkey);
        if (!okStart)
        {
            _startHotkeyLabel.ForeColor = Color.Red;
            _startHotkeyLabel.Text = $"{_config.StartHotkey} (失败)";
        }

        var okStop = _hotkeyService.RegisterStop(_config.StopHotkey);
        if (!okStop)
        {
            _stopHotkeyLabel.ForeColor = Color.Red;
            _stopHotkeyLabel.Text = $"{_config.StopHotkey} (失败)";
        }

        if (!okStart || !okStop)
        {
            var failed = new List<string>();
            if (!okStart) failed.Add($"启动: {_config.StartHotkey}");
            if (!okStop) failed.Add($"停止: {_config.StopHotkey}");
            MessageBox.Show($"以下快捷键注册失败:\n{string.Join("\n", failed)}\n请在界面中修改。",
                "热键注册失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        _clipboardService.ClipboardChanged += OnClipboardChanged;
        _clipboardService.Start();

        try { _textBox.Text = Clipboard.GetText() ?? string.Empty; } catch { }

        RefreshHistoryList();
    }

    private void MainForm_FormClosed(object? sender, FormClosedEventArgs e)
    {
        _typingCts?.Cancel();
        _hotkeyService.UnregisterAll();
        _clipboardService.Stop();
        _clipboardService.Dispose();
    }

    private void MainForm_Resize(object? sender, EventArgs e)
    {
        if (!this.IsHandleCreated) return;
        _config.WindowX = this.Location.X;
        _config.WindowY = this.Location.Y;
        _config.WindowWidth = this.Size.Width;
        _config.WindowHeight = this.Size.Height;
        _configService.Save(_config);
    }

    private void MainForm_KeyDown(object? sender, KeyEventArgs e)
    {
        if (_capturingHotkeyTarget == null) return;

        e.SuppressKeyPress = true;

        if (e.Control || e.Alt || e.Shift)
        {
            var parts = new List<string>();
            if (e.Control) parts.Add("Ctrl");
            if (e.Alt) parts.Add("Alt");
            if (e.Shift) parts.Add("Shift");

            var keyCode = e.KeyCode;
            if (keyCode != Keys.ControlKey && keyCode != Keys.Menu && keyCode != Keys.ShiftKey)
            {
                parts.Add(GetKeyDisplayName(keyCode));
                var newHotkey = string.Join("+", parts);

                bool ok = _capturingHotkeyTarget == "start"
                    ? _hotkeyService.RegisterStart(newHotkey)
                    : _hotkeyService.RegisterStop(newHotkey);

                if (ok)
                {
                    if (_capturingHotkeyTarget == "start")
                    {
                        _config.StartHotkey = newHotkey;
                        _startHotkeyLabel.Text = newHotkey;
                        _startHotkeyLabel.ForeColor = Color.DarkBlue;
                    }
                    else
                    {
                        _config.StopHotkey = newHotkey;
                        _stopHotkeyLabel.Text = newHotkey;
                        _stopHotkeyLabel.ForeColor = Color.DarkBlue;
                    }
                    _configService.Save(_config);
                }
                else
                {
                    if (_capturingHotkeyTarget == "start")
                        _hotkeyService.RegisterStart(_config.StartHotkey);
                    else
                        _hotkeyService.RegisterStop(_config.StopHotkey);

                    MessageBox.Show($"快捷键 \"{newHotkey}\" 注册失败。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }

                ExitCaptureMode();
            }
        }
    }

    #endregion

    #region Clipboard

    private void OnClipboardChanged(string text)
    {
        if (this.InvokeRequired)
        {
            this.Invoke(() => OnClipboardChanged(text));
            return;
        }
        _textBox.Text = text;
    }

    #endregion

    #region Hotkey

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == Win32.WM_HOTKEY)
        {
            int id = m.WParam.ToInt32();
            if (id == Win32.HOTKEY_ID_START)
            {
                FlashStatus("启动");
                StartTyping();
                return;
            }
            if (id == Win32.HOTKEY_ID_STOP)
            {
                FlashStatus("停止");
                StopTyping();
                return;
            }
        }
        base.WndProc(ref m);
    }

    private void FlashStatus(string label)
    {
        _statusLabel.Text = $"[{label} 热键触发]";
        _statusLabel.ForeColor = Color.DarkGreen;
        Task.Delay(600).ContinueWith(_ =>
        {
            try { this.BeginInvoke(() => UpdateStatus()); } catch { }
        });
    }

    private void StartTyping()
    {
        if (_isTyping) return;

        var text = _textBox.Text;
        if (string.IsNullOrEmpty(text)) return;

        _clipboardService.Stop();
        _textBox.ReadOnly = true;
        _isTyping = true;
        UpdateStatus();
        _typingCts = new CancellationTokenSource();
        var delayMs = _speedTrackBar.Value;
        var token = _typingCts.Token;

        Task.Run(async () =>
        {
            await Task.Delay(100);

            try
            {
                if (token.IsCancellationRequested) return;
                await _simulator.TypeTextAsync(text, delayMs, token);
            }
            catch (TaskCanceledException) { }
            finally
            {
                _isTyping = false;
                this.BeginInvoke(() =>
                {
                    _clipboardService.Start();
                    _textBox.ReadOnly = false;
                    UpdateStatus();
                    if (!token.IsCancellationRequested)
                    {
                        _historyService.Add(text);
                        RefreshHistoryList();
                    }

                });
            }
        }, token);
    }

    private void StopTyping()
    {
        if (_isTyping)
        {
            _typingCts?.Cancel();
            _clipboardService.Start();
            _textBox.ReadOnly = false;
        }
    }

    private void UpdateStatus()
    {
        if (_isTyping)
        {
            _statusLabel.Text = "正在输入... (按停止键中断)";
            _statusLabel.ForeColor = Color.DodgerBlue;
        }
        else
        {
            _statusLabel.Text = "空闲";
            _statusLabel.ForeColor = Color.Gray;
        }
    }

    #endregion

    #region UI events

    private bool _syncingSpeed = false;

    private void SpeedTrackBar_ValueChanged(object? sender, EventArgs e)
    {
        if (_syncingSpeed) return;
        _syncingSpeed = true;
        _speedNumeric.Value = _speedTrackBar.Value;
        _speedLabel.Text = FormatSpeedText(_speedTrackBar.Value);
        _config.TypingDelayMs = _speedTrackBar.Value;
        _configService.Save(_config);
        _syncingSpeed = false;
    }

    private void SpeedNumeric_ValueChanged(object? sender, EventArgs e)
    {
        if (_syncingSpeed) return;
        _syncingSpeed = true;
        _speedTrackBar.Value = (int)_speedNumeric.Value;
        _speedLabel.Text = FormatSpeedText((int)_speedNumeric.Value);
        _config.TypingDelayMs = (int)_speedNumeric.Value;
        _configService.Save(_config);
        _syncingSpeed = false;
    }

    private void HotkeyButton_Click(object? sender, EventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not string target) return;

        if (_capturingHotkeyTarget == null)
        {
            if (target == "start")
                _hotkeyService.UnregisterStart();
            else
                _hotkeyService.UnregisterStop();

            _capturingHotkeyTarget = target;
            btn.Text = "请按键...";
            btn.BackColor = Color.LightCoral;

            if (target == "start")
            {
                _startHotkeyLabel.Text = "按下新的组合键...";
                _startHotkeyLabel.ForeColor = Color.Gray;
            }
            else
            {
                _stopHotkeyLabel.Text = "按下新的组合键...";
                _stopHotkeyLabel.ForeColor = Color.Gray;
            }
            this.Focus();
        }
        else if (_capturingHotkeyTarget == target)
        {
            ExitCaptureMode();
        }
    }

    private void HistoryListBox_DoubleClick(object? sender, EventArgs e)
    {
        if (_historyListBox.SelectedItem is HistoryEntry entry)
            _textBox.Text = entry.Text;
    }

    private void ClearHistoryButton_Click(object? sender, EventArgs e)
    {
        var result = MessageBox.Show("确定要清空所有粘贴历史吗?", "确认", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (result == DialogResult.Yes)
        {
            _historyService.Clear();
            RefreshHistoryList();
        }
    }

    #endregion

    #region Helpers

    private void ExitCaptureMode()
    {
        _capturingHotkeyTarget = null;
        _startHotkeyButton.Text = "修改";
        _startHotkeyButton.BackColor = SystemColors.Control;
        _stopHotkeyButton.Text = "修改";
        _stopHotkeyButton.BackColor = SystemColors.Control;
        _startHotkeyLabel.Text = _config.StartHotkey;
        _startHotkeyLabel.ForeColor = Color.DarkBlue;
        _stopHotkeyLabel.Text = _config.StopHotkey;
        _stopHotkeyLabel.ForeColor = Color.DarkBlue;
    }

    private void RefreshHistoryList()
    {
        _historyListBox.BeginUpdate();
        _historyListBox.Items.Clear();
        foreach (var entry in _historyService.Entries)
            _historyListBox.Items.Add(entry);
        _historyListBox.DisplayMember = "Preview";
        _historyListBox.EndUpdate();
    }

    private static string FormatSpeedText(int ms) =>
        ms <= 20 ? $"极快 ({ms}ms)" :
        ms <= 80 ? $"快速 ({ms}ms)" :
        ms <= 200 ? $"适中 ({ms}ms)" :
        $"慢速 ({ms}ms)";

    private static string GetKeyDisplayName(Keys key) => key switch
    {
        >= Keys.D0 and <= Keys.D9 => ((char)('0' + (key - Keys.D0))).ToString(),
        >= Keys.A and <= Keys.Z => key.ToString(),
        Keys.Space => "Space",
        Keys.Tab => "Tab",
        Keys.Enter => "Enter",
        Keys.Back => "Back",
        Keys.Escape => "Esc",
        Keys.Delete => "Delete",
        Keys.Insert => "Insert",
        Keys.Home => "Home",
        Keys.End => "End",
        Keys.PageUp => "PageUp",
        Keys.PageDown => "PageDown",
        Keys.Up => "Up",
        Keys.Down => "Down",
        Keys.Left => "Left",
        Keys.Right => "Right",
        >= Keys.F1 and <= Keys.F12 => key.ToString(),
        _ => key.ToString()
    };

    #endregion
}