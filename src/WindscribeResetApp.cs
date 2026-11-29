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
                    MessageBox.Show(e.Exception.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    e.Handled = true;
                };
                MainWindow win = new MainWindow();
                app.Run(win);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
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

        private static readonly FontFamily FontEn = new FontFamily("Segoe UI Variable Text, Segoe UI, Tahoma");
        private static readonly FontFamily FontFa = new FontFamily("Yekan Bakh FaNum, Yekan Bakh, IRANSansX, Segoe UI, Tahoma");

        private Border rootBorder;
        private Grid mainGrid;
        private Border titleBar;
        private TextBlock txtAppTitle;
        private Button btnLang;
        private Button btnMin;
        private Button btnClose;
        private Button btnRefresh;

        private TextBlock lblAccountKey;
        private Ellipse dotAccount;
        private TextBlock txtAccountStatus;
        private TextBlock lblRegistryKey;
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
        private bool isPersian = false; // Default: English

        // Cached status state for instant language switching
        private string lastStatusCode = "checking";
        private string lastConnLocation = "";
        private bool lastRegistryLocked = false;
        private string lastStepCode = "ready";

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

        <Style TargetType='Button' x:Key='LangBtn'>
            <Setter Property='Background' Value='#161B26'/>
            <Setter Property='Foreground' Value='#94A3B8'/>
            <Setter Property='BorderBrush' Value='#263042'/>
            <Setter Property='BorderThickness' Value='1'/>
            <Setter Property='Padding' Value='8,3'/>
            <Setter Property='Height' Value='24'/>
            <Setter Property='FontSize' Value='10.5'/>
            <Setter Property='FontWeight' Value='Bold'/>
            <Setter Property='Cursor' Value='Hand'/>
            <Setter Property='Template'>
                <Setter.Value>
                    <ControlTemplate TargetType='Button'>
                        <Border x:Name='bd' Background='{TemplateBinding Background}'
                                BorderBrush='{TemplateBinding BorderBrush}'
                                BorderThickness='{TemplateBinding BorderThickness}'
                                CornerRadius='6' Padding='{TemplateBinding Padding}'>
                            <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
                        </Border>
                        <ControlTemplate.Triggers>
                            <Trigger Property='IsMouseOver' Value='True'>
                                <Setter TargetName='bd' Property='Background' Value='#1E293B'/>
                                <Setter TargetName='bd' Property='BorderBrush' Value='#38BDF8'/>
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
            <Setter Property='FontWeight' Value='Bold'/>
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

    <Border x:Name='RootBorder' CornerRadius='12' Background='#0F131B' BorderBrush='#1E2634' BorderThickness='1'
            TextElement.FontFamily='Segoe UI Variable Text, Segoe UI, Tahoma'
            TextElement.FontWeight='SemiBold'>
        <Grid x:Name='MainGrid' FlowDirection='LeftToRight'>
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
                              Fill='#10B981' Width='15' Height='15' Stretch='Uniform' Margin='0,0,8,0'/>
                        <TextBlock x:Name='TxtAppTitle' Text='Windscribe Reset' FontSize='13.5' FontWeight='Bold' Foreground='#F1F5F9' VerticalAlignment='Center'/>
                    </StackPanel>

                    <StackPanel Orientation='Horizontal' HorizontalAlignment='Right' VerticalAlignment='Center'>
                        <Button x:Name='BtnLang' Style='{StaticResource LangBtn}' Content='FA' Margin='0,0,8,0'/>
                        <StackPanel Orientation='Horizontal' FlowDirection='LeftToRight'>
                            <Button x:Name='BtnMin' Style='{StaticResource WinBtn}' Content='─' FontSize='11' Margin='0,0,2,0'/>
                            <Button x:Name='BtnClose' Style='{StaticResource CloseBtn}' Content='✕' FontSize='11'/>
                        </StackPanel>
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
                        <TextBlock x:Name='LblAccountKey' Text='Account:' FontSize='12' Foreground='#94A3B8' Margin='0,0,6,0'/>
                        <TextBlock x:Name='TxtAccountStatus' Text='Checking...' FontSize='12' Foreground='#E2E8F0' TextTrimming='CharacterEllipsis'/>
                    </StackPanel>

                    <Button x:Name='BtnRefresh' Grid.Row='0' Grid.Column='1' Style='{StaticResource WinBtn}' Content='↻' FontSize='14'/>

                    <StackPanel Grid.Row='2' Grid.Column='0' Grid.ColumnSpan='2' Orientation='Horizontal' VerticalAlignment='Center'>
                        <Ellipse x:Name='DotRegistry' Width='8' Height='8' Fill='#64748B' Margin='0,0,8,0'/>
                        <TextBlock x:Name='LblRegistryKey' Text='Registry:' FontSize='12' Foreground='#94A3B8' Margin='0,0,6,0'/>
                        <TextBlock x:Name='TxtRegistryStatus' Text='Checking...' FontSize='12' Foreground='#E2E8F0'/>
                    </StackPanel>
                </Grid>
            </Border>

            <!-- Primary Action + Thin Progress -->
            <StackPanel Grid.Row='2' Margin='16,0,16,12'>
                <Button x:Name='BtnStart' Style='{StaticResource PrimaryBtn}'>
                    <TextBlock x:Name='TxtStartLabel' Text='Reset Windscribe' FontSize='13.5'/>
                </Button>

                <ProgressBar x:Name='PbMain' Style='{StaticResource CleanProgress}' Height='4' Value='0' Maximum='100' Margin='0,12,0,6' FlowDirection='LeftToRight'/>
                <TextBlock x:Name='TxtStepStatus' Text='Ready' FontSize='11.5' Foreground='#94A3B8' HorizontalAlignment='Center'/>
            </StackPanel>

            <!-- Footer Options -->
            <Grid Grid.Row='3' Margin='16,0,16,14'>
                <CheckBox x:Name='ChkBackup' Style='{StaticResource MinimalCheck}' IsChecked='True' Content='Save registry backup' HorizontalAlignment='Left' VerticalAlignment='Center'/>
                <StackPanel Orientation='Horizontal' HorizontalAlignment='Right' VerticalAlignment='Center'>
                    <Button x:Name='BtnOpenBackups' Style='{StaticResource TextLink}' Content='Backups' Margin='0,0,10,0'/>
                    <Button x:Name='BtnToggleLogs' Style='{StaticResource TextLink}' Content='Details'/>
                </StackPanel>
            </Grid>

            <!-- Collapsible Minimal Logs -->
            <Border x:Name='LogPanel' Grid.Row='4' Margin='16,0,16,16' Background='#0A0D13' BorderBrush='#1E2634' BorderThickness='1' CornerRadius='8' Padding='10' Visibility='Collapsed'>
                <RichTextBox x:Name='RtbLog' Background='Transparent' Foreground='#CBD5E1'
                             BorderThickness='0' IsReadOnly='True' VerticalScrollBarVisibility='Auto'
                             FontFamily='Consolas, Yekan Bakh FaNum, Tahoma' FontSize='11.5'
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
                using (Stream iconStream = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("app.ico"))
                {
                    if (iconStream != null)
                        this.Icon = System.Windows.Media.Imaging.BitmapFrame.Create(iconStream);
                }
            }
            catch { }

            FrameworkElement root = (FrameworkElement)XamlReader.Parse(XamlLayout);
            this.Content = root;

            BindControls(root);
            WireEvents();
            ApplyLanguage();

            this.Loaded += delegate { TriggerRefresh(); };
        }

        private void BindControls(FrameworkElement root)
        {
            rootBorder = (Border)root.FindName("RootBorder");
            mainGrid = (Grid)root.FindName("MainGrid");
            titleBar = (Border)root.FindName("TitleBar");
            txtAppTitle = (TextBlock)root.FindName("TxtAppTitle");
            btnLang = (Button)root.FindName("BtnLang");
            btnMin = (Button)root.FindName("BtnMin");
            btnClose = (Button)root.FindName("BtnClose");
            btnRefresh = (Button)root.FindName("BtnRefresh");

            lblAccountKey = (TextBlock)root.FindName("LblAccountKey");
            dotAccount = (Ellipse)root.FindName("DotAccount");
            txtAccountStatus = (TextBlock)root.FindName("TxtAccountStatus");
            lblRegistryKey = (TextBlock)root.FindName("LblRegistryKey");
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

            btnLang.Click += delegate {
                isPersian = !isPersian;
                ApplyLanguage();
            };

            btnOpenBackups.Click += delegate {
                string dir = GetBackupDirectory();
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                Process.Start("explorer.exe", dir);
            };

            btnToggleLogs.Click += delegate {
                logsVisible = !logsVisible;
                logPanel.Visibility = logsVisible ? Visibility.Visible : Visibility.Collapsed;
                this.Height = logsVisible ? 470 : 315;
                btnToggleLogs.Content = logsVisible
                    ? (isPersian ? "بستن جزئیات" : "Hide details")
                    : (isPersian ? "جزئیات" : "Details");
            };
        }

        private string T(string en, string fa)
        {
            return isPersian ? fa : en;
        }

        private void ApplyLanguage()
        {
            Dispatcher.BeginInvoke(new Action(delegate {
                mainGrid.FlowDirection = isPersian ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
                TextElement.SetFontFamily(rootBorder, isPersian ? FontFa : FontEn);
                TextElement.SetFontWeight(rootBorder, isPersian ? FontWeights.Bold : FontWeights.SemiBold);

                rtbLog.FontFamily = isPersian ? FontFa : new FontFamily("Consolas, Yekan Bakh FaNum, Tahoma");
                rtbLog.FontWeight = isPersian ? FontWeights.Bold : FontWeights.Normal;

                btnLang.Content = isPersian ? "EN" : "FA";
                txtAppTitle.Text = T("Windscribe Reset", "ریست ویندسکرایب");
                lblAccountKey.Text = T("Account:", "اکانت:");
                lblRegistryKey.Text = T("Registry:", "وضعیت رجیستری:");
                btnRefresh.ToolTip = T("Refresh", "بروزرسانی");
                chkBackup.Content = T("Save registry backup", "ذخیره بکاپ رجیستری");
                btnOpenBackups.Content = T("Backups", "پوشه بکاپ");
                btnToggleLogs.Content = logsVisible
                    ? T("Hide details", "بستن جزئیات")
                    : T("Details", "جزئیات");

                txtStartLabel.Text = isWorking
                    ? T("Working...", "در حال انجام...")
                    : T("Reset Windscribe", "شروع عملیات");

                RenderCachedStatus();
                RenderStepLabel(lastStepCode);
            }));
        }

        private void RenderCachedStatus()
        {
            switch (lastStatusCode)
            {
                case "not_found":
                    dotAccount.Fill = new SolidColorBrush(ColRed);
                    txtAccountStatus.Text = T("Windscribe not found", "ویندسکرایب یافت نشد");
                    break;
                case "svc_stopped":
                    dotAccount.Fill = new SolidColorBrush(ColAmber);
                    txtAccountStatus.Text = T("Service stopped", "سرویس متوقف است");
                    break;
                case "timeout":
                    dotAccount.Fill = new SolidColorBrush(ColAmber);
                    txtAccountStatus.Text = T("Connecting / timeout", "در حال اتصال / تایم‌اوت");
                    break;
                case "logged_in":
                    dotAccount.Fill = new SolidColorBrush(ColGreen);
                    txtAccountStatus.Text = string.IsNullOrEmpty(lastConnLocation)
                        ? T("Logged in", "وارد شده")
                        : T("Logged in • ", "وارد شده • ") + lastConnLocation;
                    break;
                case "logged_out":
                    dotAccount.Fill = new SolidColorBrush(ColMuted);
                    txtAccountStatus.Text = T("Logged out", "خارج شده");
                    break;
                case "unknown":
                    dotAccount.Fill = new SolidColorBrush(ColMuted);
                    txtAccountStatus.Text = T("Unknown", "نامشخص");
                    break;
                default:
                    dotAccount.Fill = new SolidColorBrush(ColMuted);
                    txtAccountStatus.Text = T("Checking...", "در حال بررسی...");
                    break;
            }

            dotRegistry.Fill = new SolidColorBrush(lastRegistryLocked ? ColAmber : ColGreen);
            txtRegistryStatus.Text = lastRegistryLocked
                ? T("Record present", "قفل موجود است")
                : T("Clean", "تمیز");
        }

        private void RenderStepLabel(string code)
        {
            lastStepCode = code;
            switch (code)
            {
                case "ready": txtStepStatus.Text = T("Ready", "آماده"); break;
                case "not_found": txtStepStatus.Text = T("Windscribe not found.", "ویندسکرایب پیدا نشد."); break;
                case "logout": txtStepStatus.Text = T("Signing out...", "خروج از اکانت..."); break;
                case "close": txtStepStatus.Text = T("Closing client...", "بستن کلاینت..."); break;
                case "clean": txtStepStatus.Text = T("Cleaning registry...", "پاک‌سازی رجیستری..."); break;
                case "launch": txtStepStatus.Text = T("Launching Windscribe...", "اجرای مجدد ویندسکرایب..."); break;
                case "done": txtStepStatus.Text = T("Completed.", "انجام شد."); break;
                case "failed": txtStepStatus.Text = T("Finished with errors.", "با خطا تمام شد."); break;
                case "error": txtStepStatus.Text = T("Execution error.", "خطا در اجرا."); break;
            }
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

            string[] uninstallRoots = new string[] {
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",
                @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"
            };
            foreach (string rootPath in uninstallRoots)
            {
                AddUninstallInstallLocations(Registry.LocalMachine, rootPath, candidates);
            }
            AddUninstallInstallLocations(Registry.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall", candidates);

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

        private void AddUninstallInstallLocations(RegistryKey hive, string rootPath, List<string> candidates)
        {
            try
            {
                using (RegistryKey rk = hive.OpenSubKey(rootPath))
                {
                    if (rk == null) return;
                    foreach (string sub in rk.GetSubKeyNames())
                    {
                        using (RegistryKey sk = rk.OpenSubKey(sub))
                        {
                            if (sk == null) continue;
                            object disp = sk.GetValue("DisplayName");
                            string dispStr = disp != null ? disp.ToString() : "";
                            if (sub.IndexOf("Windscribe", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                dispStr.IndexOf("Windscribe", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                object loc = sk.GetValue("InstallLocation");
                                if (loc != null && !string.IsNullOrEmpty(loc.ToString()))
                                    candidates.Add(loc.ToString().Trim('"'));
                            }
                        }
                    }
                }
            }
            catch { }
        }

        private string GetBackupDirectory()
        {
            string preferred = Directory.Exists(repoDir)
                ? Path.Combine(repoDir, "backups")
                : Path.Combine(appDir, "backups");

            if (IsDirectoryWritable(preferred))
                return preferred;

            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "WindscribeReset",
                "backups");
        }

        private bool IsDirectoryWritable(string dir)
        {
            try
            {
                if (!Directory.Exists(dir))
                    Directory.CreateDirectory(dir);
                string probe = Path.Combine(dir, ".write_test_" + Guid.NewGuid().ToString("N"));
                File.WriteAllText(probe, "");
                File.Delete(probe);
                return true;
            }
            catch
            {
                return false;
            }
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

            string code = "unknown";
            string connLoc = "";

            if (string.IsNullOrEmpty(cliPath))
            {
                code = "not_found";
            }
            else if (!svcRunning)
            {
                code = "svc_stopped";
            }
            else
            {
                CommandResult st = RunCommand(cliPath, "status", 6000);
                if (st.TimedOut)
                {
                    code = "timeout";
                }
                else if (!string.IsNullOrEmpty(st.Output))
                {
                    Dictionary<string, string> kv = ParseCliStatus(st.Output);
                    string loginVal = kv.ContainsKey("Login") ? kv["Login"] : "";
                    string connVal = kv.ContainsKey("Connection") ? kv["Connection"] : "";

                    if (loginVal.IndexOf("Logged in", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        code = "logged_in";
                        if (connVal.StartsWith("Connected to ", StringComparison.OrdinalIgnoreCase))
                            connLoc = connVal.Substring("Connected to ".Length);
                    }
                    else if (loginVal.IndexOf("Logged out", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        code = "logged_out";
                    }
                }
            }

            Dispatcher.BeginInvoke(new Action(delegate {
                lastStatusCode = code;
                lastConnLocation = connLoc;
                lastRegistryLocked = keyExists;
                RenderCachedStatus();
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

        private void SetProgress(double val, string stepCode)
        {
            Dispatcher.BeginInvoke(new Action(delegate {
                pbMain.Value = val;
                RenderStepLabel(stepCode);
            }));
        }

        private void SetWorkingState(bool working)
        {
            isWorking = working;
            Dispatcher.BeginInvoke(new Action(delegate {
                btnStart.IsEnabled = !working;
                btnRefresh.IsEnabled = !working;
                chkBackup.IsEnabled = !working;
                txtStartLabel.Text = working
                    ? T("Working...", "در حال انجام...")
                    : T("Reset Windscribe", "شروع عملیات");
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
                        SetProgress(0, "not_found");
                        AppendLog(T("Windscribe installation not found.", "مسیر نصب Windscribe پیدا نشد."), ColRed);
                        return;
                    }

                    // 1. Logout
                    SetProgress(20, "logout");
                    AppendLog(T("Signing out...", "خروج از اکانت..."), ColText);

                    bool alreadyLoggedOut = false;
                    CommandResult st = RunCommand(cliPath, "status", 3500);
                    if (!st.TimedOut && !string.IsNullOrEmpty(st.Output) &&
                        st.Output.IndexOf("Logged out", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        alreadyLoggedOut = true;
                    }

                    if (alreadyLoggedOut)
                    {
                        AppendLog(T("Already logged out.", "اکانت از قبل خارج شده بود."), ColGreen);
                    }
                    else
                    {
                        CommandResult outRes = RunCommand(cliPath, "logout off", 20000);
                        if (!string.IsNullOrEmpty(outRes.Output)) AppendLog(outRes.Output, ColMuted);
                        if (outRes.TimedOut) AppendLog(T("Logout timed out.", "زمان خروج به پایان رسید."), ColAmber);
                        else if (outRes.ExitCode == 0) AppendLog(T("Signed out.", "خروج از اکانت انجام شد."), ColGreen);
                        Thread.Sleep(1500);
                    }

                    // 2. Close Windscribe cleanly
                    SetProgress(45, "close");
                    AppendLog(T("Closing Windscribe client...", "بستن کلاینت Windscribe..."), ColText);
                    if (!CloseWindscribeCleanly())
                    {
                        AppendLog(T("Failed to close Windscribe cleanly.", "بستن کلاینت با مشکل مواجه شد."), ColRed);
                        hadFailure = true;
                    }

                    // 3. Clean registry record
                    SetProgress(70, "clean");
                    AppendLog(T("Cleaning registry record...", "پاک‌سازی کلید رجیستری..."), ColText);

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
                        AppendLog(T("Registry key removal failed.", "حذف کلید رجیستری ناموفق بود."), ColRed);
                        hadFailure = true;
                    }
                    else
                    {
                        AppendLog(T("Registry cleaned.", "رجیستری پاک‌سازی شد."), ColGreen);
                    }
                    Thread.Sleep(400);

                    // 4. Re-open Windscribe
                    SetProgress(90, "launch");
                    AppendLog(T("Launching Windscribe...", "اجرای مجدد Windscribe..."), ColText);

                    Process[] existing = Process.GetProcessesByName("Windscribe");
                    if (existing.Length > 0 && existing[0].Responding && existing[0].MainWindowHandle != IntPtr.Zero)
                    {
                        ShowWindow(existing[0].MainWindowHandle, 9);
                        SetForegroundWindow(existing[0].MainWindowHandle);
                        AppendLog(T("Windscribe window activated.", "پنجره Windscribe فعال شد."), ColGreen);
                    }
                    else
                    {
                        if (existing.Length > 0) CloseWindscribeCleanly();
                        WaitForGuiPipeClear(3000);
                        StartFreshWindscribe();
                    }

                    SetProgress(100, hadFailure ? "failed" : "done");
                    RefreshStatus();
                }
                catch (Exception ex)
                {
                    SetProgress(0, "error");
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

            bool accessDenied = false;
            foreach (Process p in Process.GetProcessesByName("Windscribe"))
            {
                try { p.Kill(); p.WaitForExit(3500); }
                catch (Exception ex)
                {
                    accessDenied = true;
                    AppendLog(T("Close error: ", "خطا در بستن کلاینت: ") + ex.Message, ColAmber);
                }
            }

            for (int w = 0; w < 12; w++)
            {
                if (Process.GetProcessesByName("Windscribe").Length == 0) break;
                Thread.Sleep(350);
            }

            WaitForGuiPipeClear(4000);
            Thread.Sleep(1200);
            bool closed = (Process.GetProcessesByName("Windscribe").Length == 0);
            if (!closed && accessDenied)
            {
                AppendLog(T("Windscribe may be running as Administrator. Run this tool as Administrator.", "احتمالاً Windscribe با دسترسی ادمین باز است؛ این برنامه را Run as Administrator اجرا کنید."), ColRed);
            }
            return closed;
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
            AppendLog(T("Windscribe started.", "Windscribe اجرا شد."), ColGreen);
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
                try
                {
                    if (!Directory.Exists(backupsDir)) Directory.CreateDirectory(backupsDir);
                }
                catch (Exception ex)
                {
                    AppendLog(T("Cannot create backup directory: ", "خطا در ساخت پوشه بکاپ: ") + ex.Message, ColRed);
                    return;
                }
                string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
                string backupFile = Path.Combine(backupsDir, string.Format("netcontrolport-{0}.reg", stamp));

                CommandResult exp = RunCommand("reg.exe", string.Format("export \"{0}\" \"{1}\" /y", regKey, backupFile), 5000);
                if (exp.ExitCode != 0 || !File.Exists(backupFile))
                {
                    AppendLog(T("Registry backup failed; deletion aborted.", "ذخیره بکاپ رجیستری ناموفق بود؛ حذف متوقف شد."), ColRed);
                    return;
                }
                AppendLog(T("Backup saved: ", "بکاپ ذخیره شد: ") + backupFile, ColMuted);
            }

            CommandResult del = RunCommand("reg.exe", string.Format("delete \"{0}\" /f", regKey), 5000);
            if (del.ExitCode != 0 && !string.IsNullOrEmpty(del.Error))
                AppendLog(T("Registry delete error: ", "خطا در حذف رجیستری: ") + del.Error, ColRed);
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
