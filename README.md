# Phone Control

Windows desktop utility for managing an Android phone connected over USB. The app uses ADB/Fastboot and Scrcpy for device access, file management, screenshots, screen/camera preview, and reboot actions.

## Requirements

- Windows x64
- .NET 10 SDK to build the application
- USB debugging enabled and authorized on the phone for ADB features
- Android SDK Platform-Tools are included in `platform-tools/`
- Scrcpy is an external dependency and is not included in this repository. Download the Windows x64 release from the official Scrcpy releases page and extract its contents into `scrcpy/` for the installer to package it.
- Inno Setup 6 to build the installer

## Build the application

From the repository root:

```powershell
dotnet publish .\ConsoleApp1\ConsoleApp1.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

The executable is created at:

`ConsoleApp1\bin\Release\net10.0-windows\win-x64\publish\PhoneControl.exe`

## Build the installer

After publishing and placing Scrcpy files in `scrcpy/`, run:

```powershell
& "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe" .\installer\PhoneControl.iss
```

The installer is written to `installer\Output\PhoneControl-Setup.exe`. It installs the app, Scrcpy and Android Platform-Tools, and creates Start menu and desktop shortcuts.

If Scrcpy is extracted elsewhere, override the source directory when compiling:

```powershell
& "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe" "/DScrcpyDir=C:\path\to\scrcpy" .\installer\PhoneControl.iss
```

## Notes

- USB debugging must be authorized on the phone for ADB operations.
- Fastboot operations that unlock, flash or erase partitions are intentionally not provided.
- Shutting down the phone requires an explicit `y` confirmation.
- The included Android Platform-Tools retain their upstream `NOTICE.txt`. Scrcpy is distributed separately; follow its upstream licensing and release terms when obtaining or redistributing it.
