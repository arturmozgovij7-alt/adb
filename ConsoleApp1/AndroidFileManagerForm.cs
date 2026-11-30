using System.Windows.Forms;

internal sealed class AndroidFileManagerForm : Form
{
    private readonly ComboBox _devices = new();
    private readonly TextBox _path = new();
    private readonly ListView _files = new();
    private readonly ListView _apps = new();
    private readonly TextBox _appSearch = new();
    private readonly List<InstalledApp> _installedApps = [];
    private readonly Label _status = new();
    private static readonly System.Drawing.Color ThemeBackground = System.Drawing.Color.FromArgb(15, 23, 42);
    private static readonly System.Drawing.Color ThemeSurface = System.Drawing.Color.FromArgb(30, 41, 59);
    private static readonly System.Drawing.Color ThemeInput = System.Drawing.Color.FromArgb(17, 24, 39);
    private static readonly System.Drawing.Color ThemeAccent = System.Drawing.Color.FromArgb(37, 99, 235);
    private static readonly System.Drawing.Color ThemeText = System.Drawing.Color.FromArgb(241, 245, 249);
    private static readonly System.Drawing.Color ThemeMuted = System.Drawing.Color.FromArgb(148, 163, 184);
    private string? _selectedSerial;
    private string _currentDirectory = "/sdcard/Download";
    private bool _loadingDevices;

    public AndroidFileManagerForm()
    {
        Text = "Файловий менеджер Android";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new System.Drawing.Size(820, 540);
        Size = new System.Drawing.Size(1080, 740);
        BackColor = ThemeBackground;
        ForeColor = ThemeText;
        Font = new System.Drawing.Font("Segoe UI", 9F);

        TableLayoutPanel layout = new()
        {
            Dock = DockStyle.Fill,
            BackColor = ThemeBackground,
            Padding = new Padding(18),
            RowCount = 5,
            ColumnCount = 1
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 66));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 84));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));

        TableLayoutPanel navigation = new()
        {
            Dock = DockStyle.Fill,
            RowCount = 2,
            ColumnCount = 1
        };
        navigation.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        navigation.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

        FlowLayoutPanel deviceRow = new() { Dock = DockStyle.Fill, WrapContents = false };
        deviceRow.Controls.Add(new Label { Text = "Телефон:", AutoSize = true, Padding = new Padding(0, 7, 0, 0) });
        _devices.DropDownStyle = ComboBoxStyle.DropDownList;
        _devices.Width = 240;
        _devices.SelectedIndexChanged += async (_, _) =>
        {
            if (!_loadingDevices && _devices.SelectedItem is DeviceChoice choice)
            {
                _selectedSerial = choice.Serial;
                if (_files.Visible)
                    await RefreshDirectoryAsync(_currentDirectory);
                else
                    await RefreshAppsAsync();
            }
        };
        deviceRow.Controls.Add(_devices);
        Button refreshDevices = new() { Text = "Оновити телефони", AutoSize = true };
        refreshDevices.Click += async (_, _) => await RefreshDevicesAsync();
        deviceRow.Controls.Add(refreshDevices);
        navigation.Controls.Add(deviceRow, 0, 0);

        FlowLayoutPanel pathRow = new() { Dock = DockStyle.Fill, WrapContents = false };
        _path.Width = 420;
        _path.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        _path.Text = _currentDirectory;
        pathRow.Controls.Add(_path);
        Button go = new() { Text = "Перейти", AutoSize = true };
        go.Click += async (_, _) => await RefreshDirectoryAsync(_path.Text);
        pathRow.Controls.Add(go);
        Button up = new() { Text = "Вгору", AutoSize = true };
        up.Click += async (_, _) => await GoUpAsync();
        pathRow.Controls.Add(up);
        Button refresh = new() { Text = "Оновити", AutoSize = true };
        refresh.Click += async (_, _) => await RefreshDirectoryAsync(_currentDirectory);
        pathRow.Controls.Add(refresh);
        navigation.Controls.Add(pathRow, 0, 1);

        _files.Dock = DockStyle.Fill;
        _files.View = View.Details;
        _files.FullRowSelect = true;
        _files.HideSelection = false;
        _files.GridLines = false;
        _files.OwnerDraw = true;
        _files.DrawColumnHeader += DrawListColumnHeader;
        _files.DrawItem += DrawListItem;
        _files.DrawSubItem += DrawListSubItem;
        _files.BackColor = ThemeSurface;
        _files.ForeColor = ThemeText;
        _files.BorderStyle = BorderStyle.None;
        _files.Columns.Add("Назва", 650);
        _files.Columns.Add("Тип", 120);
        _files.DoubleClick += async (_, _) => await HandleEntryDoubleClickAsync();

        _apps.Dock = DockStyle.Fill;
        _apps.View = View.Details;
        _apps.FullRowSelect = true;
        _apps.HideSelection = false;
        _apps.GridLines = false;
        _apps.OwnerDraw = true;
        _apps.DrawColumnHeader += DrawListColumnHeader;
        _apps.DrawItem += DrawListItem;
        _apps.DrawSubItem += DrawListSubItem;
        _apps.BackColor = ThemeSurface;
        _apps.ForeColor = ThemeText;
        _apps.BorderStyle = BorderStyle.None;
        _apps.Columns.Add("Назва програми", 300);
        _apps.Columns.Add("Package ID", 440);
        _apps.DoubleClick += async (_, _) => await LaunchSelectedAppAsync();

        TableLayoutPanel appsLayout = new()
        {
            Dock = DockStyle.Fill,
            RowCount = 2,
            ColumnCount = 1,
            Padding = new Padding(6)
        };
        appsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        appsLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        FlowLayoutPanel searchRow = new() { Dock = DockStyle.Fill, WrapContents = false };
        searchRow.Controls.Add(new Label { Text = "Пошук:", AutoSize = true, Padding = new Padding(0, 7, 0, 0) });
        _appSearch.Dock = DockStyle.Fill;
        _appSearch.PlaceholderText = "Назва програми або package ID (com.example...)";
        _appSearch.TextChanged += (_, _) => ApplyAppFilter();
        searchRow.Controls.Add(_appSearch);
        appsLayout.Controls.Add(searchRow, 0, 0);
        appsLayout.Controls.Add(_apps, 0, 1);

        TabPage filesTab = new("Файли") { BackColor = ThemeBackground, UseVisualStyleBackColor = false };
        filesTab.Controls.Add(_files);
        TabPage appsTab = new("Застосунки") { BackColor = ThemeBackground, UseVisualStyleBackColor = false };
        appsTab.Controls.Add(appsLayout);
        TabControl tabs = new()
        {
            Dock = DockStyle.Fill,
            DrawMode = TabDrawMode.OwnerDrawFixed,
            ItemSize = new System.Drawing.Size(132, 36),
            SizeMode = TabSizeMode.Fixed,
            Padding = new System.Drawing.Point(12, 4)
        };
        tabs.DrawItem += DrawTab;
        tabs.TabPages.Add(filesTab);
        tabs.TabPages.Add(appsTab);

        FlowLayoutPanel actions = new() { Dock = DockStyle.Fill, WrapContents = false };
        Button send = new() { Text = "Надіслати файл на телефон", AutoSize = true };
        send.Click += async (_, _) => await SendFileAsync();
        actions.Controls.Add(send);
        Button download = new() { Text = "Зберегти на ПК", AutoSize = true };
        download.Click += async (_, _) => await DownloadSelectedAsync();
        actions.Controls.Add(download);
        Button install = new() { Text = "Встановити й відкрити APK", AutoSize = true };
        install.Click += async (_, _) => await InstallSelectedApkAsync();
        actions.Controls.Add(install);
        Button refreshApps = new() { Text = "Оновити список", AutoSize = true, Visible = false };
        refreshApps.Click += async (_, _) => await RefreshAppsAsync();
        actions.Controls.Add(refreshApps);
        Button launchApp = new() { Text = "Відкрити вибрану програму", AutoSize = true, Visible = false };
        launchApp.Click += async (_, _) => await LaunchSelectedAppAsync();
        actions.Controls.Add(launchApp);

        tabs.SelectedIndexChanged += async (_, _) =>
        {
            bool showingApps = tabs.SelectedIndex == 1;
            pathRow.Visible = !showingApps;
            navigation.RowStyles[0].Height = showingApps ? 100 : 50;
            navigation.RowStyles[1].Height = showingApps ? 0 : 50;
            send.Visible = !showingApps;
            download.Visible = !showingApps;
            install.Visible = !showingApps;
            refreshApps.Visible = showingApps;
            launchApp.Visible = showingApps;
            if (showingApps)
                await RefreshAppsAsync();
        };

        _status.Dock = DockStyle.Fill;
        _status.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
        _status.AutoEllipsis = true;
        _status.ForeColor = ThemeMuted;
        _status.Text = "Під'єднайте телефон із дозволеним USB debugging. Перетягніть файли сюди, щоб надіслати їх.";

        Panel header = new() { Dock = DockStyle.Fill, BackColor = ThemeBackground };
        Label brand = new()
        {
            Text = "PHONE CONTROL",
            AutoSize = true,
            Font = new System.Drawing.Font("Segoe UI Semibold", 15F, System.Drawing.FontStyle.Bold),
            ForeColor = ThemeText,
            Location = new System.Drawing.Point(0, 2)
        };
        Label subtitle = new()
        {
            Text = "Керування файлами та застосунками Android",
            AutoSize = true,
            Font = new System.Drawing.Font("Segoe UI", 9F),
            ForeColor = ThemeMuted,
            Location = new System.Drawing.Point(2, 34)
        };
        header.Controls.Add(brand);
        header.Controls.Add(subtitle);

        navigation.BackColor = ThemeSurface;
        navigation.Padding = new Padding(12, 6, 12, 6);
        tabs.BackColor = ThemeBackground;
        actions.BackColor = ThemeBackground;

        layout.Controls.Add(header, 0, 0);
        layout.Controls.Add(navigation, 0, 1);
        layout.Controls.Add(tabs, 0, 2);
        layout.Controls.Add(actions, 0, 3);
        layout.Controls.Add(_status, 0, 4);
        Controls.Add(layout);
        ApplyTheme(this);
        RegisterDropTargets(this);
        Load += async (_, _) => await RefreshDevicesAsync();
    }

    private static void ApplyTheme(Control parent)
    {
        foreach (Control control in parent.Controls)
        {
            switch (control)
            {
                case Button button:
                    button.FlatStyle = FlatStyle.Flat;
                    button.FlatAppearance.BorderSize = 0;
                    button.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(59, 130, 246);
                    button.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(29, 78, 216);
                    button.BackColor = ThemeAccent;
                    button.ForeColor = System.Drawing.Color.White;
                    button.Font = new System.Drawing.Font("Segoe UI Semibold", 9F, System.Drawing.FontStyle.Bold);
                    button.Padding = new Padding(12, 4, 12, 4);
                    button.Margin = new Padding(4, 6, 4, 6);
                    break;
                case TextBox textBox:
                    textBox.BackColor = ThemeInput;
                    textBox.ForeColor = ThemeText;
                    textBox.BorderStyle = BorderStyle.FixedSingle;
                    textBox.Font = new System.Drawing.Font("Segoe UI", 10F);
                    break;
                case ComboBox comboBox:
                    comboBox.BackColor = ThemeInput;
                    comboBox.ForeColor = ThemeText;
                    comboBox.FlatStyle = FlatStyle.Flat;
                    comboBox.Font = new System.Drawing.Font("Segoe UI", 9F);
                    break;
                case Label label when label.ForeColor == SystemColors.ControlText:
                    label.ForeColor = ThemeText;
                    break;
                case TabPage page:
                    page.BackColor = ThemeBackground;
                    page.ForeColor = ThemeText;
                    break;
                case FlowLayoutPanel or TableLayoutPanel or Panel:
                    control.BackColor = ThemeSurface;
                    break;
            }

            ApplyTheme(control);
        }
    }

    private static void DrawListColumnHeader(object? sender, DrawListViewColumnHeaderEventArgs e)
    {
        using System.Drawing.SolidBrush background = new(ThemeSurface);
        using System.Drawing.Font font = new("Segoe UI Semibold", 9F, System.Drawing.FontStyle.Bold);
        e.Graphics.FillRectangle(background, e.Bounds);
        TextRenderer.DrawText(
            e.Graphics,
            e.Header?.Text ?? string.Empty,
            font,
            e.Bounds,
            ThemeText,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.LeftAndRightPadding);
    }

    private static void DrawListItem(object? sender, DrawListViewItemEventArgs e)
    {
        if (e.Item.SubItems.Count == 1)
            e.DrawDefault = false;
    }

    private static void DrawListSubItem(object? sender, DrawListViewSubItemEventArgs e)
    {
        bool selected = e.Item?.Selected ?? false;
        System.Drawing.Color backgroundColor = selected ? ThemeAccent : ThemeBackground;
        System.Drawing.Color foregroundColor = selected ? System.Drawing.Color.White : ThemeText;
        using System.Drawing.SolidBrush background = new(backgroundColor);
        e.Graphics.FillRectangle(background, e.Bounds);
        TextRenderer.DrawText(
            e.Graphics,
            e.SubItem?.Text ?? string.Empty,
            e.Item?.ListView?.Font ?? SystemFonts.MessageBoxFont,
            Rectangle.Inflate(e.Bounds, -8, 0),
            foregroundColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }

    private static void DrawTab(object? sender, DrawItemEventArgs e)
    {
        if (sender is not TabControl tabs || e.Index < 0)
            return;

        bool selected = e.Index == tabs.SelectedIndex;
        System.Drawing.Color background = selected ? ThemeAccent : ThemeSurface;
        System.Drawing.Color foreground = selected ? System.Drawing.Color.White : ThemeMuted;
        using System.Drawing.SolidBrush brush = new(background);
        using System.Drawing.Font font = new("Segoe UI Semibold", 9F, System.Drawing.FontStyle.Bold);
        e.Graphics.FillRectangle(brush, e.Bounds);
        TextRenderer.DrawText(
            e.Graphics,
            tabs.TabPages[e.Index].Text,
            font,
            e.Bounds,
            foreground,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    private async Task RefreshDevicesAsync()
    {
        bool loadInitialDirectory = false;
        try
        {
            _loadingDevices = true;
            _devices.Items.Clear();
            _selectedSerial = null;

            AdbResult result = await AdbClient.RunAsync("devices");
            EnsureSuccess(result, "Не вдалося перевірити підключені телефони");

            string[] lines = result.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries).Skip(1).ToArray();
            DeviceChoice[] connected = lines
                .Select(line => line.Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
                .Where(parts => parts.Length >= 2 && parts[1] == "device")
                .Select(parts => new DeviceChoice(parts[0]))
                .ToArray();

            foreach (DeviceChoice device in connected)
                _devices.Items.Add(device);

            if (_devices.Items.Count > 0)
            {
                _devices.SelectedIndex = 0;
                _selectedSerial = connected[0].Serial;
                loadInitialDirectory = true;
                _status.Text = connected.Length == 1
                    ? "Телефон підключено."
                    : $"Знайдено телефонів: {connected.Length}. Виберіть потрібний зі списку.";
            }
            else
            {
                bool unauthorized = result.Output.Contains("unauthorized", StringComparison.OrdinalIgnoreCase);
                _status.Text = unauthorized
                    ? "Розблокуйте телефон і підтвердьте запит USB debugging."
                    : "Телефон не знайдено. Перевірте кабель і USB debugging.";
                _files.Items.Clear();
                _apps.Items.Clear();
                _installedApps.Clear();
            }
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            _status.Text = ex is System.ComponentModel.Win32Exception
                ? "ADB не знайдено. Перевірте встановлення Android Platform-Tools."
                : ex.Message;
        }
        finally
        {
            _loadingDevices = false;
        }

        if (loadInitialDirectory)
            await RefreshDirectoryAsync(_currentDirectory);
    }

    private async Task RefreshDirectoryAsync(string directory)
    {
        if (_selectedSerial is null)
        {
            _status.Text = "Спочатку підключіть і виберіть телефон.";
            return;
        }

        string normalized = directory.Trim().Replace('\\', '/');
        if (!normalized.StartsWith('/') || normalized.Split('/').Any(part => part == ".."))
        {
            _status.Text = "Введіть абсолютний шлях на телефоні без сегментів '..'.";
            return;
        }

        if (normalized.Length > 1)
            normalized = normalized.TrimEnd('/');

        try
        {
            _status.Text = "Завантаження списку файлів...";
            AdbResult result = await AdbClient.RunOnDeviceAsync(
                _selectedSerial,
                "shell",
                $"ls -1p {AdbClient.QuoteRemote(normalized)}");
            EnsureSuccess(result, $"Не вдалося відкрити папку {normalized}");

            List<RemoteEntry> entries = result.Output
                .Split('\n', StringSplitOptions.RemoveEmptyEntries)
                .Select(line => line.TrimEnd('\r'))
                .Where(name => name.Length > 0 && name != "." && name != "..")
                .Select(name =>
                {
                    bool isDirectory = name.EndsWith('/');
                    string entryName = isDirectory ? name.TrimEnd('/') : name;
                    string fullPath = normalized == "/" ? $"/{entryName}" : $"{normalized}/{entryName}";
                    return new RemoteEntry(entryName, fullPath, isDirectory);
                })
                .OrderByDescending(entry => entry.IsDirectory)
                .ThenBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();

            _files.BeginUpdate();
            _files.Items.Clear();
            foreach (RemoteEntry entry in entries)
            {
                ListViewItem item = new(entry.Name)
                {
                    Tag = entry
                };
                item.SubItems.Add(entry.IsDirectory ? "Папка" : "Файл");
                _files.Items.Add(item);
            }
            _files.EndUpdate();

            _currentDirectory = normalized;
            _path.Text = normalized;
            _status.Text = $"Елементів: {entries.Count} | {_currentDirectory}";
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            _status.Text = ex is System.ComponentModel.Win32Exception
                ? "ADB не знайдено. Перевірте встановлення Android Platform-Tools."
                : ex.Message;
        }
    }

    private async Task GoUpAsync()
    {
        if (_currentDirectory == "/")
            return;

        string parent = Path.GetDirectoryName(_currentDirectory.Replace('/', Path.DirectorySeparatorChar))?
            .Replace(Path.DirectorySeparatorChar, '/') ?? "/";
        await RefreshDirectoryAsync(string.IsNullOrEmpty(parent) ? "/" : parent);
    }

    private async Task RefreshAppsAsync()
    {
        if (_selectedSerial is null)
        {
            _status.Text = "Спочатку підключіть і виберіть телефон.";
            _apps.Items.Clear();
            return;
        }

        try
        {
            _status.Text = "Завантаження списку встановлених програм...";
            AdbResult result = await AdbClient.RunOnDeviceAsync(_selectedSerial, "shell", "pm", "list", "packages", "-3");
            EnsureSuccess(result, "Не вдалося отримати список програм");

            string[] packages = result.Output
                .Split('\n', StringSplitOptions.RemoveEmptyEntries)
                .Select(line => line.Trim())
                .Where(line => line.StartsWith("package:", StringComparison.Ordinal))
                .Select(line => line["package:".Length..].Trim())
                .Where(packageName => packageName.Length > 0)
                .Distinct(StringComparer.Ordinal)
                .OrderBy(packageName => packageName, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            _installedApps.Clear();
            _installedApps.AddRange(packages.Select(packageName =>
                new InstalledApp(packageName, GetDisplayName(packageName))));
            ApplyAppFilter();
            _status.Text = packages.Length == 0
                ? "Користувацьких встановлених програм не знайдено."
                : $"Знайдено програм: {packages.Length}. Пошук працює за назвою та Package ID.";
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            _status.Text = ex is System.ComponentModel.Win32Exception
                ? "Не вдалося запустити ADB."
                : ex.Message;
        }
    }

    private void ApplyAppFilter()
    {
        string query = _appSearch.Text.Trim();
        IEnumerable<InstalledApp> filteredApps = _installedApps.Where(app =>
            app.DisplayName.Contains(query, StringComparison.OrdinalIgnoreCase) ||
            app.PackageName.Contains(query, StringComparison.OrdinalIgnoreCase));

        _apps.BeginUpdate();
        _apps.Items.Clear();
        foreach (InstalledApp app in filteredApps)
        {
            ListViewItem item = new(app.DisplayName) { Tag = app };
            item.SubItems.Add(app.PackageName);
            _apps.Items.Add(item);
        }
        _apps.EndUpdate();
    }

    private static string GetDisplayName(string packageName)
    {
        string knownName = packageName switch
        {
            "com.zhiliaoapp.musically" => "TikTok",
            "org.mozilla.firefox" => "Mozilla Firefox",
            "com.android.chrome" => "Google Chrome",
            "com.facebook.katana" => "Facebook",
            "com.google.android.youtube" => "YouTube",
            "com.google.android.apps.photos" => "Google Photos",
            "com.google.android.gm" => "Gmail",
            "com.google.android.apps.messaging" => "Google Messages",
            "com.android.vending" => "Google Play Store",
            "com.iMe.android" => "iMe Messenger",
            "com.ukrainealarm" => "Повітряна тривога",
            "com.truedevelopersstudio.automatictap.autoclicker" => "Auto Clicker",
            _ => string.Empty
        };

        if (!string.IsNullOrEmpty(knownName))
            return knownName;

        string lastPart = packageName.Split('.').Last();
        string readable = System.Text.RegularExpressions.Regex.Replace(
            lastPart.Replace('_', ' '),
            "(?<=[a-z])(?=[A-Z])",
            " ");
        return System.Globalization.CultureInfo.GetCultureInfo("uk-UA").TextInfo.ToTitleCase(readable);
    }

    private async Task LaunchSelectedAppAsync()
    {
        if (_selectedSerial is null)
        {
            _status.Text = "Спочатку підключіть і виберіть телефон.";
            return;
        }

        if (_apps.SelectedItems.Count == 0 || _apps.SelectedItems[0].Tag is not InstalledApp app)
        {
            _status.Text = "Виберіть програму зі списку.";
            return;
        }

        try
        {
            _status.Text = $"Запуск {app.PackageName}...";
            AdbResult result = await AdbClient.RunOnDeviceAsync(
                _selectedSerial,
                "shell",
                "monkey",
                "-p",
                app.PackageName,
                "-c",
                "android.intent.category.LAUNCHER",
                "1");
            EnsureSuccess(result, "Не вдалося запустити програму");

            if (result.Output.Contains("No activities found", StringComparison.OrdinalIgnoreCase) ||
                result.Error.Contains("No activities found", StringComparison.OrdinalIgnoreCase))
            {
                _status.Text = $"У {app.PackageName} немає доступної дії запуску.";
                return;
            }

            _status.Text = $"Команду запуску надіслано: {app.PackageName}.";
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            _status.Text = ex is System.ComponentModel.Win32Exception
                ? "Не вдалося запустити ADB."
                : ex.Message;
        }
    }

    private async Task SendFileAsync()
    {
        if (_selectedSerial is null)
        {
            _status.Text = "Спочатку підключіть і виберіть телефон.";
            return;
        }

        using OpenFileDialog dialog = new()
        {
            Title = "Виберіть файл для надсилання на телефон",
            CheckFileExists = true,
            Multiselect = true
        };
        if (dialog.ShowDialog(this) == DialogResult.OK)
            await SendLocalFilesAsync(dialog.FileNames);
    }

    private void RegisterDropTargets(Control control)
    {
        control.AllowDrop = true;
        control.DragEnter += Files_DragEnter;
        control.DragDrop += async (_, e) => await Files_DragDropAsync(e);

        foreach (Control child in control.Controls)
            RegisterDropTargets(child);
    }

    private void Files_DragEnter(object? sender, DragEventArgs e)
    {
        bool containsFiles = e.Data?.GetDataPresent(DataFormats.FileDrop, false) == true;
        e.Effect = containsFiles && _selectedSerial is not null
            ? DragDropEffects.Copy
            : DragDropEffects.None;

        if (containsFiles)
            _status.Text = _selectedSerial is null
                ? "Спочатку підключіть телефон, тоді можна буде надіслати файли."
                : $"Відпустіть файли, щоб надіслати їх до {_currentDirectory}.";
    }

    private async Task Files_DragDropAsync(DragEventArgs e)
    {
        if (_selectedSerial is null)
        {
            _status.Text = "Спочатку підключіть і виберіть телефон.";
            return;
        }

        if (e.Data?.GetData(DataFormats.FileDrop, false) is string[] paths)
            await SendLocalFilesAsync(paths);
        else
            _status.Text = "Не вдалося отримати список перетягнутих файлів.";
    }

    private async Task SendLocalFilesAsync(IEnumerable<string> paths)
    {
        if (_selectedSerial is null)
        {
            _status.Text = "Спочатку підключіть і виберіть телефон.";
            return;
        }

        string[] droppedPaths = paths.ToArray();
        string[] files = droppedPaths.Where(File.Exists).ToArray();
        int skipped = droppedPaths.Length - files.Length;
        if (files.Length == 0)
        {
            _status.Text = "Перетягніть сюди один або кілька файлів. Папки не підтримуються.";
            return;
        }

        int sent = 0;
        try
        {
            foreach (string file in files)
            {
                _status.Text = $"Надсилання {Path.GetFileName(file)} ({sent + 1}/{files.Length})...";
                AdbResult result = await AdbClient.RunOnDeviceAsync(_selectedSerial, "push", file, _currentDirectory);
                EnsureSuccess(result, $"Не вдалося надіслати {Path.GetFileName(file)}");
                sent++;
            }

            _status.Text = $"Надіслано файлів: {sent} до {_currentDirectory}." +
                (skipped > 0 ? $" Пропущено елементів (не файли або недоступні): {skipped}." : string.Empty);
            await RefreshDirectoryAsync(_currentDirectory);
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            _status.Text = $"Надіслано {sent} із {files.Length}. Помилка: " +
                (ex is System.ComponentModel.Win32Exception ? "не вдалося запустити ADB." : ex.Message);
        }
    }

    private async Task DownloadSelectedAsync()
    {
        RemoteEntry? entry = GetSelectedFile();
        if (entry is null)
            return;

        using SaveFileDialog dialog = new()
        {
            Title = "Зберегти файл на комп'ютер",
            FileName = entry.Name,
            OverwritePrompt = true
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        try
        {
            _status.Text = $"Копіювання {entry.Name} на комп'ютер...";
            AdbResult result = await AdbClient.RunOnDeviceAsync(_selectedSerial!, "pull", entry.FullPath, dialog.FileName);
            EnsureSuccess(result, "Не вдалося скопіювати файл на комп'ютер");
            _status.Text = $"Файл збережено: {dialog.FileName}";

            if (entry.Name.EndsWith(".apk", StringComparison.OrdinalIgnoreCase) &&
                MessageBox.Show(
                    this,
                    $"APK «{entry.Name}» завантажено. Встановити його та відкрити застосунок на телефоні?",
                    "Завантаження завершено",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question,
                    MessageBoxDefaultButton.Button2) == DialogResult.Yes)
            {
                await InstallAndLaunchApkAsync(dialog.FileName, entry.Name);
            }
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException or IOException or InvalidDataException)
        {
            _status.Text = ex is System.ComponentModel.Win32Exception
                ? "Не вдалося запустити ADB."
                : ex.Message;
            MessageBox.Show(this, _status.Text, "Не вдалося встановити APK", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task HandleEntryDoubleClickAsync()
    {
        if (_files.SelectedItems.Count == 0 || _files.SelectedItems[0].Tag is not RemoteEntry entry)
            return;

        if (entry.IsDirectory)
        {
            await RefreshDirectoryAsync(entry.FullPath);
            return;
        }

        _status.Text = entry.Name.EndsWith(".apk", StringComparison.OrdinalIgnoreCase)
            ? "Виберіть APK і натисніть «Встановити й відкрити APK»."
            : "Вибрано файл. Відкриття файлів на телефоні не виконується.";
    }

    private async Task InstallSelectedApkAsync()
    {
        RemoteEntry? entry = GetSelectedFile();
        if (entry is null)
            return;

        if (!entry.Name.EndsWith(".apk", StringComparison.OrdinalIgnoreCase))
        {
            _status.Text = "Для встановлення виберіть файл із розширенням .apk.";
            return;
        }

        DialogResult confirmation = MessageBox.Show(
            this,
            $"Завантажити APK «{entry.Name}» з телефона та встановити його на підключений пристрій?",
            "Підтвердження встановлення",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2);
        if (confirmation != DialogResult.Yes)
            return;

        string temporaryApk = Path.Combine(Path.GetTempPath(), $"PhoneControl-{Guid.NewGuid():N}.apk");
        try
        {
            _status.Text = $"Копіювання APK з телефона: {entry.Name}...";
            AdbResult pullResult = await AdbClient.RunOnDeviceAsync(_selectedSerial!, "pull", entry.FullPath, temporaryApk);
            EnsureSuccess(pullResult, "Не вдалося скопіювати APK з телефона");

            await InstallAndLaunchApkAsync(temporaryApk, entry.Name);
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException or IOException or InvalidDataException)
        {
            _status.Text = ex is System.ComponentModel.Win32Exception
                ? "Не вдалося запустити ADB."
                : ex.Message;
            MessageBox.Show(this, _status.Text, "Не вдалося встановити APK", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            try
            {
                if (File.Exists(temporaryApk))
                    File.Delete(temporaryApk);
            }
            catch (IOException ex)
            {
                _status.Text += $" Тимчасовий APK не вдалося видалити: {ex.Message}";
            }
            catch (UnauthorizedAccessException ex)
            {
                _status.Text += $" Немає дозволу видалити тимчасовий APK: {ex.Message}";
            }
        }
    }

    private async Task InstallAndLaunchApkAsync(string apkPath, string displayName)
    {
        string packageName = ApkManifestReader.ReadPackageName(apkPath);

        _status.Text = $"Встановлення {displayName}...";
        AdbResult installResult = await AdbClient.RunOnDeviceAsync(_selectedSerial!, "install", "-r", apkPath);
        EnsureSuccess(installResult, "Не вдалося встановити застосунок");

        if (!installResult.Output.Contains("Success", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(string.IsNullOrWhiteSpace(installResult.Output)
                ? "ADB не підтвердив успішне встановлення."
                : installResult.Output.Trim());

        _status.Text = $"Відкриття {displayName}...";
        AdbResult launchResult = await AdbClient.RunOnDeviceAsync(
            _selectedSerial!,
            "shell",
            "monkey",
            "-p",
            packageName,
            "-c",
            "android.intent.category.LAUNCHER",
            "1");
        EnsureSuccess(launchResult, "Застосунок встановлено, але не вдалося його відкрити");

        if (launchResult.Output.Contains("No activities found", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"Застосунок встановлено, але він не має екрана запуску: {packageName}");

        _status.Text = $"Застосунок «{displayName}» встановлено й відкрито на телефоні.";
    }

    private RemoteEntry? GetSelectedFile()
    {
        if (_selectedSerial is null)
        {
            _status.Text = "Спочатку підключіть і виберіть телефон.";
            return null;
        }

        if (_files.SelectedItems.Count == 0 || _files.SelectedItems[0].Tag is not RemoteEntry entry)
        {
            _status.Text = "Виберіть файл у списку.";
            return null;
        }

        if (entry.IsDirectory)
        {
            _status.Text = "Виберіть файл, а не папку.";
            return null;
        }

        return entry;
    }

    private static void EnsureSuccess(AdbResult result, string message)
    {
        if (result.ExitCode != 0)
        {
            string details = string.IsNullOrWhiteSpace(result.Error) ? result.Output : result.Error;
            throw new InvalidOperationException($"{message}: {details.Trim()}");
        }
    }

    private sealed record DeviceChoice(string Serial)
    {
        public override string ToString() => Serial;
    }

    private sealed record InstalledApp(string PackageName, string DisplayName);

    private sealed record RemoteEntry(string Name, string FullPath, bool IsDirectory);
}
