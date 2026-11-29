# Windscribe Reset

[English](#english) · [فارسی](#persian)

---

<h2 id="english">English</h2>

A lightweight Windows desktop utility (and PowerShell script) that automates resetting a local Windscribe session in one click.

### What it does

1. **Signs out** of the active Windscribe account using `windscribe-cli.exe logout off`.
2. **Closes the client cleanly** (`CloseMainWindow`, with a fallback termination) and waits until Windscribe's GUI named pipe is released to prevent *"Windscribe is already running, but appears to not be responding"* errors on relaunch.
3. **Backs up and removes** the local multi-account detection registry key (`HKCU\Software\Microsoft\Windows\CurrentVersion\NetControlPort`) — saving a timestamped `.reg` backup under `backups/` unless disabled.
4. **Relaunches `Windscribe.exe`** cleanly so you can sign in with another account.

### Requirements

- Windows 10 / 11
- Windscribe Desktop for Windows installed
- .NET Framework 4.x (pre-installed on Windows)

### Usage

- **GUI:** Run `WindscribeResetApp.exe` and click **Reset Windscribe**. Use the top **FA / EN** button to switch between English (default) and Persian.
- **CLI:** Double-click `WindscribeReset.bat` or run `.\WindscribeReset.ps1` in PowerShell.

Optional PowerShell flags:

```powershell
.\WindscribeReset.ps1 -CheckOnly   # Check installation and registry state without making changes
.\WindscribeReset.ps1 -NoBackup    # Skip saving a .reg backup before deleting the key
.\WindscribeReset.ps1 -NoLaunch    # Do not relaunch Windscribe after cleanup
```

### Build from source

Compiles with the built-in .NET Framework 4.x C# compiler (`csc.exe`), no Visual Studio or external SDK required:

```bat
src\build.bat
```

### Project layout

```text
├── WindscribeResetApp.exe    # Standalone WPF GUI executable
├── WindscribeReset.bat       # One-click CLI launcher
├── WindscribeReset.ps1       # Core PowerShell automation script
└── src/
    ├── WindscribeResetApp.cs # C# / WPF application source
    ├── app.ico               # Application icon
    └── build.bat             # Build script
```

---

<div dir="rtl">

<h2 id="persian">فارسی</h2>

ابزاری سبک برای ویندوز (دارای نسخه گرافیکی و اسکریپت PowerShell) جهت ریست خودکار نشست محلی Windscribe با یک کلیک.

### این برنامه چه کاری انجام می‌دهد؟

۱. **خروج از اکانت فعلی** با استفاده از دستور رسمی `windscribe-cli.exe logout off`.
۲. **بستن ایمن کلاینت** (`CloseMainWindow` و در صورت نیاز بستن کامل پروسه) و انتظار تا آزادشدن Named Pipe رابط کاربری جهت جلوگیری از خطای *"Windscribe is already running, but appears to not be responding"* هنگام اجرای مجدد.
۳. **پشتیبان‌گیری و حذف کلید رجیستری** مربوط به تشخیص چنداکانته (`HKCU\Software\Microsoft\Windows\CurrentVersion\NetControlPort`) به همراه ذخیره فایل `.reg` در پوشه `backups/`.
۴. **اجرای مجدد `Windscribe.exe`** به‌صورت تمیز تا آماده ورود به اکانت جدید باشد.

### پیش‌نیازها

- ویندوز ۱۰ یا ۱۱
- نصب‌بودن کلاینت دسکتاپ Windscribe
- ‏.NET Framework 4.x (به‌صورت پیش‌فرض روی ویندوز نصب است)

### نحوه استفاده

- **نسخه گرافیکی:** فایل `WindscribeResetApp.exe` را اجرا کرده و روی **Reset Windscribe** (یا در حالت فارسی **شروع عملیات**) کلیک کنید. با دکمه **FA / EN** در بالای پنجره می‌توانید زبان برنامه را بین انگلیسی (پیش‌فرض) و فارسی تغییر دهید.
- **نسخه خط فرمان:** فایل `WindscribeReset.bat` را اجرا کنید یا اسکریپت `.\WindscribeReset.ps1` را در PowerShell صدا بزنید.

### کامپایل از سورس

برای ساخت مجدد فایل اجرایی بدون نیاز به Visual Studio کافیست اسکریپت زیر را اجرا کنید:

```bat
src\build.bat
```

</div>
