using System.ComponentModel;
using System.Diagnostics;

internal static class ScrcpyLauncher
{
    public static void Launch()
    {
        string? executablePath = FindScrcpy();
        if (executablePath is null)
        {
            Console.WriteLine("scrcpy не знайдено. Перевстановіть програму з інсталятора або перевірте папку Downloads\\scrcpy-win64-v5.0.1.");
            return;
        }

        try
        {
            Process.Start(CreateStartInfo(executablePath));
            Console.WriteLine("Відкриється вікно трансляції екрана. Розблокуйте телефон і підтвердьте USB debugging, якщо з'явиться запит.");
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
            Console.WriteLine($"Не вдалося запустити scrcpy: {ex.Message}");
        }
    }

    public static bool LaunchCamera(string facing, out string message)
    {
        string? executablePath = FindScrcpy();
        if (executablePath is null)
        {
            message = "scrcpy не знайдено. Перевстановіть програму з інсталятора або перевірте папку Downloads\\scrcpy-win64-v5.0.1.";
            return false;
        }

        try
        {
            ProcessStartInfo startInfo = CreateStartInfo(executablePath);
            startInfo.ArgumentList.Add("--video-source=camera");
            startInfo.ArgumentList.Add($"--camera-facing={facing}");
            Process.Start(startInfo);
            message = "Попередній перегляд запущено. Якщо з'явиться запит, дозвольте USB debugging на телефоні.";
            return true;
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException)
        {
            message = $"Не вдалося запустити перегляд камери: {exception.Message}";
            return false;
        }
    }

    private static string? FindScrcpy()
    {
        string userDownloads = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "Downloads");

        string[] candidates =
        [
            Path.Combine(AppContext.BaseDirectory, "scrcpy", "scrcpy.exe"),
            Path.Combine(userDownloads, "scrcpy-win64-v5.0.1", "scrcpy.exe")
        ];

        return candidates.FirstOrDefault(File.Exists);
    }

    private static ProcessStartInfo CreateStartInfo(string executablePath) => new()
    {
        FileName = executablePath,
        WorkingDirectory = Path.GetDirectoryName(executablePath)!,
        UseShellExecute = false,
        CreateNoWindow = true
    };
}
