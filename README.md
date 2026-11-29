# Windscribe Reset

Windows utility for signing out of Windscribe, clearing the local `NetControlPort` registry record, and relaunching the client.

## Features

- Signs out via `windscribe-cli logout off`
- Gracefully closes `Windscribe.exe` and waits for its IPC pipe to release
- Backs up and removes `HKCU\Software\Microsoft\Windows\CurrentVersion\NetControlPort`
- Relaunches `Windscribe.exe` safely without duplicate-instance errors

## Usage

- **GUI:** Run `WindscribeResetApp.exe` and click **شروع عملیات**.
- **CLI:** Run `WindscribeReset.bat` or `WindscribeReset.ps1`.

## Build

Requires Windows .NET Framework 4.x (`csc.exe`):

```bat
src\build.bat
```
