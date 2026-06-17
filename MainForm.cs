using MidasTransfer.Models;
using MidasTransfer.Services;

namespace MidasTransfer;

public sealed class MainForm : Form
{
    private static readonly Color BrandPink = ColorTranslator.FromHtml("#ED017F");
    private static readonly Color BrandDarkPink = ColorTranslator.FromHtml("#C40170");
    private static readonly Color BrandOffWhite = ColorTranslator.FromHtml("#F2F3EF");
    private static readonly Color BrandDark = ColorTranslator.FromHtml("#333333");

    private readonly SettingsStore _settingsStore = new();
    private readonly FileLogger _logger = new();
    private readonly SftpTransferService _transferService;
    private readonly System.Windows.Forms.Timer _scheduleTimer = new() { Interval = 30_000 };
    private AppSettings _settings;
    private DateTime _lastScheduledRun = DateTime.MinValue;

    private readonly TextBox _folder = new();
    private readonly TextBox _host = new();
    private readonly NumericUpDown _port = new() { Minimum = 1, Maximum = 65535, Value = 22 };
    private readonly TextBox _username = new();
    private readonly TextBox _password = new() { UseSystemPasswordChar = true };
    private readonly TextBox _remoteFolder = new() { Text = "/" };
    private readonly DateTimePicker _time = new() { Format = DateTimePickerFormat.Time, ShowUpDown = true };
    private readonly NumericUpDown _retention = new() { Minimum = 1, Maximum = 3650, Value = 30 };
    private readonly CheckBox _enabled = new() { Text = "Enable nightly automatic transfer", Checked = true, AutoSize = true };
    private readonly Label _status = new() { AutoSize = false, Height = 54 };
    private readonly Button _save = new() { Text = "Save Settings" };
    private readonly Button _sendNow = new() { Text = "Send XML Files Now" };
    private readonly Button _browse = new() { Text = "Browse" };
    private readonly Button _openLog = new() { Text = "Open Log" };

    public MainForm()
    {
        _transferService = new SftpTransferService(_logger);
        _settings = _settingsStore.Load();
        BuildUi();
        LoadSettingsIntoUi();
        _scheduleTimer.Tick += async (_, _) => await RunScheduleIfDueAsync();
        _scheduleTimer.Start();
    }

    private void BuildUi()
    {
        Text = "Midas XML SFTP Transfer";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(820, 650);
        BackColor = BrandOffWhite;
        ForeColor = BrandDark;
        Font = new Font("Segoe UI", 10F);

        var header = new Panel { Dock = DockStyle.Top, Height = 96, BackColor = BrandPink };
        header.Controls.Add(new Label { Text = "Midas XML SFTP Transfer", ForeColor = Color.White, Font = new Font("Segoe UI Semibold", 22F), AutoSize = true, Location = new Point(28, 18) });
        header.Controls.Add(new Label { Text = "Professional nightly and manual file delivery", ForeColor = Color.White, Font = new Font("Segoe UI", 10F), AutoSize = true, Location = new Point(31, 59) });
        Controls.Add(header);

        var panel = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(28), ColumnCount = 3, RowCount = 12, BackColor = BrandOffWhite };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
        Controls.Add(panel);

        AddRow(panel, 0, "XML Folder", _folder, _browse);
        AddRow(panel, 1, "IP / Hostname", _host, null);
        AddRow(panel, 2, "Port", _port, null);
        AddRow(panel, 3, "Username", _username, null);
        AddRow(panel, 4, "Password", _password, null);
        AddRow(panel, 5, "Remote Folder", _remoteFolder, null);
        AddRow(panel, 6, "Nightly Time", _time, null);
        AddRow(panel, 7, "Save Retention Days", _retention, null);
        panel.Controls.Add(_enabled, 1, 8);
        panel.SetColumnSpan(_enabled, 2);

        var buttonBar = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight };
        foreach (var button in new[] { _sendNow, _save, _openLog }) StyleButton(button);
        buttonBar.Controls.AddRange(new Control[] { _sendNow, _save, _openLog });
        panel.Controls.Add(buttonBar, 1, 9);
        panel.SetColumnSpan(buttonBar, 2);

        _status.Text = "Ready. Configure SFTP details, select the XML folder, then save settings or send manually.";
        _status.ForeColor = BrandDark;
        _status.Padding = new Padding(0, 12, 0, 0);
        panel.Controls.Add(_status, 1, 10);
        panel.SetColumnSpan(_status, 2);

        _browse.Click += (_, _) => BrowseForFolder();
        _save.Click += (_, _) => SaveSettingsFromUi();
        _sendNow.Click += async (_, _) => await SendNowAsync();
        _openLog.Click += (_, _) => OpenLog();
    }

    private static void AddRow(TableLayoutPanel panel, int row, string label, Control input, Control? action)
    {
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        panel.Controls.Add(new Label { Text = label, Anchor = AnchorStyles.Left, AutoSize = true }, 0, row);
        input.Dock = DockStyle.Fill;
        panel.Controls.Add(input, 1, row);
        if (action != null) panel.Controls.Add(action, 2, row);
    }

    private static void StyleButton(Button button)
    {
        button.AutoSize = true;
        button.Height = 40;
        button.Margin = new Padding(0, 8, 12, 8);
        button.Padding = new Padding(14, 6, 14, 6);
        button.BackColor = BrandDarkPink;
        button.ForeColor = Color.White;
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 0;
    }

    private void LoadSettingsIntoUi()
    {
        _folder.Text = _settings.SourceFolder;
        _host.Text = _settings.Host;
        _port.Value = _settings.Port;
        _username.Text = _settings.Username;
        _password.Text = PasswordProtector.Unprotect(_settings.ProtectedPassword);
        _remoteFolder.Text = _settings.RemoteFolder;
        _time.Value = DateTime.Today.Add(_settings.ScheduledTime);
        _retention.Value = _settings.SaveRetentionDays;
        _enabled.Checked = _settings.EnableNightlyTransfer;
    }

    private void SaveSettingsFromUi()
    {
        _settings = ReadSettingsFromUi();
        Directory.CreateDirectory(_settings.SourceFolder);
        Directory.CreateDirectory(Path.Combine(_settings.SourceFolder, "Save"));
        _settingsStore.Save(_settings);
        _logger.Info(_settings.SourceFolder, "Settings saved.");
        _status.Text = $"Settings saved. Next nightly transfer is scheduled for {_settings.ScheduledTime:hh\\:mm}.";
    }

    private AppSettings ReadSettingsFromUi() => new()
    {
        SourceFolder = string.IsNullOrWhiteSpace(_folder.Text) ? @"C:\HighwayData" : _folder.Text.Trim(),
        Host = _host.Text.Trim(),
        Port = (int)_port.Value,
        Username = _username.Text.Trim(),
        ProtectedPassword = PasswordProtector.Protect(_password.Text),
        RemoteFolder = string.IsNullOrWhiteSpace(_remoteFolder.Text) ? "/" : _remoteFolder.Text.Trim(),
        ScheduledTime = _time.Value.TimeOfDay,
        SaveRetentionDays = (int)_retention.Value,
        EnableNightlyTransfer = _enabled.Checked
    };

    private void BrowseForFolder()
    {
        using var dialog = new FolderBrowserDialog { InitialDirectory = _folder.Text, Description = "Select the folder containing XML files" };
        if (dialog.ShowDialog(this) == DialogResult.OK) _folder.Text = dialog.SelectedPath;
    }

    private async Task SendNowAsync()
    {
        SaveSettingsFromUi();
        await TransferAsync("Manual transfer");
    }

    private async Task RunScheduleIfDueAsync()
    {
        if (!_enabled.Checked) return;
        var now = DateTime.Now;
        var scheduled = now.Date.Add(_time.Value.TimeOfDay);
        if (now >= scheduled && _lastScheduledRun.Date != now.Date)
        {
            SaveSettingsFromUi();
            _lastScheduledRun = now;
            await TransferAsync("Scheduled nightly transfer");
        }
    }

    private async Task TransferAsync(string reason)
    {
        SetBusy(true, $"{reason} started...");
        try
        {
            var result = await _transferService.TransferXmlFilesAsync(_settings, _password.Text);
            _status.Text = result.Message;
        }
        catch (Exception ex)
        {
            _logger.Error(_settings.SourceFolder, $"{reason} failed.", ex);
            _status.Text = $"Transfer failed: {ex.Message}";
        }
        finally
        {
            SetBusy(false, _status.Text);
        }
    }

    private void SetBusy(bool busy, string status)
    {
        _status.Text = status;
        _sendNow.Enabled = _save.Enabled = _browse.Enabled = _openLog.Enabled = !busy;
        Cursor = busy ? Cursors.WaitCursor : Cursors.Default;
    }

    private void OpenLog()
    {
        SaveSettingsFromUi();
        var log = _logger.LogPath(_settings.SourceFolder);
        if (!File.Exists(log)) File.WriteAllText(log, string.Empty);
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(log) { UseShellExecute = true });
    }
}
