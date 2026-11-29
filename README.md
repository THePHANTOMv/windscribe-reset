# Windscribe Reset

![Platform](https://img.shields.io/badge/platform-Windows%2010%20%2F%2011-0078D6.svg)
![Runtime](https://img.shields.io/badge/runtime-.NET%20Framework%204.x-512BD4.svg)
![UI](https://img.shields.io/badge/UI-WPF-0A84FF.svg)
![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)
[![Release](https://github.com/THePHANTOMv/windscribe-reset/actions/workflows/release.yml/badge.svg)](https://github.com/THePHANTOMv/windscribe-reset/actions)
[![Latest Release](https://img.shields.io/github/v/release/THePHANTOMv/windscribe-reset?label=release&color=brightgreen)](https://github.com/THePHANTOMv/windscribe-reset/releases/latest)

A lightweight, self-contained Windows desktop utility and PowerShell tool for cleanly signing out of the Windscribe desktop client, clearing its local multi-account registry record with automatic backup, and relaunching the client without single-instance lock conflicts.

[English](#english) · [فارسی](#persian)

---

<h2 id="english">English</h2>

### Highlights & Capabilities

- **Automated 4-Stage Reset Pipeline:** Executes sign-out (`windscribe-cli logout off`), clean client termination, registry record cleanup, and safe client relaunch in one sequence.
- **IPC & Named-Pipe Synchronization:** Attempts graceful shutdown via `CloseMainWindow` before forced termination, then polls `\\.\pipe\` until Windscribe's UI IPC pipe clears—eliminating *"Windscribe is already running, but appears to not be responding"* startup dialogs.
- **Safe Registry Backup & Verification:** Exports a timestamped `.reg` backup to `backups/` prior to deleting `HKCU\Software\Microsoft\Windows\CurrentVersion\NetControlPort`, and verifies deletion afterward.
- **Bilingual Minimal WPF Interface:** Defaults to English (`EN`) with runtime switching to Persian (`FA` / RTL), collapsible execution details, and an embedded application icon requiring no external assets.
- **Zero External Dependencies:** Compiles directly with the built-in Windows .NET Framework 4.x compiler (`csc.exe`) and runs natively on Windows 10 and Windows 11.
- **Scriptable CLI Support:** Ships with `WindscribeReset.ps1` and `WindscribeReset.bat` supporting non-interactive flags (`-CheckOnly`, `-NoBackup`, `-NoLaunch`).

---

### Installation & Usage

#### 1. Pre-built Binary (Recommended)

Download `WindscribeResetApp.exe` (or `WindscribeReset-win-x64.zip`) from the [Releases](https://github.com/THePHANTOMv/windscribe-reset/releases/latest) page and run `WindscribeResetApp.exe`.

- Click **Reset Windscribe** to run the full reset sequence.
- Toggle **FA / EN** in the title bar to switch between English and Persian.
- Uncheck **Save registry backup** if you do not want a `.reg` backup saved before cleanup.
- Once Windscribe relaunches, you do not need to create a standard account with an email or password—go to **Sign Up** → **Hashed**, generate a random key (`↻`), click **Continue**, and complete the CAPTCHA to sign in.

#### 2. Command-Line / PowerShell

Double-click `WindscribeReset.bat`, or invoke `WindscribeReset.ps1` directly from PowerShell:

```powershell
# Standard run (sign out, close client, backup & delete key, relaunch)
.\WindscribeReset.ps1

# Inspect Windscribe path and registry state without making changes
.\WindscribeReset.ps1 -CheckOnly

# Skip saving a .reg backup
.\WindscribeReset.ps1 -NoBackup

# Do not relaunch Windscribe after cleanup
.\WindscribeReset.ps1 -NoLaunch
```

---

### Execution Flow

| Stage | Action | Details |
|---|---|---|
| **1. Sign Out** | `windscribe-cli.exe logout off` | Skips immediately if status is already `Logged out`; bounded by a 20s timeout. |
| **2. Client Shutdown** | `CloseMainWindow` + Pipe Drain | Closes `Windscribe.exe` gracefully (with forced fallback), terminates stray `windscribe-cli` processes, and waits for GUI pipes in `\\.\pipe\` to close. |
| **3. Registry Cleanup** | Backup & Delete `NetControlPort` | Exports `HKCU\Software\Microsoft\Windows\CurrentVersion\NetControlPort` to `backups/netcontrolport-YYYYMMDD-HHMMSS.reg`, deletes the key, and confirms removal. |
| **4. Relaunch** | Start `Windscribe.exe` | Brings an active window to the foreground or launches a clean instance once IPC pipes are clear. |

---

### Building from Source

No Visual Studio or external SDK is required. On Windows 10/11 with .NET Framework 4.x installed:

```bat
git clone https://github.com/THePHANTOMv/windscribe-reset.git
cd windscribe-reset
src\build.bat
```

The compiled binary is written to `WindscribeResetApp.exe` in the repository root.

---

### Repository Structure

```text
├── .github/workflows/
│   └── release.yml           # Automated Windows build and release pipeline
├── src/
│   ├── WindscribeResetApp.cs # WPF desktop application source (C#)
│   ├── app.ico               # Embedded Win32 and WPF application icon
│   └── build.bat             # Build script using .NET Framework csc.exe
├── WindscribeReset.ps1       # PowerShell automation script
├── WindscribeReset.bat       # Batch launcher for CLI execution
├── LICENSE                   # MIT License
└── README.md
```

---

### Scope & Limitations

- **Local Client State Only:** Removes only the local Windows registry entry under `HKCU`. It does not modify server-side account state, bypass CAPTCHAs, or alter Windscribe binaries.
- **Windows Only:** Built specifically for Windscribe Desktop on Windows 10 and Windows 11.

---

<div dir="rtl">

<h2 id="persian">فارسی</h2>

ابزاری سبک برای ویندوز جهت خروج خودکار از کلاینت دسکتاپ Windscribe، بکاپ‌گیری و پاک‌سازی رکورد محلی رجیستری و اجرای مجدد برنامه بدون بروز خطاهای تداخل نشست.

### ویژگی‌ها و قابلیت‌ها

- **فرآیند ۴ مرحله‌ای خودکار:** خروج از اکانت (`windscribe-cli logout off`)، بستن ایمن کلاینت، پاک‌سازی کلید رجیستری و اجرای مجدد `Windscribe.exe`.
- **همگام‌سازی IPC و Named Pipe:** ابتدا پنجره ویندسکرایب را به‌صورت ایمن می‌بندد و سپس تا آزادشدن کامل Pipe رابط کاربری در `\\.\pipe\` منتظر می‌ماند تا خطای *"Windscribe is already running, but appears to not be responding"* رخ ندهد.
- **بکاپ‌گیری امن و راستی‌آزمایی حذف:** پیش از حذف کلید `HKCU\Software\Microsoft\Windows\CurrentVersion\NetControlPort` یک نسخه پشتیبان `.reg` در پوشه `backups/` ذخیره کرده و حذف کلید را تایید می‌کند.
- **رابط کاربری دوزبانه WPF:** اجرای پیش‌فرض با زبان انگلیسی (`EN`) و امکان تغییر لحظه‌ای به فارسی (`FA` / راست‌به‌چپ)، همراه با بخش کشویی جزئیات و آیکون داخلی بدون نیاز به فایل جانبی.
- **بدون پیش‌نیاز خارجی:** کامپایل مستقیم با کامپایلر داخلی ویندوز (`.NET Framework 4.x`) و اجرای بومی روی ویندوز ۱۰ و ۱۱.
- **پشتیبانی از خط فرمان:** همراه با اسکریپت‌های `WindscribeReset.ps1` و `WindscribeReset.bat` و پارامترهای `-CheckOnly`، `-NoBackup` و `-NoLaunch`.

### نحوه استفاده

۱. فایل `WindscribeResetApp.exe` (یا آرشیو `WindscribeReset-win-x64.zip`) را از بخش [Releases](https://github.com/THePHANTOMv/windscribe-reset/releases/latest) دانلود و اجرا کنید.
۲. روی **Reset Windscribe** (یا در حالت فارسی **شروع عملیات**) کلیک کنید.
۳. پس از باز شدن مجدد Windscribe، نیازی به ساخت اکانت عادی با ایمیل و رمز عبور نیست؛ وارد بخش **Sign Up** ← **Hashed** شوید، یک کلید تصادفی (`↻`) بسازید، **Continue** را بزنید و با تکمیل کپچا وارد شوید.
۴. برای استفاده در ترمینال می‌توانید فایل `WindscribeReset.bat` را اجرا کنید یا از دستور زیر استفاده کنید:

</div>

```powershell
.\WindscribeReset.ps1
```

<div dir="rtl">

### کامپایل از سورس

</div>

```bat
git clone https://github.com/THePHANTOMv/windscribe-reset.git
cd windscribe-reset
src\build.bat
```

<div dir="rtl">

### محدودیت‌ها و لایسنس

- این ابزار تنها رکورد محلی زیر شاخه `HKCU` را پاک‌سازی می‌کند و هیچ تغییری در وضعیت سمت سرور یا فایل‌های اجرایی Windscribe ایجاد نمی‌کند.
- تحت لایسنس [MIT](LICENSE) منتشر شده است.

</div>
