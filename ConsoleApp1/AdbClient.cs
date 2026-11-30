using System.Diagnostics;

internal sealed record AdbResult(string Output, string Error, int ExitCode);

internal static class AdbClient
{
    public static string FindAdb()
    {
        string? androidHome = Environment.GetEnvironmentVariable("ANDROID_HOME");
        string? androidSdkRoot = Environment.GetEnvironmentVariable("ANDROID_SDK_ROOT");
        string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);

        string[] candidates =
        [
            Path.Combine(AppContext.BaseDirectory, "platform-tools", "adb.exe"),
            Path.Combine(AppContext.BaseDirectory, "scrcpy", "adb.exe"),
            Path.Combine(userProfile, "Downloads", "platform-tools", "adb.exe"),
            Path.Combine(userProfile, "Downloads", "scrcpy-win64-v5.0.1", "adb.exe"),
            Path.Combine(androidHome ?? string.Empty, "platform-tools", "adb.exe"),
            Path.Combine(androidSdkRoot ?? string.Empty, "platform-tools", "adb.exe"),
            Path.Combine(localAppData, "Android", "Sdk", "platform-tools", "adb.exe"),
            Path.Combine(programFilesX86, "Android", "android-sdk", "platform-tools", "adb.exe")
        ];

        return candidates.FirstOrDefault(File.Exists) ?? "adb";
    }

    public static string FindFastboot()
    {
        string? androidHome = Environment.GetEnvironmentVariable("ANDROID_HOME");
        string? androidSdkRoot = Environment.GetEnvironmentVariable("ANDROID_SDK_ROOT");
        string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);

        string[] candidates =
        [
            Path.Combine(AppContext.BaseDirectory, "platform-tools", "fastboot.exe"),
            Path.Combine(AppContext.BaseDirectory, "scrcpy", "fastboot.exe"),
            Path.Combine(userProfile, "Downloads", "platform-tools", "fastboot.exe"),
            Path.Combine(androidHome ?? string.Empty, "platform-tools", "fastboot.exe"),
            Path.Combine(androidSdkRoot ?? string.Empty, "platform-tools", "fastboot.exe"),
            Path.Combine(localAppData, "Android", "Sdk", "platform-tools", "fastboot.exe"),
            Path.Combine(programFilesX86, "Android", "android-sdk", "platform-tools", "fastboot.exe")
        ];

        return candidates.FirstOrDefault(File.Exists) ?? "fastboot";
    }

    public static async Task<AdbResult> RunAsync(params string[] arguments)
    {
        using Process process = new();
        process.StartInfo = new ProcessStartInfo
        {
            FileName = FindAdb(),
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        foreach (string argument in arguments)
            process.StartInfo.ArgumentList.Add(argument);

        process.Start();
        Task<string> outputTask = process.StandardOutput.ReadToEndAsync();
        Task<string> errorTask = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();

        return new AdbResult(await outputTask, await errorTask, process.ExitCode);
    }

    public static async Task<AdbResult> RunOnDeviceAsync(string serial, params string[] arguments)
    {
        string[] deviceArguments = ["-s", serial, .. arguments];
        return await RunAsync(deviceArguments);
    }

    public static string QuoteRemote(string value) => "'" + value.Replace("'", "'\\''", StringComparison.Ordinal) + "'";
}
