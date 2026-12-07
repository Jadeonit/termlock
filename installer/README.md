# Installer

TermLock installs per user. No administrator rights, no service, no driver.

## Install from a release zip

1. Extract the zip anywhere.
2. Run:

   ```powershell
   powershell -ExecutionPolicy Bypass -File .\install.ps1
   ```

   If PowerShell blocks the script, the command above bypasses the policy for
   this one run only.

The script:

- stops a running TermLock;
- copies the app to `%LOCALAPPDATA%\Programs\TermLock`;
- creates a Start Menu shortcut and a Desktop shortcut;
- adds the autostart entry in `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`;
- starts the tray app.

Options:

```powershell
.\install.ps1 -NoDesktopShortcut
.\install.ps1 -NoAutostart
.\install.ps1 -NoStart
.\install.ps1 -Source "C:\path\to\published\folder"
```

## Uninstall

```powershell
powershell -ExecutionPolicy Bypass -File .\uninstall.ps1
```

This stops TermLock, removes autostart and both shortcuts, and deletes
`%LOCALAPPDATA%\Programs\TermLock`.

User data lives in `%APPDATA%\TermLock` (config, logs) and is kept by default.
To remove it too:

```powershell
.\uninstall.ps1 -PurgeData
```

## Which build?

| Zip | Needs .NET 9 Desktop Runtime | Size |
|---|---|---|
| `termlock-win-x64-selfcontained.zip` | no | large |
| `termlock-win-x64-framework.zip` | yes | small |

If unsure, take the self-contained build.

## Manual install

The app is portable. You can skip the installer and run `TermLock.exe` from any
folder. Then use the tray menu:

- `Set profile...` — name, device, passphrase;
- `Lock behavior...` — audio, microphone, Caps trigger, countdown;
- `Notifications...` — ntfy and fail action.

`TermLock.exe --install` adds autostart; `--uninstall` removes it.
