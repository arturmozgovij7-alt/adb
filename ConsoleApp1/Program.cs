using System.Text.RegularExpressions;

Console.OutputEncoding = System.Text.Encoding.UTF8;

while (true)
{
    Console.WriteLine("  ____ ____   ___  _  __ ___ _____ ");
    Console.WriteLine(" |  _ \\|  _ \\ / _ \\| |/ /|_ _|_   _|");
    Console.WriteLine(" | |_) | |_) | | | | ' /  | |  | |  ");
    Console.WriteLine(" |  __/|  _ <| |_| | . \\  | |  | |  ");
    Console.WriteLine(" |_|   |_| \\_\\___/|_|\\_\\|___| |_|  ");
    Console.WriteLine("             ANDROID CLIENT");
    Console.WriteLine();
    Console.WriteLine("=== Меню ===");
    Console.WriteLine("1. Фонові ресурси");
    Console.WriteLine("2. Вивести екран телефона (scrcpy)");
    Console.WriteLine("3. Файловий менеджер телефона");
    Console.WriteLine("4. Уся доступна інформація про телефон");
    Console.WriteLine("5. Screenshot телефона");
    Console.WriteLine("6. Підключені пристрої");
    Console.WriteLine("7. Fastboot");
    Console.WriteLine("8. Камера телефона (webcam)");
    Console.WriteLine("9. Вимкнути телефон");
    Console.WriteLine("0. Вихід");
    Console.Write("Виберіть функцію: ");

    string? choice = Console.ReadLine()?.Trim();
    if (choice == "0")
        return;

    if (choice == "2")
    {
        Console.Clear();
        ScrcpyLauncher.Launch();
        Console.WriteLine("Натисніть Enter, щоб повернутися до меню...");
        Console.ReadLine();
        Console.Clear();
        continue;
    }

    if (choice == "3")
    {
        Console.Clear();
        AndroidFileManagerLauncher.Launch();
        Console.WriteLine("Натисніть Enter, щоб повернутися до меню...");
        Console.ReadLine();
        Console.Clear();
        continue;
    }

    if (choice == "4")
    {
        Console.Clear();
        await ShowPhoneInformationAsync();
        Console.WriteLine();
        Console.Write("Натисніть Enter, щоб повернутися до меню...");
        Console.ReadLine();
        Console.Clear();
        continue;
    }

    if (choice == "5")
    {
        Console.Clear();
        await TakePhoneScreenshotAsync();
        Console.WriteLine();
        Console.Write("Натисніть Enter, щоб повернутися до меню...");
        Console.ReadLine();
        Console.Clear();
        continue;
    }

    if (choice == "6")
    {
        Console.Clear();
        await ShowConnectedDevicesAsync();
        Console.WriteLine();
        Console.Write("Натисніть Enter, щоб повернутися до меню...");
        Console.ReadLine();
        Console.Clear();
        continue;
    }

    if (choice == "7")
    {
        Console.Clear();
        await FastbootMenu.RunAsync();
        Console.WriteLine();
        Console.Write("Натисніть Enter, щоб повернутися до меню...");
        Console.ReadLine();
        Console.Clear();
        continue;
    }

    if (choice == "8")
    {
        Console.Clear();
        PhoneCameraLauncher.Launch();
        Console.WriteLine("Натисніть Enter, щоб повернутися до меню...");
        Console.ReadLine();
        Console.Clear();
        continue;
    }

    if (choice == "9")
    {
        Console.Clear();
        await ShutdownPhoneAsync();
        Console.WriteLine();
        Console.Write("Натисніть Enter, щоб повернутися до меню...");
        Console.ReadLine();
        Console.Clear();
        continue;
    }

    if (choice != "1")
    {
        Console.WriteLine("Невірний вибір. Натисніть Enter і спробуйте ще раз.");
        Console.ReadLine();
        Console.Clear();
        continue;
    }

    Console.Clear();
    await ShowBackgroundResourcesAsync();
    Console.WriteLine();
    Console.Write("Натисніть Enter, щоб повернутися до меню...");
    Console.ReadLine();
    Console.Clear();
}

static async Task ShowConnectedDevicesAsync()
{
    ProcessResult result = await RunAdbAsync("devices", "-l");
    if (result.ExitCode != 0)
    {
        Console.WriteLine($"Не вдалося отримати список пристроїв: {result.Error.Trim()}");
        return;
    }

    string[] deviceLines = result.Output
        .Split('\n', StringSplitOptions.RemoveEmptyEntries)
        .Skip(1)
        .Select(line => line.Trim())
        .Where(line => line.Length > 0)
        .ToArray();

    if (deviceLines.Length == 0)
    {
        Console.WriteLine("Підключених Android-пристроїв не знайдено.");
        return;
    }

    Console.WriteLine($"Знайдено пристроїв: {deviceLines.Length}");
    for (int i = 0; i < deviceLines.Length; i++)
    {
        string[] fields = deviceLines[i].Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (fields.Length < 2)
            continue;

        string serial = fields[0];
        string state = fields[1] switch
        {
            "device" => "Підключено",
            "unauthorized" => "Потрібно підтвердити USB debugging на телефоні",
            "offline" => "Не в мережі",
            _ => fields[1]
        };
        string model = GetDeviceField(fields, "model:");
        string product = GetDeviceField(fields, "product:");
        string device = GetDeviceField(fields, "device:");
        string transportId = GetDeviceField(fields, "transport_id:");

        Console.WriteLine();
        Console.WriteLine($"device_{i + 1}:");
        Console.WriteLine($"  serial = \"{serial}\"");
        Console.WriteLine($"  status = \"{state}\"");
        if (!string.IsNullOrWhiteSpace(model))
            Console.WriteLine($"  model = \"{model.Replace('_', ' ')}\"");
        if (!string.IsNullOrWhiteSpace(product))
            Console.WriteLine($"  product = \"{product}\"");
        if (!string.IsNullOrWhiteSpace(device))
            Console.WriteLine($"  device = \"{device}\"");
        if (!string.IsNullOrWhiteSpace(transportId))
            Console.WriteLine($"  transport_id = \"{transportId}\"");
    }
}

static string GetDeviceField(IEnumerable<string> fields, string prefix) =>
    fields.FirstOrDefault(field => field.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))?[prefix.Length..] ?? string.Empty;

static async Task ShutdownPhoneAsync()
{
    ProcessResult devicesResult = await RunAdbAsync("devices", "-l");
    if (devicesResult.ExitCode != 0)
    {
        Console.WriteLine($"Не вдалося перевірити підключені пристрої: {devicesResult.Error.Trim()}");
        return;
    }

    List<string[]> devices = devicesResult.Output
        .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Skip(1)
        .Select(line => line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        .Where(fields => fields.Length >= 2 && fields[1] == "device")
        .ToList();

    if (devices.Count == 0)
    {
        Console.WriteLine("Не знайдено авторизованого ADB-пристрою. Перевірте USB debugging та підтвердіть запит на телефоні.");
        return;
    }

    string serial;
    if (devices.Count == 1)
    {
        serial = devices[0][0];
    }
    else
    {
        Console.WriteLine("Виберіть телефон:");
        for (int i = 0; i < devices.Count; i++)
        {
            string model = GetDeviceField(devices[i], "model:").Replace('_', ' ');
            Console.WriteLine($"{i + 1}. {devices[i][0]}{(model.Length > 0 ? $" ({model})" : string.Empty)}");
        }

        Console.Write("Номер пристрою: ");
        if (!int.TryParse(Console.ReadLine()?.Trim(), out int selected) || selected < 1 || selected > devices.Count)
        {
            Console.WriteLine("Невірний номер. Вимкнення скасовано.");
            return;
        }

        serial = devices[selected - 1][0];
    }

    Console.WriteLine("УВАГА: телефон буде негайно вимкнено. Незбережені дані можуть бути втрачені.");
    Console.WriteLine($"Пристрій: {serial}");
    Console.Write("Вимкнути телефон? Введіть y для підтвердження або n для скасування: ");
    string? confirmation = Console.ReadLine()?.Trim();
    if (string.Equals(confirmation, "n", StringComparison.OrdinalIgnoreCase))
    {
        Console.WriteLine("Вимкнення скасовано.");
        return;
    }

    if (!string.Equals(confirmation, "y", StringComparison.OrdinalIgnoreCase))
    {
        Console.WriteLine("Підтвердження не розпізнано. Вимкнення скасовано.");
        return;
    }

    ProcessResult shutdownResult = await RunAdbAsync("-s", serial, "shell", "reboot", "-p");
    if (shutdownResult.ExitCode == 0)
        Console.WriteLine("Команду вимкнення надіслано телефону.");
    else
        Console.WriteLine($"Не вдалося вимкнути телефон: {shutdownResult.Error.Trim()}");
}

static async Task ShowPhoneInformationAsync()
{
    ProcessResult devicesResult = await RunAdbAsync("devices");
    if (devicesResult.ExitCode != 0)
    {
        Console.WriteLine($"Помилка ADB: {devicesResult.Error}");
        return;
    }

    string[] devices = devicesResult.Output
        .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
        .Skip(1)
        .Select(line => line.Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        .Where(parts => parts.Length >= 2 && parts[1] == "device")
        .Select(parts => parts[0])
        .ToArray();

    if (devices.Length == 0)
    {
        bool unauthorized = devicesResult.Output.Contains("unauthorized", StringComparison.OrdinalIgnoreCase);
        Console.WriteLine(unauthorized
            ? "Телефон знайдено, але доступ не дозволено. Розблокуйте його та підтвердьте USB debugging."
            : "Телефон не знайдено. Підключіть Android- пристрій і увімкніть USB debugging.");
        return;
    }

    if (devices.Length > 1)
    {
        Console.WriteLine("Знайдено кілька пристроїв. Для повної інформації залиште підключеним лише один телефон.");
        return;
    }

    string serial = devices[0];
    Console.WriteLine("=== Інформація про телефон ===");

    ProcessResult serialResult = await RunAdbAsync("-s", serial, "get-serialno");
    ProcessResult sizeResult = await RunAdbAsync("-s", serial, "shell", "wm", "size");
    ProcessResult densityResult = await RunAdbAsync("-s", serial, "shell", "wm", "density");
    ProcessResult batteryResult = await RunAdbAsync("-s", serial, "shell", "dumpsys", "battery");
    ProcessResult uptimeResult = await RunAdbAsync("-s", serial, "shell", "uptime", "-s");
    ProcessResult storageResult = await RunAdbAsync("-s", serial, "shell", "df", "-h", "/data", "/sdcard");
    ProcessResult kernelResult = await RunAdbAsync("-s", serial, "shell", "uname", "-r");

    string manufacturer = await GetPropertyAsync(serial, "ro.product.manufacturer");
    string model = await GetPropertyAsync(serial, "ro.product.model");
    string androidVersion = await GetPropertyAsync(serial, "ro.build.version.release");
    string sdk = await GetPropertyAsync(serial, "ro.build.version.sdk");
    string securityPatch = await GetPropertyAsync(serial, "ro.build.version.security_patch");
    string cpuAbi = await GetPropertyAsync(serial, "ro.product.cpu.abi");
    string board = await GetPropertyAsync(serial, "ro.board.platform");
    string buildId = await GetPropertyAsync(serial, "ro.build.display.id");

    string phoneName = string.Join(" ", new[] { manufacturer, model }.Where(value => !string.IsNullOrWhiteSpace(value))).Trim();

    PrintTable("",
    [
        ("phone", ValueOrUnknown(phoneName)),
        ("serial", ValueOrUnknown(serialResult.Output)),
        ("android", ValueOrUnknown(androidVersion)),
        ("sdk", ValueOrUnknown(sdk)),
        ("security_patch", ValueOrUnknown(securityPatch)),
        ("build", ValueOrUnknown(buildId)),
        ("cpu", ValueOrUnknown(cpuAbi)),
        ("board", ValueOrUnknown(board)),
        ("kernel", ValueOrUnknown(kernelResult.Output))
    ]);

    string size = ReadLabeledValue(sizeResult.Output, "Physical size:", "Override size:");
    string density = ReadLabeledValue(densityResult.Output, "Physical density:", "Override density:");
    string battery = ReadBatteryValue(batteryResult.Output, "level");
    string charging = ReadBatteryValue(batteryResult.Output, "status");
    string booted = ValueOrUnknown(uptimeResult.Output);

    PrintTable("",
    [
        ("screen", ValueOrUnknown(size)),
        ("density", ValueOrUnknown(density)),
        ("battery", battery == "-" ? "Немає даних" : $"{battery}%"),
        ("battery_status", ChargingStatusName(charging)),
        ("booted", ValueOrUnknown(booted))
    ]);

    PrintTable("", ParseStorageRows(storageResult.Output).Select(row =>
        (row.Name == "Внутрішня пам'ять" ? "storage" : "storage_sdcard", row.Value)).ToArray());

    ProcessResult ipResult = await RunAdbAsync("-s", serial, "shell", "ip", "-brief", "address", "show");
    string network = ParseNetworkSummary(ipResult.Output);
    PrintTable("", [("ip", network)]);

    ProcessResult appsResult = await RunAdbAsync("-s", serial, "shell", "pm", "list", "packages", "-3");
    if (appsResult.ExitCode == 0)
    {
        string[] apps = appsResult.Output
            .Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Trim().Replace("package:", "", StringComparison.Ordinal))
            .Where(line => line.Length > 0)
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        PrintTable("",
        [
            ("apps_count", apps.Length.ToString()),
            ("app_example", apps.Length == 0 ? "Немає даних" : apps[0])
        ]);
    }
}

static async Task TakePhoneScreenshotAsync()
{
    ProcessResult devicesResult = await RunAdbAsync("devices");
    if (devicesResult.ExitCode != 0)
    {
        Console.WriteLine($"Помилка ADB: {devicesResult.Error}");
        return;
    }

    string[] devices = devicesResult.Output
        .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
        .Skip(1)
        .Select(line => line.Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        .Where(parts => parts.Length >= 2 && parts[1] == "device")
        .Select(parts => parts[0])
        .ToArray();

    if (devices.Length == 0)
    {
        Console.WriteLine("Телефон не знайдено або USB debugging не підтверджено.");
        return;
    }

    if (devices.Length > 1)
    {
        Console.WriteLine("Підключено кілька пристроїв. Для screenshot залиште підключеним один телефон.");
        return;
    }

    string serial = devices[0];
    string remotePath = $"/sdcard/PhoneControl-{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.png";

    string pictures = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
    string screenshotFolder = Path.Combine(pictures, "PhoneControl Screenshots");
    Directory.CreateDirectory(screenshotFolder);
    string localPath = Path.Combine(
        screenshotFolder,
        $"Screenshot-{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.png");

    Console.WriteLine("Знімок екрану...");
    ProcessResult screenshotResult = await RunAdbAsync("-s", serial, "shell", "screencap", "-p", remotePath);
    if (screenshotResult.ExitCode != 0)
    {
        Console.WriteLine($"Не вдалося створити screenshot: {screenshotResult.Error}");
        return;
    }

    ProcessResult pullResult = await RunAdbAsync("-s", serial, "pull", remotePath, localPath);
    if (pullResult.ExitCode != 0)
    {
        Console.WriteLine($"Не вдалося завантажити screenshot: {pullResult.Error}");
        return;
    }

    await RunAdbAsync("-s", serial, "shell", "rm", "-f", remotePath);

    if (!File.Exists(localPath) || new FileInfo(localPath).Length == 0)
    {
        Console.WriteLine("ADB не створив файл screenshot на ПК.");
        return;
    }

    Console.WriteLine($"screenshot = \"{localPath}\"");
    try
    {
        CopyImageToClipboard(localPath);
        Console.WriteLine("Зображення screenshot скопійовано в буфер обміну.");
    }
    catch (Exception ex) when (ex is System.Runtime.InteropServices.ExternalException or InvalidOperationException)
    {
        Console.WriteLine($"Не вдалося скопіювати screenshot у буфер обміну: {ex.Message}");
    }

    try
    {
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
        {
            FileName = "mspaint.exe",
            UseShellExecute = false,
            ArgumentList = { localPath }
        });
    }
    catch (System.ComponentModel.Win32Exception ex)
    {
        Console.WriteLine($"Файл збережено. Не вдалося відкрити його через Провідник: {ex.Message}");
    }
}

static void CopyImageToClipboard(string imagePath)
{
    Exception? clipboardError = null;
    Thread clipboardThread = new(() =>
    {
        try
        {
            using System.Drawing.Bitmap source = new(imagePath);
            using System.Drawing.Bitmap image = new(source);
            System.Windows.Forms.Clipboard.SetDataObject(image, true, 5, 100);
        }
        catch (Exception ex) when (ex is System.Runtime.InteropServices.ExternalException or InvalidOperationException or ArgumentException)
        {
            clipboardError = ex;
        }
    })
    {
        IsBackground = true,
        Name = "Screenshot clipboard"
    };

    clipboardThread.SetApartmentState(ApartmentState.STA);
    clipboardThread.Start();
    clipboardThread.Join();

    if (clipboardError is not null)
        throw clipboardError;
}

static async Task ShowBackgroundResourcesAsync()
{
    try
    {
    ProcessResult devicesResult = await RunAdbAsync("devices");
    if (devicesResult.ExitCode != 0)
    {
        Console.WriteLine($"Помилка ADB: {devicesResult.Error}");
        return;
    }

    string[] devices = devicesResult.Output
        .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
        .Skip(1)
        .Select(line => line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        .Where(parts => parts.Length >= 2 && parts[1] == "device")
        .Select(parts => parts[0])
        .ToArray();

    if (devices.Length == 0)
    {
        bool unauthorized = devicesResult.Output.Contains("unauthorized", StringComparison.OrdinalIgnoreCase);
        Console.WriteLine(unauthorized
            ? "Телефон знайдено, але доступ не дозволено. Розблокуйте його та підтвердьте запит USB debugging."
            : "Телефон не знайдено. Увімкніть USB debugging, перевірте USB-кабель і підтвердьте запит на телефоні.");
        return;
    }

    if (devices.Length > 1)
    {
        Console.WriteLine("Знайдено кілька телефонів. Підключіть лише один і запустіть програму знову.");
        return;
    }

    string serial = devices[0];
    ProcessResult activitiesResult = await RunAdbAsync("-s", serial, "shell", "dumpsys", "activity", "activities");
    if (activitiesResult.ExitCode != 0)
    {
        Console.WriteLine($"Не вдалося отримати активність телефона: {activitiesResult.Error}");
        return;
    }

    Match foregroundMatch = Regex.Match(
        activitiesResult.Output,
        @"(?:topResumedActivity|mResumedActivity)\s*[:=]\s*ActivityRecord\{[^}]*?\bu\d+\s+([A-Za-z0-9_]+(?:\.[A-Za-z0-9_]+)+)/");

    Console.WriteLine("Застосунок на передньому плані:");
    Console.WriteLine(foregroundMatch.Success
        ? FormatAppName(foregroundMatch.Groups[1].Value)
        : "Не вдалося визначити.");

    ProcessResult processesResult = await RunAdbAsync("-s", serial, "shell", "ps", "-A");
    if (processesResult.ExitCode != 0)
    {
        Console.WriteLine($"Не вдалося отримати список запущених процесів: {processesResult.Error}");
        return;
    }

    string[] runningApps = processesResult.Output
        .Split('\n', StringSplitOptions.RemoveEmptyEntries)
        .Skip(1)
        .Select(line => line.Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).LastOrDefault())
        .Where(name => name is not null && Regex.IsMatch(name, @"^[A-Za-z0-9_]+(?:\.[A-Za-z0-9_]+)+(?:\:[A-Za-z0-9_.]+)?$"))
        .Select(name => name!)
        .Distinct(StringComparer.Ordinal)
        .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
        .ToArray();

    Console.WriteLine();
    Console.WriteLine("Процеси застосунків, запущені зараз (Android також може показувати системні процеси):");
    if (runningApps.Length == 0)
        Console.WriteLine("Процесів застосунків не знайдено або формат виводу Android не розпізнано.");
    else
        foreach (string app in runningApps)
            Console.WriteLine($"- {FormatAppName(app)}");
}
    catch (System.ComponentModel.Win32Exception)
    {
        Console.WriteLine("ADB не знайдено. Завантажте Platform-Tools з https://developer.android.com/tools/releases/platform-tools і розпакуйте папку platform-tools у Downloads.");
    }
}

static async Task<string> GetPropertyAsync(string serial, string property)
{
    ProcessResult result = await RunAdbAsync("-s", serial, "shell", "getprop", property);
    return result.ExitCode == 0 ? result.Output.Trim() : string.Empty;
}

static void PrintTable(string title, IEnumerable<(string Name, string Value)> rows)
{
    Console.WriteLine();
    foreach ((string name, string value) in rows)
    {
        string cleanValue = (string.IsNullOrWhiteSpace(value) ? "Немає даних" : value)
            .Replace('\r', ' ').Replace('\n', ' ').Trim();
        Console.WriteLine($"{name} = \"{cleanValue}\"");
    }
}

static (string Name, string Value)[] ParseStorageRows(string output)
{
    if (string.IsNullOrWhiteSpace(output))
        return [("Внутрішня пам'ять", "Немає даних")];

    string[] lines = output.Split('\n', StringSplitOptions.RemoveEmptyEntries).Skip(1).ToArray();
    List<(string Name, string Value)> rows = [];
    foreach (string line in lines)
    {
        string[] parts = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 4)
            continue;

        string mount = parts[^1].Contains("sdcard", StringComparison.OrdinalIgnoreCase) ? "SD-карта / спільне сховище" : "Внутрішня пам'ять";
        rows.Add((mount, $"Усього {parts[1]} | Зайнято {parts[2]} | Вільно {parts[3]} | Використано {parts[4]}"));
    }

    return rows.Count == 0
        ? [("Внутрішня пам'ять", "Немає даних")]
        : rows.Distinct().ToArray();
}

static string ParseNetworkSummary(string output)
{
    if (string.IsNullOrWhiteSpace(output))
        return "Немає даних";

    List<string> parts = [];
    foreach (Match match in Regex.Matches(output, @"\b(?:25[0-5]|2[0-4]\d|1?\d?\d)(?:\.(?:25[0-5]|2[0-4]\d|1?\d?\d)){3}\b"))
    {
        string ip = match.Value;
        if (!ip.StartsWith("127.") && !parts.Contains(ip, StringComparer.Ordinal))
            parts.Add(ip);
    }

    return parts.Count == 0 ? "Немає даних" : string.Join(", ", parts);
}

static string ReadLabeledValue(string output, params string[] labels)
{
    foreach (string label in labels)
    {
        Match match = Regex.Match(output, $@"{Regex.Escape(label)}\s*(.*)", RegexOptions.IgnoreCase);
        if (match.Success)
            return match.Groups[1].Value.Trim();
    }

    return "-";
}

static string ReadBatteryValue(string output, string key)
{
    Match match = Regex.Match(output, $@"(?m)^\s*{Regex.Escape(key)}:\s*(.+?)\s*$", RegexOptions.IgnoreCase);
    return match.Success ? match.Groups[1].Value.Trim() : "-";
}

static string ChargingStatusName(string status) => status switch
{
    "1" => "Unknown",
    "2" => "Заряджається",
    "3" => "Розряджається",
    "4" => "Не заряджається",
    "5" => "Повна",
    _ => status == "-" ? "Немає даних" : status
};

static string ValueOrUnknown(string? value)
{
    string clean = value?.Trim() ?? string.Empty;
    return clean.Length == 0 || clean == "unknown" ? "Немає даних" : clean;
}

static string FormatAppName(string processName)
{
    string packageName = processName.Split(':', 2)[0];
    string? processSuffix = processName.Contains(':') ? processName.Split(':', 2)[1] : null;

    string displayName = packageName switch
    {
        "com.zhiliaoapp.musically" => "TikTok",
        "org.mozilla.firefox" => "Mozilla Firefox",
        "com.android.chrome" => "Google Chrome",
        "com.facebook.katana" => "Facebook",
        "com.google.android.youtube" => "YouTube",
        "com.google.android.apps.photos" => "Google Photos",
        "com.google.android.gm" => "Gmail",
        "com.google.android.apps.messaging" => "Google Messages",
        "com.android.settings" => "Налаштування Android",
        "com.android.systemui" => "Системний інтерфейс Android",
        "com.sec.android.app.launcher" => "Головний екран Samsung",
        "com.samsung.android.calendar" => "Календар Samsung",
        "com.samsung.android.app.contacts" => "Контакти Samsung",
        "com.android.vending" => "Google Play Store",
        "com.google.android.gms" => "Сервіси Google Play",
        "com.android.phone" => "Телефон Android",
        "com.android.bluetooth" => "Bluetooth Android",
        "com.android.documentsui" => "Файли Android",
        "com.iMe.android" => "iMe Messenger",
        "com.ukrainealarm" => "Повітряна тривога",
        "com.stfalcon.ukrainealarm.map" => "Мапа повітряної тривоги",
        "com.truedevelopersstudio.automatictap.autoclicker" => "Auto Clicker",
        _ => ToReadableName(packageName.Split('.').Last())
    };

    string suffix = processSuffix is null ? string.Empty : $" (процес: {processSuffix})";
    return $"{displayName}{suffix} [{processName}]";
}

static string ToReadableName(string value)
{
    string spaced = Regex.Replace(value.Replace('_', ' '), "(?<=[a-z])(?=[A-Z])", " ");
    return System.Globalization.CultureInfo.GetCultureInfo("uk-UA").TextInfo.ToTitleCase(spaced);
}

static async Task<ProcessResult> RunAdbAsync(params string[] arguments)
{
    AdbResult result = await AdbClient.RunAsync(arguments);
    return new ProcessResult(result.Output, result.Error, result.ExitCode);
}

record ProcessResult(string Output, string Error, int ExitCode);
