using System.Diagnostics;

internal static class FastbootMenu
{
    public static async Task RunAsync()
    {
        while (true)
        {
            Console.WriteLine("=== Fastboot ===");
            Console.WriteLine("1. Перевірити підключення Fastboot");
            Console.WriteLine("2. Перезавантажити телефон у bootloader (через ADB)");
            Console.WriteLine("3. Перезавантажити телефон у систему");
            Console.WriteLine("4. Перезавантажити телефон у recovery");
            Console.WriteLine("Розблокування, прошивання та стирання розділів недоступні.");
            Console.WriteLine("Такі дії можуть стерти дані або пошкодити пристрій.");
            Console.WriteLine("0. Назад");
            Console.Write("Виберіть дію: ");

            string? choice = Console.ReadLine()?.Trim();
            Console.WriteLine();

            if (choice == "0")
                return;

            switch (choice)
            {
                case "1":
                    await ShowFastbootDevicesAsync();
                    break;
                case "2":
                    await RebootToBootloaderAsync();
                    break;
                case "3":
                    await RebootFastbootDeviceAsync("Телефон перезавантажиться у звичайну систему.", "reboot");
                    break;
                case "4":
                    await RebootFastbootDeviceAsync("Телефон перезавантажиться у recovery.", "reboot", "recovery");
                    break;
                default:
                    Console.WriteLine("Невірний вибір.");
                    break;
            }

            Console.WriteLine();
        }
    }

    private static async Task ShowFastbootDevicesAsync()
    {
        AdbResult result = await RunFastbootAsync("devices", "-l");
        if (result.ExitCode != 0)
        {
            PrintFailure("Не вдалося перевірити Fastboot-пристрої", result);
            return;
        }

        List<string> devices = ParseDevices(result.Output);
        if (devices.Count == 0)
        {
            Console.WriteLine("Fastboot-пристроїв не знайдено.");
            Console.WriteLine("Перевірте USB-кабель і режим bootloader на телефоні.");
            return;
        }

        Console.WriteLine("Знайдені Fastboot-пристрої:");
        foreach (string device in devices)
            Console.WriteLine($"  {device}");
    }

    private static async Task RebootToBootloaderAsync()
    {
        AdbResult result = await AdbClient.RunAsync("devices", "-l");
        if (result.ExitCode != 0)
        {
            PrintFailure("Не вдалося перевірити ADB-пристрої", result);
            return;
        }

        List<string> devices = ParseAdbDevices(result.Output);
        if (devices.Count == 0)
        {
            Console.WriteLine("Не знайдено авторизованого ADB-пристрою. Увімкніть налагодження USB та підтвердьте запит на телефоні.");
            return;
        }

        string? serial = SelectDevice(devices, "ADB");
        if (serial is null)
            return;

        if (!Confirm("Телефон перезавантажиться у bootloader. Продовжити?"))
        {
            Console.WriteLine("Скасовано.");
            return;
        }

        result = await AdbClient.RunOnDeviceAsync(serial, "reboot", "bootloader");
        if (result.ExitCode == 0)
            Console.WriteLine("Команду на перезавантаження надіслано.");
        else
            PrintFailure("Не вдалося перейти в bootloader", result);
    }

    private static async Task RebootFastbootDeviceAsync(string message, params string[] command)
    {
        AdbResult scan = await RunFastbootAsync("devices");
        if (scan.ExitCode != 0)
        {
            PrintFailure("Не вдалося перевірити Fastboot-пристрої", scan);
            return;
        }

        List<string> devices = ParseDevices(scan.Output);
        if (devices.Count == 0)
        {
            Console.WriteLine("Fastboot-пристроїв не знайдено. Спочатку введіть телефон у bootloader.");
            return;
        }

        string? serial = SelectDevice(devices, "Fastboot");
        if (serial is null)
            return;

        if (!Confirm(message + " Продовжити?"))
        {
            Console.WriteLine("Скасовано.");
            return;
        }

        string[] arguments = ["-s", serial, .. command];
        AdbResult result = await RunFastbootAsync(arguments);
        if (result.ExitCode == 0)
            Console.WriteLine("Команду на перезавантаження надіслано.");
        else
            PrintFailure("Не вдалося перезавантажити пристрій", result);
    }

    private static async Task<AdbResult> RunFastbootAsync(params string[] arguments)
    {
        using Process process = new();
        process.StartInfo = new ProcessStartInfo
        {
            FileName = AdbClient.FindFastboot(),
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        foreach (string argument in arguments)
            process.StartInfo.ArgumentList.Add(argument);

        try
        {
            process.Start();
            Task<string> outputTask = process.StandardOutput.ReadToEndAsync();
            Task<string> errorTask = process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync();
            return new AdbResult(await outputTask, await errorTask, process.ExitCode);
        }
        catch (System.ComponentModel.Win32Exception exception)
        {
            return new AdbResult(string.Empty, exception.Message, -1);
        }
    }

    private static List<string> ParseDevices(string output) => output
        .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Select(line => line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        .Where(parts => parts.Length > 0)
        .Select(parts => parts[0])
        .ToList();

    private static List<string> ParseAdbDevices(string output) => output
        .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Select(line => line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        .Where(parts => parts.Length > 1 && parts[1] == "device")
        .Select(parts => parts[0])
        .ToList();

    private static string? SelectDevice(IReadOnlyList<string> devices, string label)
    {
        if (devices.Count == 1)
            return devices[0];

        Console.WriteLine($"Знайдено {label}-пристрої:");
        for (int index = 0; index < devices.Count; index++)
            Console.WriteLine($"{index + 1}. {devices[index]}");

        Console.Write("Виберіть номер пристрою: ");
        string? input = Console.ReadLine()?.Trim();
        if (int.TryParse(input, out int selection) && selection >= 1 && selection <= devices.Count)
            return devices[selection - 1];

        Console.WriteLine("Невірний номер пристрою.");
        return null;
    }

    private static bool Confirm(string message)
    {
        Console.Write($"{message} (введіть ТАК для підтвердження): ");
        return string.Equals(Console.ReadLine()?.Trim(), "ТАК", StringComparison.OrdinalIgnoreCase);
    }

    private static void PrintFailure(string message, AdbResult result)
    {
        Console.WriteLine($"{message} (код {result.ExitCode}).");
        string details = string.Join(Environment.NewLine, new[] { result.Output, result.Error }
            .Where(text => !string.IsNullOrWhiteSpace(text)));
        if (details.Length > 0)
            Console.WriteLine(details.Trim());
    }
}
