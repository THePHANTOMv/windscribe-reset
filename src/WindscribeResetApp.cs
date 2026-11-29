using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.ServiceProcess;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Win32;
using Path = System.IO.Path;

namespace WindscribeReset
{
    public class CommandResult
    {
        public int ExitCode;
        public string Output;
        public string Error;
        public bool TimedOut;
    }

    public class AppMain
    {
        [STAThread]
        public static void Main()
        {
            try
            {
                Application app = new Application();
                app.DispatcherUnhandledException += delegate(object s, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e) {
                    MessageBox.Show(e.Exception.Message, "خطا", MessageBoxButton.OK, MessageBoxImage.Error);
                    e.Handled = true;
                };
                MainWindow win = new MainWindow();
                app.Run(win);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "خطا", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    public class MainWindow : Window
    {
        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        private static readonly Color ColGreen = Color.FromRgb(16, 185, 129);
        private static readonly Color ColAmber = Color.FromRgb(245, 158, 11);
        private static readonly Color ColRed = Color.FromRgb(244, 63, 94);
        private static readonly Color ColMuted = Color.FromRgb(148, 163, 184);
        private static readonly Color ColText = Color.FromRgb(226, 232, 240);

        private Border titleBar;
        private Button btnMin;
        private Button btnClose;
        private Button btnRefresh;

        private Ellipse dotAccount;
        private TextBlock txtAccountStatus;
        private Ellipse dotRegistry;
        private TextBlock txtRegistryStatus;

        private Button btnStart;
        private TextBlock txtStartLabel;
        private ProgressBar pbMain;
        private TextBlock txtStepStatus;

        private CheckBox chkBackup;
        private Button btnOpenBackups;
        private Button btnToggleLogs;
        private Border logPanel;
        private RichTextBox rtbLog;

        private string windscribeDir = null;
        private string cliPath = null;
        private string guiPath = null;
        private string appDir = null;
        private string repoDir = null;
        private string cleanerScriptPath = null;
        private bool isWorking = false;
        private bool isRefreshing = false;
        private bool logsVisible = false;

        private const string XamlLayout = @"
<Grid xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
      xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
    <Grid.Resources>
        <Style TargetType='Button' x:Key='WinBtn'>
            <Setter Property='Background' Value='Transparent'/>
            <Setter Property='Foreground' Value='#64748B'/>
            <Setter Property='Width' Value='30'/>
            <Setter Property='Height' Value='28'/>
            <Setter Property='BorderThickness' Value='0'/>
            <Setter Property='Cursor' Value='Hand'/>
            <Setter Property='Template'>
                <Setter.Value>
                    <ControlTemplate TargetType='Button'>
                        <Border x:Name='bd' Background='{TemplateBinding Background}' CornerRadius='6'>
                            <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
                        </Border>
                        <ControlTemplate.Triggers>
                            <Trigger Property='IsMouseOver' Value='True'>
                                <Setter TargetName='bd' Property='Background' Value='#1E293B'/>
                                <Setter Property='Foreground' Value='#F8FAFC'/>
                            </Trigger>
                        </ControlTemplate.Triggers>
                    </ControlTemplate>
                </Setter.Value>
            </Setter>
        </Style>

        <Style TargetType='Button' x:Key='CloseBtn'>
            <Setter Property='Background' Value='Transparent'/>
            <Setter Property='Foreground' Value='#64748B'/>
            <Setter Property='Width' Value='30'/>
            <Setter Property='Height' Value='28'/>
            <Setter Property='BorderThickness' Value='0'/>
            <Setter Property='Cursor' Value='Hand'/>
            <Setter Property='Template'>
                <Setter.Value>
                    <ControlTemplate TargetType='Button'>
                        <Border x:Name='bd' Background='{TemplateBinding Background}' CornerRadius='6'>
                            <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
                        </Border>
                        <ControlTemplate.Triggers>
                            <Trigger Property='IsMouseOver' Value='True'>
                                <Setter TargetName='bd' Property='Background' Value='#E11D48'/>
                                <Setter Property='Foreground' Value='#FFFFFF'/>
                            </Trigger>
                        </ControlTemplate.Triggers>
                    </ControlTemplate>
                </Setter.Value>
            </Setter>
        </Style>

        <Style TargetType='Button' x:Key='PrimaryBtn'>
            <Setter Property='Foreground' Value='#052E16'/>
            <Setter Property='Cursor' Value='Hand'/>
            <Setter Property='Template'>
                <Setter.Value>
                    <ControlTemplate TargetType='Button'>
                        <Border x:Name='bd' Background='#10B981' CornerRadius='10' Height='44'>
                            <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
                        </Border>
                        <ControlTemplate.Triggers>
                            <Trigger Property='IsMouseOver' Value='True'>
                                <Setter TargetName='bd' Property='Background' Value='#34D399'/>
                            </Trigger>
                            <Trigger Property='IsPressed' Value='True'>
                                <Setter TargetName='bd' Property='Background' Value='#059669'/>
                            </Trigger>
                            <Trigger Property='IsEnabled' Value='False'>
                                <Setter TargetName='bd' Property='Opacity' Value='0.45'/>
                            </Trigger>
                        </ControlTemplate.Triggers>
                    </ControlTemplate>
                </Setter.Value>
            </Setter>
        </Style>

        <Style TargetType='Button' x:Key='TextLink'>
            <Setter Property='Background' Value='Transparent'/>
            <Setter Property='Foreground' Value='#94A3B8'/>
            <Setter Property='BorderThickness' Value='0'/>
            <Setter Property='Padding' Value='4,2'/>
            <Setter Property='FontSize' Value='11.5'/>
            <Setter Property='Cursor' Value='Hand'/>
            <Setter Property='Template'>
                <Setter.Value>
                    <ControlTemplate TargetType='Button'>
                        <Border Background='Transparent' Padding='{TemplateBinding Padding}'>
                            <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
                        </Border>
                        <ControlTemplate.Triggers>
                            <Trigger Property='IsMouseOver' Value='True'>
                                <Setter Property='Foreground' Value='#F8FAFC'/>
                            </Trigger>
                        </ControlTemplate.Triggers>
                    </ControlTemplate>
                </Setter.Value>
            </Setter>
        </Style>

        <Style TargetType='CheckBox' x:Key='MinimalCheck'>
            <Setter Property='Foreground' Value='#94A3B8'/>
            <Setter Property='FontSize' Value='11.5'/>
            <Setter Property='Cursor' Value='Hand'/>
            <Setter Property='Template'>
                <Setter.Value>
                    <ControlTemplate TargetType='CheckBox'>
                        <StackPanel Orientation='Horizontal'>
                            <Border x:Name='box' Width='16' Height='16' CornerRadius='4'
                                    Background='#161B26' BorderBrush='#334155' BorderThickness='1.5'
                                    VerticalAlignment='Center'>
                                <Path x:Name='chk' Data='M 3,8 L 6.5,11.5 L 13,4.5' Stroke='#052E16'
                                      StrokeThickness='2.2' StrokeStartLineCap='Round' StrokeEndLineCap='Round'
                                      Visibility='Collapsed'/>
                            </Border>
                            <ContentPresenter Margin='7,0,0,0' VerticalAlignment='Center'/>
                        </StackPanel>
                        <ControlTemplate.Triggers>
                            <Trigger Property='IsChecked' Value='True'>
                                <Setter TargetName='box' Property='Background' Value='#10B981'/>
                                <Setter TargetName='box' Property='BorderBrush' Value='#10B981'/>
                                <Setter TargetName='chk' Property='Visibility' Value='Visible'/>
                                <Setter Property='Foreground' Value='#CBD5E1'/>
                            </Trigger>
                        </ControlTemplate.Triggers>
                    </ControlTemplate>
                </Setter.Value>
            </Setter>
        </Style>

        <Style TargetType='ProgressBar' x:Key='CleanProgress'>
            <Setter Property='Template'>
                <Setter.Value>
                    <ControlTemplate TargetType='ProgressBar'>
                        <Grid>
                            <Border Name='PART_Track' CornerRadius='3' Background='#1E293B'/>
                            <Border Name='PART_Indicator' CornerRadius='3' HorizontalAlignment='Left' Background='#10B981'/>
                        </Grid>
                    </ControlTemplate>
                </Setter.Value>
            </Setter>
        </Style>
    </Grid.Resources>

    <Border CornerRadius='12' Background='#0F131B' BorderBrush='#1E2634' BorderThickness='1'
            TextElement.FontFamily='Yekan Bakh FaNum, Yekan Bakh, IRANSansX, Segoe UI, Tahoma'
            TextElement.FontWeight='Bold'>
        <Grid FlowDirection='RightToLeft'>
            <Grid.RowDefinitions>
                <RowDefinition Height='46'/>
                <RowDefinition Height='Auto'/>
                <RowDefinition Height='Auto'/>
                <RowDefinition Height='Auto'/>
                <RowDefinition Height='*'/>
            </Grid.RowDefinitions>

            <!-- Title Bar -->
            <Border x:Name='TitleBar' Grid.Row='0' Background='Transparent' Padding='16,0,12,0'>
                <Grid>
                    <StackPanel Orientation='Horizontal' VerticalAlignment='Center'>
                        <Path Data='M12,2 L4,5.5 V11.5 C4,16.5 7.4,21 12,22.5 C16.6,21 20,16.5 20,11.5 V5.5 L12,2 Z'
                              Fill='#10B981' Width='16' Height='16' Stretch='Uniform' Margin='0,0,8,0'/>
                        <TextBlock Text='ریست ویندسکرایب' FontSize='14' Foreground='#F1F5F9' VerticalAlignment='Center'/>
                    </StackPanel>

                    <StackPanel Orientation='Horizontal' HorizontalAlignment='Right' VerticalAlignment='Center' FlowDirection='LeftToRight'>
                        <Button x:Name='BtnClose' Style='{StaticResource CloseBtn}' Content='✕' FontSize='11'/>
                        <Button x:Name='BtnMin' Style='{StaticResource WinBtn}' Content='─' FontSize='11' Margin='2,0'/>
                    </StackPanel>
                </Grid>
            </Border>

            <!-- Compact Status Card -->
            <Border Grid.Row='1' Margin='16,4,16,14' Background='#151A25' BorderBrush='#1F2937' BorderThickness='1' CornerRadius='10' Padding='14,12'>
                <Grid>
                    <Grid.RowDefinitions>
                        <RowDefinition Height='Auto'/>
                        <RowDefinition Height='8'/>
                        <RowDefinition Height='Auto'/>
                    </Grid.RowDefinitions>
                    <Grid.ColumnDefinitions>
                        <ColumnDefinition Width='*'/>
                        <ColumnDefinition Width='Auto'/>
                    </Grid.ColumnDefinitions>

                    <StackPanel Grid.Row='0' Grid.Column='0' Orientation='Horizontal' VerticalAlignment='Center'>
                        <Ellipse x:Name='DotAccount' Width='8' Height='8' Fill='#64748B' Margin='0,0,8,0'/>
                        <TextBlock Text='اکانت:' FontSize='12' Foreground='#94A3B8' Margin='0,0,6,0'/>
                        <TextBlock x:Name='TxtAccountStatus' Text='در حال بررسی...' FontSize='12' Foreground='#E2E8F0' TextTrimming='CharacterEllipsis'/>
                    </StackPanel>

                    <Button x:Name='BtnRefresh' Grid.Row='0' Grid.Column='1' Style='{StaticResource WinBtn}' Content='↻' FontSize='14' ToolTip='بروزرسانی'/>

                    <StackPanel Grid.Row='2' Grid.Column='0' Grid.ColumnSpan='2' Orientation='Horizontal' VerticalAlignment='Center'>
                        <Ellipse x:Name='DotRegistry' Width='8' Height='8' Fill='#64748B' Margin='0,0,8,0'/>
                        <TextBlock Text='وضعیت رجیستری:' FontSize='12' Foreground='#94A3B8' Margin='0,0,6,0'/>
                        <TextBlock x:Name='TxtRegistryStatus' Text='در حال بررسی...' FontSize='12' Foreground='#E2E8F0'/>
                    </StackPanel>
                </Grid>
            </Border>

            <!-- Primary Action + Thin Progress -->
            <StackPanel Grid.Row='2' Margin='16,0,16,12'>
                <Button x:Name='BtnStart' Style='{StaticResource PrimaryBtn}'>
                    <TextBlock x:Name='TxtStartLabel' Text='شروع عملیات' FontSize='14'/>
                </Button>

                <ProgressBar x:Name='PbMain' Style='{StaticResource CleanProgress}' Height='4' Value='0' Maximum='100' Margin='0,12,0,6' FlowDirection='LeftToRight'/>
                <TextBlock x:Name='TxtStepStatus' Text='آماده' FontSize='11.5' Foreground='#94A3B8' HorizontalAlignment='Center'/>
            </StackPanel>

            <!-- Footer Options -->
            <Grid Grid.Row='3' Margin='16,0,16,14'>
                <CheckBox x:Name='ChkBackup' Style='{StaticResource MinimalCheck}' IsChecked='True' Content='ذخیره بکاپ رجیستری' HorizontalAlignment='Left' VerticalAlignment='Center'/>
                <StackPanel Orientation='Horizontal' HorizontalAlignment='Right' VerticalAlignment='Center'>
                    <Button x:Name='BtnOpenBackups' Style='{StaticResource TextLink}' Content='پوشه بکاپ' Margin='0,0,10,0'/>
                    <Button x:Name='BtnToggleLogs' Style='{StaticResource TextLink}' Content='جزئیات'/>
                </StackPanel>
            </Grid>

            <!-- Collapsible Minimal Logs -->
            <Border x:Name='LogPanel' Grid.Row='4' Margin='16,0,16,16' Background='#0A0D13' BorderBrush='#1E2634' BorderThickness='1' CornerRadius='8' Padding='10' Visibility='Collapsed'>
                <RichTextBox x:Name='RtbLog' Background='Transparent' Foreground='#CBD5E1'
                             BorderThickness='0' IsReadOnly='True' VerticalScrollBarVisibility='Auto'
                             FontFamily='Yekan Bakh FaNum, Yekan Bakh, Consolas, Tahoma' FontWeight='Bold' FontSize='11.5'
                             FlowDirection='LeftToRight'>
                    <FlowDocument PagePadding='0' LineHeight='18'/>
                </RichTextBox>
            </Border>
        </Grid>
    </Border>
</Grid>";

        public MainWindow()
        {
            this.Title = "Windscribe Reset";
            this.Width = 440;
            this.Height = 315;
            this.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            this.WindowStyle = WindowStyle.None;
            this.AllowsTransparency = true;
            this.Background = Brushes.Transparent;
            this.ResizeMode = ResizeMode.NoResize;

            try
            {
                string iconPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "src", "app.ico");
                if (!File.Exists(iconPath))
                    iconPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "app.ico");
                if (File.Exists(iconPath))
                    this.Icon = new System.Windows.Media.Imaging.BitmapImage(new Uri(iconPath));
            }
            catch { }

            FrameworkElement root = (FrameworkElement)XamlReader.Parse(XamlLayout);
            this.Content = root;

            BindControls(root);
            WireEvents();

            this.Loaded += delegate { TriggerRefresh(); };
        }

        private void BindControls(FrameworkElement root)
        {
            titleBar = (Border)root.FindName("TitleBar");
            btnMin = (Button)root.FindName("BtnMin");
            btnClose = (Button)root.FindName("BtnClose");
            btnRefresh = (Button)root.FindName("BtnRefresh");

            dotAccount = (Ellipse)root.FindName("DotAccount");
            txtAccountStatus = (TextBlock)root.FindName("TxtAccountStatus");
            dotRegistry = (Ellipse)root.FindName("DotRegistry");
            txtRegistryStatus = (TextBlock)root.FindName("TxtRegistryStatus");

            btnStart = (Button)root.FindName("BtnStart");
            txtStartLabel = (TextBlock)root.FindName("TxtStartLabel");
            pbMain = (ProgressBar)root.FindName("PbMain");
            txtStepStatus = (TextBlock)root.FindName("TxtStepStatus");

            chkBackup = (CheckBox)root.FindName("ChkBackup");
            btnOpenBackups = (Button)root.FindName("BtnOpenBackups");
            btnToggleLogs = (Button)root.FindName("BtnToggleLogs");
            logPanel = (Border)root.FindName("LogPanel");
            rtbLog = (RichTextBox)root.FindName("RtbLog");
        }

        private void WireEvents()
        {
            titleBar.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) {
                if (e.LeftButton == MouseButtonState.Pressed) this.DragMove();
            };

            btnMin.Click += delegate { this.WindowState = WindowState.Minimized; };
            btnClose.Click += delegate { this.Close(); };
            btnRefresh.Click += delegate { TriggerRefresh(); };
            btnStart.Click += delegate { RunResetAsync(); };

            btnOpenBackups.Click += delegate {
                string dir = GetBackupDirectory();
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                Process.Start("explorer.exe", dir);
            };

            btnToggleLogs.Click += delegate {
                logsVisible = !logsVisible;
                logPanel.Visibility = logsVisible ? Visibility.Visible : Visibility.Collapsed;
                this.Height = logsVisible ? 470 : 315;
                btnToggleLogs.Content = logsVisible ? "بستن جزئیات" : "جزئیات";
            };
        }

        private void ResolvePaths()
        {
            appDir = AppDomain.CurrentDomain.BaseDirectory;
            repoDir = Path.Combine(appDir, "vpn-bypass");
            cleanerScriptPath = Path.Combine(repoDir, "clear-account-record.ps1");

            windscribeDir = null;
            cliPath = null;
            guiPath = null;

            List<string> candidates = new List<string>();
            try
            {
                Process[] running = Process.GetProcessesByName("Windscribe");
                if (running.Length > 0)
                {
                    string procDir = Path.GetDirectoryName(running[0].MainModule.FileName);
                    if (!string.IsNullOrEmpty(procDir)) candidates.Add(procDir);
                }
            }
            catch { }

            try
            {
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\Windscribe.exe"))
                {
                    if (k != null)
                    {
                        object v = k.GetValue("");
                        if (v != null) candidates.Add(Path.GetDirectoryName(v.ToString().Trim('"')));
                    }
                }
            }
            catch { }

            candidates.Add(@"C:\Program Files\Windscribe");
            candidates.Add(@"C:\Program Files (x86)\Windscribe");
            candidates.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\Windscribe"));

            foreach (string dir in candidates)
            {
                if (string.IsNullOrEmpty(dir)) continue;
                string c = Path.Combine(dir, "windscribe-cli.exe");
                string g = Path.Combine(dir, "Windscribe.exe");
                if (File.Exists(c) && File.Exists(g))
                {
                    windscribeDir = dir;
                    cliPath = c;
                    guiPath = g;
                    break;
                }
            }
        }

        private string GetBackupDirectory()
        {
            if (Directory.Exists(repoDir))
                return Path.Combine(repoDir, "backups");
            return Path.Combine(appDir, "backups");
        }

        private void TriggerRefresh()
        {
            if (isRefreshing) return;
            isRefreshing = true;
            ThreadPool.QueueUserWorkItem(delegate {
                try { RefreshStatus(); }
                finally { isRefreshing = false; }
            });
        }

        private void RefreshStatus()
        {
            ResolvePaths();

            bool svcRunning = false;
            try
            {
                using (ServiceController sc = new ServiceController("WindscribeService"))
                    svcRunning = (sc.Status == ServiceControllerStatus.Running);
            }
            catch { }

            bool keyExists = false;
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\NetControlPort"))
                    keyExists = (key != null);
            }
            catch { }

            string accText = "نامشخص";
            Color accDot = ColMuted;

            if (string.IsNullOrEmpty(cliPath))
            {
                accText = "ویندسکرایب یافت نشد";
                accDot = ColRed;
            }
            else if (!svcRunning)
            {
                accText = "سرویس متوقف است";
                accDot = ColAmber;
            }
            else
            {
                CommandResult st = RunCommand(cliPath, "status", 6000);
                if (st.TimedOut)
                {
                    accText = "در حال اتصال / تایم‌اوت";
                    accDot = ColAmber;
                }
                else if (!string.IsNullOrEmpty(st.Output))
                {
                    Dictionary<string, string> kv = ParseCliStatus(st.Output);
                    string loginVal = kv.ContainsKey("Login") ? kv["Login"] : "";
                    string connVal = kv.ContainsKey("Connection") ? kv["Connection"] : "";

                    if (loginVal.IndexOf("Logged in", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        accDot = ColGreen;
                        if (connVal.StartsWith("Connected to ", StringComparison.OrdinalIgnoreCase))
                            accText = "وارد شده • " + connVal.Substring("Connected to ".Length);
                        else
                            accText = "وارد شده";
                    }
                    else if (loginVal.IndexOf("Logged out", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        accDot = ColMuted;
                        accText = "خارج شده";
                    }
                }
            }

            Dispatcher.BeginInvoke(new Action(delegate {
                dotAccount.Fill = new SolidColorBrush(accDot);
                txtAccountStatus.Text = accText;

                dotRegistry.Fill = new SolidColorBrush(keyExists ? ColAmber : ColGreen);
                txtRegistryStatus.Text = keyExists ? "قفل موجود است" : "تمیز";
            }));
        }

        private Dictionary<string, string> ParseCliStatus(string text)
        {
            Dictionary<string, string> dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            string[] lines = text.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string raw in lines)
            {
                int idx = raw.IndexOf(':');
                if (idx > 0)
                {
                    string key = raw.Substring(0, idx).Trim();
                    string val = raw.Substring(idx + 1).Trim();
                    if (!dict.ContainsKey(key)) dict.Add(key, val);
                }
            }
            return dict;
        }

        private void AppendLog(string message, Color color)
        {
            if (string.IsNullOrEmpty(message)) return;
            Dispatcher.BeginInvoke(new Action(delegate {
                string[] lines = message.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (string line in lines)
                {
                    Paragraph p = new Paragraph();
                    p.Margin = new Thickness(0, 1, 0, 1);

                    Run t = new Run(string.Format("[{0}] ", DateTime.Now.ToString("HH:mm:ss")));
                    t.Foreground = new SolidColorBrush(Color.FromRgb(100, 116, 139));
                    p.Inlines.Add(t);

                    Run m = new Run(line);
                    m.Foreground = new SolidColorBrush(color);
                    p.Inlines.Add(m);

                    rtbLog.Document.Blocks.Add(p);
                }
                rtbLog.ScrollToEnd();
            }));
        }

        private void SetProgress(double val, string status)
        {
            Dispatcher.BeginInvoke(new Action(delegate {
                pbMain.Value = val;
                txtStepStatus.Text = status;
            }));
        }

        private void SetWorkingState(bool working)
        {
            isWorking = working;
            Dispatcher.BeginInvoke(new Action(delegate {
                btnStart.IsEnabled = !working;
                btnRefresh.IsEnabled = !working;
                chkBackup.IsEnabled = !working;
                txtStartLabel.Text = working ? "در حال انجام..." : "شروع عملیات";
            }));
        }

        private void RunResetAsync()
        {
            if (isWorking) return;

            bool takeBackup = true;
            Dispatcher.Invoke(new Action(delegate { takeBackup = (chkBackup.IsChecked == true); }));

            SetWorkingState(true);

            ThreadPool.QueueUserWorkItem(delegate {
                bool hadFailure = false;
                try
                {
                    ResolvePaths();
                    if (string.IsNullOrEmpty(cliPath) || string.IsNullOrEmpty(guiPath))
                    {
                        SetProgress(0, "ویندسکرایب پیدا نشد.");
                        AppendLog("مسیر نصب Windscribe پیدا نشد.", ColRed);
                        return;
                    }

                    // 1. Logout
                    SetProgress(20, "خروج از اکانت...");
                    AppendLog("خروج از اکانت...", ColText);

                    bool alreadyLoggedOut = false;
                    CommandResult st = RunCommand(cliPath, "status", 3500);
                    if (!st.TimedOut && !string.IsNullOrEmpty(st.Output) &&
                        st.Output.IndexOf("Logged out", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        alreadyLoggedOut = true;
                    }

                    if (alreadyLoggedOut)
                    {
                        AppendLog("اکانت از قبل خارج شده بود.", ColGreen);
                    }
                    else
                    {
                        CommandResult outRes = RunCommand(cliPath, "logout off", 20000);
                        if (!string.IsNullOrEmpty(outRes.Output)) AppendLog(outRes.Output, ColMuted);
                        if (outRes.TimedOut) AppendLog("زمان خروج به پایان رسید.", ColAmber);
                        else if (outRes.ExitCode == 0) AppendLog("خروج از اکانت انجام شد.", ColGreen);
                        Thread.Sleep(1500);
                    }

                    // 2. Close Windscribe cleanly
                    SetProgress(45, "بستن کلاینت...");
                    AppendLog("بستن کلاینت Windscribe...", ColText);
                    if (!CloseWindscribeCleanly())
                    {
                        AppendLog("بستن کلاینت با مشکل مواجه شد.", ColRed);
                        hadFailure = true;
                    }

                    // 3. Clean registry record
                    SetProgress(70, "پاک‌سازی رجیستری...");
                    AppendLog("پاک‌سازی کلید رجیستری...", ColText);

                    bool scriptOk = false;
                    if (File.Exists(cleanerScriptPath))
                    {
                        string psFlags = takeBackup ? "-KillClient" : "-KillClient -NoBackup";
                        string psCommand = string.Format(
                            "$OutputEncoding = [Console]::InputEncoding = [Console]::OutputEncoding = [System.Text.Encoding]::UTF8; & '{0}' {1}; exit $LASTEXITCODE",
                            cleanerScriptPath.Replace("'", "''"),
                            psFlags);
                        string psArgs = string.Format("-NoProfile -ExecutionPolicy Bypass -Command \"{0}\"", psCommand.Replace("\"", "\\\""));

                        CommandResult psRes = RunCommand("powershell.exe", psArgs, 20000);
                        if (!string.IsNullOrEmpty(psRes.Output)) AppendLog(psRes.Output, ColMuted);
                        scriptOk = (!psRes.TimedOut && psRes.ExitCode == 0);
                    }

                    if (!scriptOk)
                        CleanRegistryDirect(takeBackup);

                    bool keyStillExists = false;
                    using (RegistryKey checkKey = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\NetControlPort"))
                        keyStillExists = (checkKey != null);

                    if (keyStillExists)
                    {
                        AppendLog("حذف کلید رجیستری ناموفق بود.", ColRed);
                        hadFailure = true;
                    }
                    else
                    {
                        AppendLog("رجیستری پاک‌سازی شد.", ColGreen);
                    }
                    Thread.Sleep(400);

                    // 4. Re-open Windscribe
                    SetProgress(90, "اجرای مجدد ویندسکرایب...");
                    AppendLog("اجرای مجدد Windscribe...", ColText);

                    Process[] existing = Process.GetProcessesByName("Windscribe");
                    if (existing.Length > 0 && existing[0].Responding && existing[0].MainWindowHandle != IntPtr.Zero)
                    {
                        ShowWindow(existing[0].MainWindowHandle, 9);
                        SetForegroundWindow(existing[0].MainWindowHandle);
                        AppendLog("پنجره Windscribe فعال شد.", ColGreen);
                    }
                    else
                    {
                        if (existing.Length > 0) CloseWindscribeCleanly();
                        WaitForGuiPipeClear(3000);
                        StartFreshWindscribe();
                    }

                    SetProgress(100, hadFailure ? "با خطا تمام شد." : "انجام شد.");
                    RefreshStatus();
                }
                catch (Exception ex)
                {
                    SetProgress(0, "خطا در اجرا.");
                    AppendLog(ex.Message, ColRed);
                }
                finally
                {
                    SetWorkingState(false);
                }
            });
        }

        private bool CloseWindscribeCleanly()
        {
            foreach (Process cp in Process.GetProcessesByName("windscribe-cli"))
            {
                try { cp.Kill(); cp.WaitForExit(1500); } catch { }
            }

            Process[] procs = Process.GetProcessesByName("Windscribe");
            if (procs.Length == 0)
            {
                WaitForGuiPipeClear(3000);
                return true;
            }

            foreach (Process p in procs)
            {
                try { if (p.MainWindowHandle != IntPtr.Zero) p.CloseMainWindow(); } catch { }
            }

            for (int i = 0; i < 10; i++)
            {
                if (Process.GetProcessesByName("Windscribe").Length == 0) break;
                Thread.Sleep(250);
            }

            foreach (Process p in Process.GetProcessesByName("Windscribe"))
            {
                try { p.Kill(); p.WaitForExit(3500); } catch { }
            }

            for (int w = 0; w < 12; w++)
            {
                if (Process.GetProcessesByName("Windscribe").Length == 0) break;
                Thread.Sleep(350);
            }

            WaitForGuiPipeClear(4000);
            Thread.Sleep(1200);
            return (Process.GetProcessesByName("Windscribe").Length == 0);
        }

        private bool HasGuiNamedPipe()
        {
            try
            {
                foreach (string pipe in Directory.GetFiles(@"\\.\pipe\"))
                {
                    string name = Path.GetFileName(pipe);
                    if (name.StartsWith("Windscribe", StringComparison.OrdinalIgnoreCase) &&
                        !name.Equals("WindscribeService", StringComparison.OrdinalIgnoreCase))
                        return true;
                }
            }
            catch { }
            return false;
        }

        private void WaitForGuiPipeClear(int maxWaitMs)
        {
            int waited = 0;
            while (waited < maxWaitMs && HasGuiNamedPipe())
            {
                Thread.Sleep(250);
                waited += 250;
            }
        }

        private void StartFreshWindscribe()
        {
            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = guiPath;
            psi.WorkingDirectory = windscribeDir;
            psi.UseShellExecute = true;
            Process.Start(psi);

            for (int i = 0; i < 15; i++)
            {
                Thread.Sleep(400);
                if (Process.GetProcessesByName("Windscribe").Length > 0 && HasGuiNamedPipe())
                    break;
            }
            AppendLog("Windscribe اجرا شد.", ColGreen);
        }

        private void CleanRegistryDirect(bool takeBackup)
        {
            const string regKey = @"HKCU\Software\Microsoft\Windows\CurrentVersion\NetControlPort";
            const string subKey = @"Software\Microsoft\Windows\CurrentVersion\NetControlPort";

            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(subKey))
            {
                if (key == null) return;
            }

            if (takeBackup)
            {
                string backupsDir = GetBackupDirectory();
                if (!Directory.Exists(backupsDir)) Directory.CreateDirectory(backupsDir);
                string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
                string backupFile = Path.Combine(backupsDir, string.Format("netcontrolport-{0}.reg", stamp));

                CommandResult exp = RunCommand("reg.exe", string.Format("export \"{0}\" \"{1}\" /y", regKey, backupFile), 5000);
                if (exp.ExitCode != 0 || !File.Exists(backupFile)) return;
            }

            RunCommand("reg.exe", string.Format("delete \"{0}\" /f", regKey), 5000);
        }

        private CommandResult RunCommand(string exe, string args, int timeoutMs)
        {
            CommandResult res = new CommandResult();
            res.ExitCode = -1;
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = exe;
                psi.Arguments = args;
                psi.UseShellExecute = false;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                psi.CreateNoWindow = true;
                psi.StandardOutputEncoding = Encoding.UTF8;
                psi.StandardErrorEncoding = Encoding.UTF8;

                StringBuilder output = new StringBuilder();
                StringBuilder error = new StringBuilder();

                using (Process p = new Process())
                {
                    p.StartInfo = psi;
                    using (AutoResetEvent outputWait = new AutoResetEvent(false))
                    using (AutoResetEvent errorWait = new AutoResetEvent(false))
                    {
                        p.OutputDataReceived += delegate(object s, DataReceivedEventArgs e) {
                            if (e.Data == null) outputWait.Set();
                            else output.AppendLine(e.Data);
                        };
                        p.ErrorDataReceived += delegate(object s, DataReceivedEventArgs e) {
                            if (e.Data == null) errorWait.Set();
                            else error.AppendLine(e.Data);
                        };

                        p.Start();
                        p.BeginOutputReadLine();
                        p.BeginErrorReadLine();

                        if (p.WaitForExit(timeoutMs))
                        {
                            outputWait.WaitOne(2000);
                            errorWait.WaitOne(2000);
                            res.ExitCode = p.ExitCode;
                        }
                        else
                        {
                            res.TimedOut = true;
                            try { p.Kill(); } catch { }
                        }
                    }
                }

                res.Output = output.ToString().Trim();
                res.Error = error.ToString().Trim();
                return res;
            }
            catch (Exception ex)
            {
                res.Error = ex.Message;
                return res;
            }
        }
    }
}
