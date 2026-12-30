// YT Live Count - a desktop card with a YouTube channel's live viewer and subscriber count.
// Reads the public channel pages only: no API key, no sign-in. Built by build.ps1.
// A spaced-out word, rolling Quicksand digits and a see-through panel. The word uses the Anurati font when it is
// installed in Windows (it isn't free to pass on, so it isn't packed in), and Quicksand otherwise.
using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Runtime;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;
using Screen = System.Windows.Forms.Screen;
using Gdi = System.Drawing;

[assembly: AssemblyTitle("YT Live Count")]
[assembly: AssemblyProduct("YT Live Count")]
[assembly: AssemblyDescription("Live viewer and subscriber count for a YouTube channel")]
[assembly: AssemblyCompany("Chethiya Rathnasekara")]
[assembly: AssemblyVersion("1.8.0.0")]
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]

namespace YTCount
{
    public class Card
    {
        const string Xaml = @"
<Window xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
        xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
        Title='YT count' WindowStyle='None' AllowsTransparency='True' Background='Transparent'
        Topmost='True' ShowInTaskbar='False' ShowActivated='False' ResizeMode='NoResize'
        SizeToContent='WidthAndHeight'>
  <Grid x:Name='Root'>
    <Grid.RenderTransform><TranslateTransform/></Grid.RenderTransform>
    <Border x:Name='Card' Margin='8' MinWidth='236' Padding='22,12,22,14' CornerRadius='20'
            Background='#52000000' BorderBrush='#2EFFFFFF' BorderThickness='1'>
      <StackPanel>
        <StackPanel Orientation='Horizontal' HorizontalAlignment='Center' Height='32'>
          <Ellipse x:Name='Dot' Width='9' Height='9' Margin='0,0,11,0' Fill='#F50A0A' VerticalAlignment='Center' Visibility='Collapsed'/>
          <StackPanel x:Name='Word' Orientation='Horizontal' VerticalAlignment='Center'>
          <StackPanel.Effect><DropShadowEffect BlurRadius='7' ShadowDepth='1' Direction='270' Opacity='0.4' Color='Black'/></StackPanel.Effect>
        </StackPanel>
        </StackPanel>
        <StackPanel x:Name='Number' Orientation='Horizontal' HorizontalAlignment='Center' Margin='0,2,0,0'>
          <StackPanel.Effect><DropShadowEffect BlurRadius='7' ShadowDepth='1' Direction='270' Opacity='0.4' Color='Black'/></StackPanel.Effect>
        </StackPanel>
        <StackPanel x:Name='Line' Orientation='Horizontal' HorizontalAlignment='Center' Margin='0,2,0,0' Height='17'>
          <StackPanel.Effect><DropShadowEffect BlurRadius='7' ShadowDepth='1' Direction='270' Opacity='0.4' Color='Black'/></StackPanel.Effect>
        </StackPanel>
      </StackPanel>
    </Border>
    <Border x:Name='Grip' Width='22' Height='22' CornerRadius='11' Background='#99141418' BorderBrush='#4DFFFFFF' BorderThickness='1'
            HorizontalAlignment='Right' VerticalAlignment='Bottom' Margin='0,0,1,1' Opacity='0' Cursor='SizeNWSE'>
      <Path Data='M9,3 L9,9 L3,9' Stroke='White' StrokeThickness='1.5' Width='12' Height='12'
            HorizontalAlignment='Center' VerticalAlignment='Center' StrokeStartLineCap='Round' StrokeEndLineCap='Round'/>
    </Border>
  </Grid>
</Window>";

        const double DigitSize = 58;

        // the right-click menu, dark like the card
        const string MenuXaml = @"
<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
                    xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
  <Style x:Key='Menu' TargetType='ContextMenu'>
    <Setter Property='OverridesDefaultStyle' Value='True'/>
    <Setter Property='Foreground' Value='White'/>
    <Setter Property='FontFamily' Value='Segoe UI Variable Text, Segoe UI'/>
    <Setter Property='FontSize' Value='13'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='ContextMenu'>
          <Border Background='#F6141418' BorderBrush='#33FFFFFF' BorderThickness='1' CornerRadius='10' Padding='0,5'>
            <StackPanel IsItemsHost='True'/>
          </Border>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>
  <Style x:Key='Item' TargetType='MenuItem'>
    <Setter Property='OverridesDefaultStyle' Value='True'/>
    <Setter Property='Foreground' Value='White'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='MenuItem'>
          <Border x:Name='Row' Background='Transparent' CornerRadius='6' Margin='5,1' Padding='0,6,20,6'>
            <Grid>
              <Grid.ColumnDefinitions><ColumnDefinition Width='30'/><ColumnDefinition Width='*'/></Grid.ColumnDefinitions>
              <Path x:Name='Tick' Data='M0,4 L3.5,7.5 L10,0' Stroke='White' StrokeThickness='1.6' Visibility='Hidden'
                    HorizontalAlignment='Center' VerticalAlignment='Center'/>
              <ContentPresenter Grid.Column='1' ContentSource='Header' VerticalAlignment='Center'/>
            </Grid>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsHighlighted' Value='True'><Setter TargetName='Row' Property='Background' Value='#24FFFFFF'/></Trigger>
            <Trigger Property='IsChecked' Value='True'><Setter TargetName='Tick' Property='Visibility' Value='Visible'/></Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>
  <Style x:Key='Line' TargetType='Separator'>
    <Setter Property='OverridesDefaultStyle' Value='True'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='Separator'><Border Height='1' Margin='12,5' Background='#26FFFFFF'/></ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>
</ResourceDictionary>";

        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindow(string className, string title);
        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] static extern IntPtr GetWindowLongPtr(IntPtr hwnd, int index);
        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] static extern IntPtr SetWindowLongPtr(IntPtr hwnd, int index, IntPtr value);
        [DllImport("user32.dll")] static extern bool SetWindowDisplayAffinity(IntPtr hwnd, uint affinity);
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hwnd);
        [DllImport("user32.dll")] static extern uint GetDpiForSystem();
        [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr icon);
        [StructLayout(LayoutKind.Sequential)] struct WINDOWPOS { public IntPtr hwnd, insertAfter; public int x, y, cx, cy; public uint flags; }

        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hwnd, out RECT rect);
        [StructLayout(LayoutKind.Sequential)] struct RECT { public int Left, Top, Right, Bottom; }

        public readonly Window Window;
        public readonly ContextMenu Menu = new ContextMenu();
        static readonly string PositionFile = System.IO.Path.Combine(Log.Folder, "position.txt");
        static readonly string SettingsFile = System.IO.Path.Combine(Log.Folder, "settings.txt");
        public Action<string> OpenUrl = url => Process.Start(url);

        public bool Desktop, Locked, ClickThrough, HideFromCapture, Background = true, SubLine = true, HoverFrame = true;
        public bool CaptureHidingWorks = true;
        public string StartupName = "YT Live Count";
        readonly System.Collections.Generic.List<Action> ticks = new System.Collections.Generic.List<Action>();
        readonly ResourceDictionary menuStyles = (ResourceDictionary)XamlReader.Parse(MenuXaml);
        IntPtr normalOwner;
        System.Windows.Forms.NotifyIcon tray;
        public double Scale = 1;

        string channel;
        readonly HttpClient client = Channel.NewClient();
        readonly FrameworkElement root, card, grip;
        readonly StackPanel word, number, line;
        readonly Ellipse dot;
        readonly FontFamily quicksand = new FontFamily(new Uri("pack://application:,,,/YTLiveCount;component/"), "./fonts/#Quicksand");
        static readonly FontFamily anurati = Fonts.SystemFontFamilies.FirstOrDefault(f => f.Source == "Anurati");

        DateTime nextPage = DateTime.MinValue;
        bool pageBusy, pulsing;
        bool? live;
        long? viewers;
        string subsLabel, videoId, problem, wordText = "", numberText = "", lineText = "";
        int fails, pagesRead;

        Point resizeFrom;
        double resizeScale, resizeWidth;

        // What the card currently says, for checking it.
        public string Summary { get { return wordText + " | " + numberText + " | " + lineText; } }

        public Card(string channel)
        {
            this.channel = channel;
            Window = (Window)XamlReader.Parse(Xaml);
            root = (FrameworkElement)Window.FindName("Root");
            card = (FrameworkElement)Window.FindName("Card");
            grip = (FrameworkElement)Window.FindName("Grip");
            word = (StackPanel)Window.FindName("Word");
            number = (StackPanel)Window.FindName("Number");
            line = (StackPanel)Window.FindName("Line");
            dot = (Ellipse)Window.FindName("Dot");

            BuildMenu();
            WireMouse();
            Window.SourceInitialized += (o, e) =>
            {
                normalOwner = GetWindowLongPtr(Handle, -8);
                HwndSource.FromHwnd(Handle).AddHook(KeepAtBack);
            };
            Render();

            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
            timer.Tick += (o, e) => Poll();
            root.Opacity = 0;
            Window.ContentRendered += (o, e) => { LoadSettings(); RestorePosition(); Apply(); Enter(); };

            // after sleep, or when the internet comes back, check again in a few seconds instead of waiting a round
            NetworkAvailabilityChangedEventHandler network = (o, e) =>
                Window.Dispatcher.BeginInvoke(new Action(() => { if (e.IsAvailable) RefreshSoon("internet is back"); }));
            PowerModeChangedEventHandler power = (o, e) =>
            {
                if (e.Mode == PowerModes.Resume) Window.Dispatcher.BeginInvoke(new Action(() => RefreshSoon("woke from sleep")));
            };
            // a monitor unplugged or rearranged: bring the card back if it ended up off every screen
            EventHandler screens = (o, e) => Window.Dispatcher.BeginInvoke(new Action(KeepOnScreen));
            NetworkChange.NetworkAvailabilityChanged += network;
            SystemEvents.PowerModeChanged += power;
            SystemEvents.DisplaySettingsChanged += screens;

            Window.Closed += (o, e) =>
            {
                timer.Stop();
                HideTrayIcon();
                NetworkChange.NetworkAvailabilityChanged -= network;
                SystemEvents.PowerModeChanged -= power;
                SystemEvents.DisplaySettingsChanged -= screens;
            };
            timer.Start();
        }

        void BuildMenu()
        {
            Menu.Style = (Style)menuStyles["Menu"];
            Add("Change channel…", ChangeChannel);
            Divider();
            Choice("Keep on top of everything", () => !Desktop, () => Desktop = false);
            Choice("Pin to desktop", () => Desktop, () => Desktop = true);
            Divider();
            Choice("Lock position and size", () => Locked, () => Locked = !Locked);
            Choice("Let clicks pass through", () => ClickThrough, () => ClickThrough = !ClickThrough);
            Choice("Hide from stream and screenshots", () => HideFromCapture, () => HideFromCapture = !HideFromCapture);
            Divider();
            Choice("Background", () => Background, () => Background = !Background);
            Choice("Subscriber line", () => SubLine, () => SubLine = !SubLine);
            Choice("Frame and resize handle on hover", () => HoverFrame, () => HoverFrame = !HoverFrame);
            Divider();
            Choice("Start with Windows", StartsWithWindows, ToggleStartup);
            Add("Reset position and size", () =>
            {
                try { File.Delete(PositionFile); }
                catch (IOException) { }
                SetScale(1);
                Window.UpdateLayout();
                RestorePosition();
                SavePosition();
            });
            Add("Open on YouTube", () => OpenUrl(videoId != null
                ? "https://www.youtube.com/watch?v=" + videoId
                : Channel.Address(channel)));
            Add("Refresh now", () => nextPage = DateTime.MinValue);
            Divider();
            Add("Close", () => Window.Close());
            Menu.Opened += (o, e) => { foreach (var tick in ticks) tick(); };
            root.ContextMenu = Menu;
        }

        MenuItem Add(string text, Action action)
        {
            var item = new MenuItem { Header = text, Style = (Style)menuStyles["Item"] };
            item.Click += (o, e) => action();
            Menu.Items.Add(item);
            return item;
        }

        // an option with a tick: change it, apply it, remember it
        void Choice(string text, Func<bool> isOn, Action change)
        {
            var item = Add(text, () => { change(); Apply(); SaveSettings(); });
            ticks.Add(() => item.IsChecked = isOn());
        }

        void Divider()
        {
            Menu.Items.Add(new Separator { Style = (Style)menuStyles["Line"] });
        }

        // ---- tray icon ----
        // A broadcast mark: a red dot between a pair of waves. Live: the dot blinks and the waves flash after it.
        // Not live: only the dot breathes, slowly. Clicking it opens the same menu as the card, for when the card is
        // behind windows or click-through.

        // 15 frames a second keeps the fade smooth; each frame costs Explorer a tiny redraw of the tray.
        const int IdleFps = 15, LiveFps = 15;
        Gdi.Icon[] idleFrames, liveFrames, shownFrames;
        readonly System.Collections.Generic.List<IntPtr> iconHandles = new System.Collections.Generic.List<IntPtr>();
        DispatcherTimer trayTimer;
        int trayFrame;

        public void ShowTrayIcon()
        {
            var size = (int)Math.Round(16 * GetDpiForSystem() / 96.0);   // the taskbar's scale: 16 px at 100%
            idleFrames = Frames(size, false, IdleFps * 5 / 2);            // one breath every 2.5 s
            liveFrames = Frames(size, true, LiveFps * 3 / 2);             // one blink every 1.5 s
            shownFrames = idleFrames;
            tray = new System.Windows.Forms.NotifyIcon { Icon = idleFrames[0], Text = TrayText(false), Visible = true };
            tray.MouseUp += (o, e) =>
            {
                SetForegroundWindow(Handle);
                Menu.PlacementTarget = root;
                Menu.Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint;
                Menu.IsOpen = true;
            };
            trayTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1000.0 / IdleFps) };
            trayTimer.Tick += (o, e) =>
            {
                trayFrame = (trayFrame + 1) % shownFrames.Length;
                tray.Icon = shownFrames[trayFrame];
            };
            trayTimer.Start();
            SetTrayLive(live == true && problem == null);
        }

        void SetTrayLive(bool on)
        {
            if (tray == null) return;
            var frames = on ? liveFrames : idleFrames;
            if (frames == shownFrames) return;
            shownFrames = frames;
            trayFrame = 0;
            trayTimer.Interval = TimeSpan.FromMilliseconds(1000.0 / (on ? LiveFps : IdleFps));
            tray.Text = TrayText(on);
        }

        // Windows allows 63 letters here
        string TrayText(bool on)
        {
            var text = channel + (on ? " is live" : "") + " - YT Live Count";
            return text.Length < 64 ? text : text.Substring(0, 63);
        }

        void HideTrayIcon()
        {
            if (trayTimer != null) trayTimer.Stop();
            if (tray != null) tray.Dispose();
            foreach (var h in iconHandles) DestroyIcon(h);
            iconHandles.Clear();
        }

        Gdi.Icon[] Frames(int size, bool isLive, int count)
        {
            var frames = new Gdi.Icon[count];
            for (var i = 0; i < count; i++)
                using (var bmp = DrawMark(size, isLive, i / (double)count))
                {
                    var h = bmp.GetHicon();
                    iconHandles.Add(h);
                    frames[i] = Gdi.Icon.FromHandle(h);
                }
            return frames;
        }

        // The tray's small version of the mark, on a 16-unit grid scaled to the icon's pixel size: a 6-unit dot and
        // one pair of 2-unit waves, so at 16 px every edge sits on whole pixels. t runs 0..1 through one cycle.
        public static Gdi.Bitmap DrawMark(int size, bool isLive, double t)
        {
            var glow = Smooth(0.5 + 0.5 * Math.Cos(t * 2 * Math.PI));   // 1 at the start of the cycle, 0 halfway
            double dot, waves;
            if (isLive) { dot = 0.35 + 0.65 * glow; waves = 0.5 + 0.5 * Wave(t, 0.1); }   // the waves light up just after the dot
            else { dot = 0.45 + 0.55 * glow; waves = 0.45; }                               // calmer: only the dot breathes

            var bmp = new Gdi.Bitmap(size, size, Gdi.Imaging.PixelFormat.Format32bppArgb);
            using (var g = Gdi.Graphics.FromImage(bmp))
            {
                g.SmoothingMode = Gdi.Drawing2D.SmoothingMode.AntiAlias;
                g.PixelOffsetMode = Gdi.Drawing2D.PixelOffsetMode.HighQuality;
                g.ScaleTransform(size / 16f, size / 16f);
                var a = (int)(dot * 255);
                using (var b = new Gdi.SolidBrush(Gdi.Color.FromArgb(a, 245, 10, 10)))
                    g.FillEllipse(b, 5f, 5f, 6f, 6f);
                Waves(g, waves, 2f, 12f, 84f);
            }
            return bmp;
        }

        static void Waves(Gdi.Graphics g, double alpha, float at, float across, float sweep)
        {
            using (var pen = new Gdi.Pen(Gdi.Color.FromArgb((int)(alpha * 255), 255, 255, 255), 2f))
            {
                pen.StartCap = pen.EndCap = Gdi.Drawing2D.LineCap.Round;
                g.DrawArc(pen, at, at, across, across, 180 - sweep / 2, sweep);
                g.DrawArc(pen, at, at, across, across, -sweep / 2, sweep);
            }
        }

        // a pulse of light that rises and falls once, starting at `start` in the cycle
        static double Wave(double t, double start)
        {
            var d = t - start;
            if (d < 0) d += 1;
            return d < 0.5 ? Math.Sin(d / 0.5 * Math.PI) : 0;
        }

        static double Smooth(double x) { return x * x * (3 - 2 * x); }

        // ---- start with Windows: the usual per-user "Run" entry, only while ticked ----

        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

        static string StartupCommand { get { return "\"" + Assembly.GetExecutingAssembly().Location + "\""; } }

        public bool StartsWithWindows()
        {
            using (var key = Registry.CurrentUser.OpenSubKey(RunKey))
                return key != null && StartupCommand.Equals(key.GetValue(StartupName) as string, StringComparison.OrdinalIgnoreCase);
        }

        void ToggleStartup()
        {
            var on = StartsWithWindows();
            try
            {
                using (var key = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (on) key.DeleteValue(StartupName, false);
                    else key.SetValue(StartupName, StartupCommand);
                }
            }
            catch (UnauthorizedAccessException) { }
            catch (System.Security.SecurityException) { }
            catch (IOException) { }
        }

        // ---- settings ----

        public void Apply()
        {
            if (Desktop)
            {
                // owned by the desktop, so "show desktop" keeps it; the hook holds it under every app
                Window.Topmost = false;
                SetWindowLongPtr(Handle, -8, FindWindow("Progman", null));
                SetWindowPos(Handle, new IntPtr(1), 0, 0, 0, 0, 0x0013);
            }
            else
            {
                SetWindowLongPtr(Handle, -8, normalOwner);
                Window.Topmost = false;
                Window.Topmost = true;
            }

            var style = GetWindowLongPtr(Handle, -20).ToInt64();
            SetWindowLongPtr(Handle, -20, new IntPtr(ClickThrough ? style | 0x20L : style & ~0x20L));
            CaptureHidingWorks = SetWindowDisplayAffinity(Handle, HideFromCapture ? 0x11u : 0u) || !HideFromCapture;
            line.Visibility = SubLine ? Visibility.Visible : Visibility.Collapsed;
            if (Locked || !HoverFrame) grip.BeginAnimation(UIElement.OpacityProperty, Ease(0, 0.2));
            grip.IsHitTestVisible = !Locked && HoverFrame;
            Paint(false);
        }

        // With the background off only the lettering shows; a faint frame appears on hover, as on the clock.
        void Paint(bool hover)
        {
            var frame = (Border)card;
            byte fill, edge;
            var tone = Colors.Black;
            if (Background) { fill = 0x52; edge = (byte)(hover ? 0x52 : 0x2E); }
            else if (hover) { fill = 0x0A; edge = 0x2E; tone = Colors.White; }
            else { fill = 0x01; edge = 0x00; } // 1/255: invisible, but the card can still be grabbed
            frame.Background = new SolidColorBrush(Color.FromArgb(fill, tone.R, tone.G, tone.B));
            frame.BorderBrush = new SolidColorBrush(Color.FromArgb(edge, 255, 255, 255));
        }

        IntPtr KeepAtBack(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == 0x0046 && Desktop) // WM_WINDOWPOSCHANGING
            {
                var pos = (WINDOWPOS)Marshal.PtrToStructure(lParam, typeof(WINDOWPOS));
                pos.insertAfter = new IntPtr(1); // HWND_BOTTOM
                pos.flags &= ~0x0004u;
                Marshal.StructureToPtr(pos, lParam, false);
            }
            return IntPtr.Zero;
        }

        public void LoadSettings()
        {
            if (!File.Exists(SettingsFile)) return;
            foreach (var row in File.ReadAllLines(SettingsFile))
            {
                var on = row.EndsWith("=1");
                var name = row.Split('=')[0];
                if (name == "desktop") Desktop = on;
                else if (name == "locked") Locked = on;
                else if (name == "clickthrough") ClickThrough = on;
                else if (name == "hidefromcapture") HideFromCapture = on;
                else if (name == "background") Background = on;
                else if (name == "subline") SubLine = on;
                else if (name == "hoverframe") HoverFrame = on;
            }
        }

        public static string SavedChannel()
        {
            if (!File.Exists(SettingsFile)) return null;
            var row = File.ReadAllLines(SettingsFile).FirstOrDefault(l => l.StartsWith("channel="));
            return row == null ? null : Channel.Parse(row.Substring(8));
        }

        public static void SaveChannel(string channel)
        {
            try { Directory.CreateDirectory(Log.Folder); File.AppendAllText(SettingsFile, "channel=" + channel + Environment.NewLine); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        bool asking;

        void ChangeChannel()
        {
            if (asking) return;
            asking = true;
            string chosen;
            try { chosen = ChannelWindow.Ask(channel); }
            finally { asking = false; }
            if (chosen == null || chosen == channel) return;
            channel = chosen;
            Log.Write("channel changed to " + channel);
            SaveSettings();
            live = null;
            viewers = null;
            subsLabel = videoId = null;
            fails = 0;
            SetProblem(null);
            Render();
            if (tray != null) tray.Text = TrayText(false);
            nextPage = DateTime.MinValue;
        }

        void SaveSettings()
        {
            Func<bool, string> bit = b => b ? "1" : "0";
            try
            {
                Directory.CreateDirectory(Log.Folder);
                File.WriteAllLines(SettingsFile, new[] { "channel=" + channel,
                    "desktop=" + bit(Desktop), "locked=" + bit(Locked), "clickthrough=" + bit(ClickThrough),
                    "hidefromcapture=" + bit(HideFromCapture), "background=" + bit(Background), "subline=" + bit(SubLine), "hoverframe=" + bit(HoverFrame) });
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        // ---- drag, resize, hover ----

        void WireMouse()
        {
            card.MouseLeftButtonDown += (o, e) => { if (Locked) return; Window.DragMove(); SavePosition(); };

            root.MouseEnter += (o, e) => { if (!Locked && HoverFrame) ShowGrip(true); };
            root.MouseLeave += (o, e) => { if (!grip.IsMouseCaptured) ShowGrip(false); };

            // the corner handle: drag right or down to grow
            grip.MouseLeftButtonDown += (o, e) =>
            {
                resizeFrom = Window.PointToScreen(e.GetPosition(Window));
                resizeScale = Scale;
                resizeWidth = root.ActualWidth * Scale;
                grip.CaptureMouse();
                e.Handled = true;
            };
            grip.MouseMove += (o, e) =>
            {
                if (!grip.IsMouseCaptured) return;
                var now = Window.PointToScreen(e.GetPosition(Window));
                var dpi = PresentationSource.FromVisual(Window).CompositionTarget.TransformToDevice.M11;
                var d = Math.Max(now.X - resizeFrom.X, (now.Y - resizeFrom.Y) * 1.6) / dpi;
                SetScale(resizeScale * (1 + d / resizeWidth));
            };
            grip.MouseLeftButtonUp += (o, e) =>
            {
                grip.ReleaseMouseCapture();
                SavePosition();
                if (!root.IsMouseOver) ShowGrip(false);
            };
            root.MouseWheel += (o, e) => { if (Locked) return; SetScale(e.Delta > 0 ? Scale * 1.06 : Scale / 1.06); SavePosition(); };
        }

        public void SetScale(double s)
        {
            Scale = Math.Max(0.6, Math.Min(3, s));
            root.LayoutTransform = new ScaleTransform(Scale, Scale);
        }

        void ShowGrip(bool on)
        {
            grip.BeginAnimation(UIElement.OpacityProperty, Ease(on ? 1 : 0, 0.3));
            Paint(on);
        }

        // ---- motion ----

        // The clock's easing curve, cubic-bezier(.22,.8,.24,1).
        static DoubleAnimationUsingKeyFrames Ease(double to, double seconds, double? from = null, double delay = 0)
        {
            var a = new DoubleAnimationUsingKeyFrames();
            if (from != null) a.KeyFrames.Add(new DiscreteDoubleKeyFrame(from.Value, KeyTime.FromTimeSpan(TimeSpan.Zero)));
            if (from != null && delay > 0)
                a.KeyFrames.Add(new DiscreteDoubleKeyFrame(from.Value, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(delay))));
            a.KeyFrames.Add(new SplineDoubleKeyFrame(to, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(delay + seconds)),
                new KeySpline(0.22, 0.8, 0.24, 1)));
            return a;
        }

        void Enter()
        {
            root.BeginAnimation(UIElement.OpacityProperty, Ease(1, 1.2, 0));
            root.RenderTransform.BeginAnimation(TranslateTransform.YProperty, Ease(0, 1.2, 8));
        }

        TextBlock Glyph(string text, FontFamily font, double size)
        {
            return new TextBlock
            {
                Text = text, FontFamily = font, FontSize = size, Foreground = Brushes.White,
                FontWeight = font == quicksand ? FontWeights.Bold : FontWeights.Normal,
                HorizontalAlignment = HorizontalAlignment.Center
            };
        }

        // letters rise in one after another, like the day name on the clock
        void SetWord(string text)
        {
            if (text == wordText) return;
            wordText = text;
            word.Children.Clear();
            for (var i = 0; i < text.Length; i++)
            {
                var letter = Glyph(text[i] == ' ' ? "  " : text[i].ToString(), anurati ?? quicksand, anurati == null ? 19 : 23);
                letter.Margin = new Thickness(0, 0, i == text.Length - 1 ? 0 : 7, 0);
                var move = new TranslateTransform();
                letter.RenderTransform = move;
                var blur = new BlurEffect { Radius = 0 };
                letter.Effect = blur;
                var delay = i * 0.06;
                letter.BeginAnimation(UIElement.OpacityProperty, Ease(1, 0.9, 0, delay));
                move.BeginAnimation(TranslateTransform.YProperty, Ease(0, 0.9, 10, delay));
                var sharpen = Ease(0, 0.9, 2, delay);
                sharpen.Completed += (o, e) => letter.Effect = null;
                blur.BeginAnimation(BlurEffect.RadiusProperty, sharpen);
                word.Children.Add(letter);
            }
        }

        // each digit sits in its own slot; a changed one rolls up and out while the new one rises in
        void SetNumber(string text)
        {
            if (text == numberText) return;
            var rebuild = text.Length != numberText.Length;
            var old = numberText;
            numberText = text;
            if (rebuild)
            {
                number.Children.Clear();
                for (var i = 0; i < text.Length; i++)
                    number.Children.Add(new Grid { Height = DigitSize * 1.25, ClipToBounds = true });
            }
            for (var i = 0; i < text.Length; i++)
            {
                if (!rebuild && old[i] == text[i]) continue;
                Roll((Grid)number.Children[i], text[i].ToString());
            }
        }

        void Roll(Grid cell, string text)
        {
            var height = DigitSize * 1.25;
            // a slot can go from a digit to a comma or an M without the text length changing
            cell.Width = DigitSize * (text == "," || text == "." ? 0.3 : text == "M" ? 0.92 : 0.64);
            if (cell.Children.Count > 0)
            {
                var leaving = (TextBlock)cell.Children[cell.Children.Count - 1];
                var up = Ease(-height, 0.5);
                up.Completed += (o, e) => cell.Children.Remove(leaving);
                leaving.RenderTransform.BeginAnimation(TranslateTransform.YProperty, up);
                leaving.BeginAnimation(UIElement.OpacityProperty, Ease(0, 0.3));
            }
            var glyph = Glyph(text, quicksand, DigitSize);
            var move = new TranslateTransform();
            glyph.RenderTransform = move;
            cell.Children.Add(glyph);
            move.BeginAnimation(TranslateTransform.YProperty, Ease(0, 0.5, height));
            glyph.BeginAnimation(UIElement.OpacityProperty, Ease(1, 0.2, 0));
        }

        // the small spaced-out line, like the date on the clock
        void SetLine(string text)
        {
            if (text == lineText) return;
            lineText = text;
            line.Children.Clear();
            foreach (var ch in text)
            {
                var letter = Glyph(ch == ' ' ? " " : ch.ToString(), quicksand, 12);
                letter.Margin = new Thickness(0, 0, 2.4, 0);
                line.Children.Add(letter);
            }
            line.BeginAnimation(UIElement.OpacityProperty, Ease(1, 0.6, 0));
        }

        void Pulse(bool on)
        {
            if (on == pulsing) return;
            pulsing = on;
            if (!on) { dot.BeginAnimation(UIElement.OpacityProperty, null); return; }
            var breathe = new DoubleAnimation(1.0, 0.3, TimeSpan.FromSeconds(1.4))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
            };
            Timeline.SetDesiredFrameRate(breathe, 20); // a slow pulse looks the same and costs far less CPU
            dot.BeginAnimation(UIElement.OpacityProperty, breathe);
        }

        // ---- data ----
        // One public page holds everything: the channel's /live address is the stream while live (viewers, and the
        // subscriber label beside the channel name) and the channel page otherwise (the exact subscriber count).
        // YouTube refreshes its viewer number about every 7-10 s, so while live the card reads it every 10 s.

        const int PageSeconds = 20, LivePageSeconds = 10;

        static readonly Regex CanonicalRx = new Regex("<link rel=\"canonical\" href=\"https://www\\.youtube\\.com/(watch\\?v=|channel/)([\\w-]+)\"");
        // YouTube marks a live stream in one of two ways, depending on which page version it serves: an explicit
        // "isLiveNow" (true while live, false once ended or still upcoming), or only "isLive" inside the viewer count.
        static readonly Regex LiveNowRx = new Regex("\"isLiveNow\":(true|false)");
        static readonly Regex CountIsLiveRx = new Regex("\"videoViewCountRenderer\":\\{.{0,300}?\"isLive\":true");
        static readonly Regex TitleRx = new Regex("<title>([^<]{0,120})");
        static readonly Regex ExactSubsRx = new Regex("\"FollowAction\"\\},\"userInteractionCount\":\"?(\\d+)");
        static readonly Regex SubsLabelRx = new Regex("\"subscriberCountText\":\\{.{0,200}?\"simpleText\":\"([\\d.,]+[KMB]?) subscribers?\"");
        static readonly Regex ViewersRx = new Regex("\"videoViewCountRenderer\":\\{.{0,600}?\"originalViewCount\":\"(\\d+)\"");
        static readonly Regex WatchingRx = new Regex("\"viewCount\":\\{\"(?:simpleText\":\"|runs\":\\[\\{\"text\":\")([\\d,]+)(?: |\"\\},\\{\"text\":\" )watching");

        void Poll()
        {
            var now = DateTime.UtcNow;
            if (pageBusy || now < nextPage) return;
            nextPage = now.AddSeconds(live == true ? LivePageSeconds : PageSeconds);
            RefreshPage();
        }

        void RefreshSoon(string why)
        {
            Log.Write(why + ": checking again");
            fails = 0;
            var soon = DateTime.UtcNow.AddSeconds(3);
            if (soon < nextPage) nextPage = soon;
        }

        async void RefreshPage()
        {
            pageBusy = true;
            try
            {
                var asked = channel;
                var html = await Fetch(Channel.Address(asked) + "/live?hl=en");
                if (asked != channel)                     // changed while this page was on its way
                {
                    SetProblem(null);
                    nextPage = DateTime.MinValue;
                    return;
                }
                if (html != null) ReadPage(html);
            }
            finally { pageBusy = false; }
            Render();
            WriteObsFile();
        }

        // For an overlay in OBS, which cannot fetch YouTube pages itself. Only written when somebody made this folder.
        static readonly string ObsFile = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "Videos", "OBS", "screens", "ytcount.json");

        void WriteObsFile()
        {
            if (Log.Testing || !Directory.Exists(System.IO.Path.GetDirectoryName(ObsFile))) return;
            try
            {
                var json = "{\"subs\":\"" + (subsLabel ?? "") + "\",\"live\":" + (live == true ? "true" : "false")
                    + ",\"viewers\":" + (viewers.HasValue ? viewers.Value.ToString(CultureInfo.InvariantCulture) : "null")
                    + ",\"ok\":" + (problem == null ? "true" : "false")
                    + ",\"t\":" + ((long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds).ToString(CultureInfo.InvariantCulture) + "}";
                var tmp = ObsFile + ".tmp";
                File.WriteAllText(tmp, json);
                if (File.Exists(ObsFile)) File.Replace(tmp, ObsFile, null); else File.Move(tmp, ObsFile);
            }
            catch (IOException) { }               // OBS overlay is optional: never let it break the card
            catch (UnauthorizedAccessException) { }
        }

        async Task<string> Fetch(string url)
        {
            try
            {
                using (var response = await client.GetAsync(url))
                {
                    if ((int)response.StatusCode == 429)
                    {
                        // YouTube asked us to slow down: wait a couple of minutes rather than keep asking
                        nextPage = DateTime.UtcNow.AddMinutes(2);
                        Log.Write("YouTube said too many requests (429); waiting 2 minutes");
                    }
                    if (response.StatusCode == HttpStatusCode.NotFound)
                    {
                        nextPage = DateTime.UtcNow.AddMinutes(1);
                        SetProblem("CHANNEL NOT FOUND");
                        return null;
                    }
                    response.EnsureSuccessStatusCode();
                    return await response.Content.ReadAsStringAsync();
                }
            }
            catch (Exception ex)
            {
                // a failed refresh must never close the card: note it and try again next round
                if (!(ex is HttpRequestException || ex is TaskCanceledException || ex is IOException || ex is InvalidOperationException)) throw;
                Log.Write("could not reach YouTube: " + (ex is TaskCanceledException ? "timed out" : ex.Message));
                if (++fails >= 2) SetProblem("NO CONNECTION");
                return null;
            }
        }

        void ReadPage(string html)
        {
            var canonical = CanonicalRx.Match(html);
            if (!canonical.Success)
            {
                // keep the page so the log can say what YouTube sent instead (a consent or "unusual traffic" page)
                var title = TitleRx.Match(html);
                Log.Write("page not readable, title: " + (title.Success ? title.Groups[1].Value : "(none)") + ", " + html.Length + " chars");
                Log.Keep("last-unreadable-page.html", html);
                SetProblem("CANNOT READ YOUTUBE");
                return;
            }
            fails = 0;
            SetProblem(null);

            var wasLive = live;
            var isWatch = canonical.Groups[1].Value == "watch?v=";
            var liveNow = LiveNowRx.Match(html);
            live = isWatch && (liveNow.Success ? liveNow.Groups[1].Value == "true" : CountIsLiveRx.IsMatch(html));
            videoId = live.Value ? canonical.Groups[2].Value : null;
            viewers = live.Value ? Viewers(html) : null;
            if (live.Value && wasLive != true) nextPage = DateTime.UtcNow.AddSeconds(LivePageSeconds);
            if (live != wasLive)
                Log.Write(live.Value
                    ? "LIVE: stream " + videoId + ", " + (viewers.HasValue ? viewers + " watching" : "viewer count not found")
                      + " (marked by " + (liveNow.Success ? "isLiveNow" : "the viewer count") + ")"
                    : "not live" + (isWatch ? " (stream page, ended or upcoming)" : ""));
            else if (live.Value && viewers == null) Log.Write("live, but no viewer count on the page");

            // big pages pile up in memory between collections; tidy up now and then (every 5-10 minutes)
            if (++pagesRead % 30 == 0)
            {
                GCSettings.LargeObjectHeapCompactionMode = GCLargeObjectHeapCompactionMode.CompactOnce;
                GC.Collect();
            }

            // subscribers: the exact count on the channel page, or the label beside the channel name on a stream
            var exact = ExactSubsRx.Match(html);
            var before = subsLabel;
            if (exact.Success) subsLabel = FormatSubs(long.Parse(exact.Groups[1].Value));
            else
            {
                var label = SubsLabelRx.Match(html);
                if (label.Success) subsLabel = label.Groups[1].Value;
                else Log.Write("no subscriber count on the page");
            }
            if (subsLabel != before) Log.Write("subscribers: " + subsLabel);
        }

        void SetProblem(string text)
        {
            if (text == problem) return;
            Log.Write(text == null ? "back to normal" : "showing " + text);
            problem = text;
        }

        static long? Viewers(string text)
        {
            var m = ViewersRx.Match(text);
            if (m.Success) return long.Parse(m.Groups[1].Value);
            m = WatchingRx.Match(text);
            if (m.Success) return long.Parse(m.Groups[1].Value.Replace(",", ""));
            return null;
        }

        static string FormatSubs(long n)
        {
            var culture = CultureInfo.GetCultureInfo("en-US");
            return n >= 1000000 ? (n / 1000000.0).ToString("0.##", culture) + "M" : n.ToString("N0", culture);
        }

        void Render()
        {
            var culture = CultureInfo.GetCultureInfo("en-US");
            var subsText = subsLabel ?? "-";
            var isLive = live == true;

            SetWord(problem != null ? "NO SIGNAL" : isLive ? "LIVE" : live == null ? "CHECKING" : "NOT LIVE");
            SetNumber(!isLive ? subsText : viewers == null ? "-" : viewers.Value.ToString("N0", culture));
            SetLine(problem != null ? problem
                : !isLive ? "SUBSCRIBERS"
                : (viewers == null ? "VIEWERS HIDDEN" : "WATCHING") + "  \u00B7  " + subsText + " SUBS");
            dot.Visibility = isLive && problem == null ? Visibility.Visible : Visibility.Collapsed;
            card.Opacity = problem != null ? 0.7 : 1.0;
            Pulse(isLive && problem == null);
            SetTrayLive(isLive && problem == null);
        }

        // ---- where it sits ----

        IntPtr Handle { get { return new WindowInteropHelper(Window).Handle; } }

        void Move(int x, int y)
        {
            SetWindowPos(Handle, IntPtr.Zero, x, y, 0, 0, 0x0015); // keep size and z-order, don't take focus
        }

        // Last spot and size; otherwise top right of the main screen.
        void RestorePosition()
        {
            int x = 0, y = 0;
            var saved = false;
            if (File.Exists(PositionFile))
            {
                var parts = File.ReadAllText(PositionFile).Trim().Split(',');
                saved = parts.Length >= 2 && int.TryParse(parts[0], out x) && int.TryParse(parts[1], out y);
                double s;
                if (parts.Length >= 3 && double.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out s))
                    SetScale(s);
            }
            if (saved)
                foreach (var s in Screen.AllScreens)
                    if (s.Bounds.Contains(x + 30, y + 30)) { Move(x, y); return; }
            MoveToDefault();
        }

        void KeepOnScreen()
        {
            RECT r;
            GetWindowRect(Handle, out r);
            var card = new Gdi.Rectangle(r.Left + 20, r.Top + 20, Math.Max(1, r.Right - r.Left - 40), Math.Max(1, r.Bottom - r.Top - 40));
            foreach (var s in Screen.AllScreens)
                if (s.WorkingArea.IntersectsWith(card)) return;
            Log.Write("screens changed and the card was off every screen: moved it back");
            MoveToDefault();
        }

        void MoveToDefault()
        {
            var screen = Screen.PrimaryScreen;
            var area = screen.WorkingArea;
            Move(area.Left + 40, area.Top + 40);
            Window.UpdateLayout();
            RECT r;
            GetWindowRect(Handle, out r);
            Move(area.Right - (r.Right - r.Left) - 16, area.Top + 16);
        }

        public void SavePosition()
        {
            RECT r;
            GetWindowRect(Handle, out r);
            try { Directory.CreateDirectory(Log.Folder); File.WriteAllText(PositionFile, r.Left + "," + r.Top + "," + Scale.ToString("0.###", CultureInfo.InvariantCulture)); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        [STAThread]
        static void Main(string[] args)
        {
            Log.Write("started, version " + Assembly.GetExecutingAssembly().GetName().Version);
            bool isNew;
            using (new Mutex(true, @"Local\YTCountWidget", out isNew))
            {
                if (!isNew) return;
                // A card this small doesn't need the graphics card; leave it to the game and the stream.
                RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;
                var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                var saved = Card.SavedChannel();
                var channel = saved ?? ChannelWindow.Ask(null);
                if (channel == null) return;              // closed without choosing: it asks again next time
                if (saved == null) Card.SaveChannel(channel);
                Action start = null;
                start = () =>
                {
                    var card = new Card(Card.SavedChannel() ?? channel);
                    var asked = false;
                    card.Window.Closing += (o, e) => asked = true;
                    card.Window.Closed += (o, e) =>
                    {
                        if (asked) { app.Shutdown(); return; }
                        var wait = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
                        wait.Tick += (o2, e2) => { wait.Stop(); start(); };
                        wait.Start();
                    };
                    card.Window.Show();
                    card.ShowTrayIcon();
                };
                start();
                app.Run();
            }
        }
    }

    // A short diary in %LOCALAPPDATA%\YT Live Count\log.txt: what the card saw and when, so a missed live count
    // can be traced afterwards. Only changes are written, never every check; it rolls over at 256 KB.
    static class Log
    {
        // YTCOUNT_DATA: another folder for tests, away from the real settings
        public static readonly bool Testing = Environment.GetEnvironmentVariable("YTCOUNT_DATA") != null;
        public static readonly string Folder = Environment.GetEnvironmentVariable("YTCOUNT_DATA") ?? System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "YT Live Count");

        public static void Write(string text)
        {
            try
            {
                Directory.CreateDirectory(Folder);
                var file = System.IO.Path.Combine(Folder, "log.txt");
                if (File.Exists(file) && new FileInfo(file).Length > 256 * 1024)
                    File.Copy(file, System.IO.Path.Combine(Folder, "log.old.txt"), true);
                if (File.Exists(file) && new FileInfo(file).Length > 256 * 1024) File.Delete(file);
                File.AppendAllText(file, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + "  " + text + Environment.NewLine);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        public static void Keep(string name, string content)
        {
            try { Directory.CreateDirectory(Folder); File.WriteAllText(System.IO.Path.Combine(Folder, name), content); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
