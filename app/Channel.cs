// Which channel the card shows: reading what somebody typed, checking it with YouTube, and the window that asks.
using System;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;

namespace YTCount
{
    static class Channel
    {
        static readonly Regex SiteRx = new Regex(@"^(?:https?://)?(?:(?:www|m|studio)\.)?youtube\.com/", RegexOptions.IgnoreCase);
        static readonly Regex IdRx = new Regex(@"^UC[\w-]{22}$");
        static readonly Regex NameRx = new Regex("^[^\\s/?#&=\"'<>@:%\\\\]{1,60}$");

        // "@name", "name", a channel ID or any link to the channel, as the part of the address after youtube.com/.
        // null when it isn't a channel.
        public static string Parse(string text)
        {
            text = (text ?? "").Trim();
            var link = SiteRx.Match(text);
            if (link.Success) text = text.Substring(link.Length);
            else if (text.Contains("/") && !Regex.IsMatch(text, "^(@|channel/|c/|user/)")) return null;
            text = Uri.UnescapeDataString(text.Split('?', '#')[0]);
            var parts = text.Split('/');
            if (parts.Length > 1 && (parts[0] == "channel" || parts[0] == "c" || parts[0] == "user"))
            {
                if (parts[0] == "channel") return IdRx.IsMatch(parts[1]) ? "channel/" + parts[1] : null;
                return NameRx.IsMatch(parts[1]) ? parts[0] + "/" + parts[1] : null;
            }
            if (IdRx.IsMatch(parts[0])) return "channel/" + parts[0];
            if (link.Success && !parts[0].StartsWith("@")) return null;      // youtube.com/watch and the like
            var name = parts[0].TrimStart('@');
            return NameRx.IsMatch(name) ? "@" + name : null;
        }

        public static string Address(string channel)
        {
            var slash = channel.IndexOf('/');
            var name = Uri.EscapeDataString(channel.Substring(slash + 1).TrimStart('@'));
            return "https://www.youtube.com/" + (slash < 0 ? "@" : channel.Substring(0, slash + 1)) + name;
        }

        public static HttpClient NewClient()
        {
            var client = new HttpClient(new HttpClientHandler
            {
                AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
                UseCookies = false
            }) { Timeout = TimeSpan.FromSeconds(15) };
            client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent",
                "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0 Safari/537.36");
            client.DefaultRequestHeaders.TryAddWithoutValidation("Accept-Language", "en-US,en");
            client.DefaultRequestHeaders.TryAddWithoutValidation("Cookie", "SOCS=CAI");
            return client;
        }

        // null when the channel is there, otherwise what is wrong
        public static async Task<string> Check(string channel)
        {
            try
            {
                using (var client = NewClient())
                using (var response = await client.GetAsync(Address(channel) + "/live?hl=en", HttpCompletionOption.ResponseHeadersRead))
                {
                    if (response.StatusCode == HttpStatusCode.NotFound) return "YouTube has no channel called " + channel + ". Check the spelling.";
                    return response.IsSuccessStatusCode ? null : "YouTube didn't answer properly. Try again in a minute.";
                }
            }
            catch (HttpRequestException) { return "Couldn't reach YouTube. Check your internet connection."; }
            catch (TaskCanceledException) { return "YouTube took too long to answer. Try again."; }
        }
    }

    class ChannelWindow
    {
        const string Xaml = @"
<Window xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
        xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
        Title='YT Live Count - choose a channel' Width='440' SizeToContent='Height' WindowStyle='None' AllowsTransparency='True'
        Background='Transparent' ResizeMode='NoResize' WindowStartupLocation='CenterScreen' Topmost='True'
        TextElement.FontFamily='Segoe UI Variable Text, Segoe UI' TextElement.Foreground='White'>
  <Window.Resources>
    <Style TargetType='Button'>
      <Setter Property='Cursor' Value='Hand'/>
      <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
      <Setter Property='Template'>
        <Setter.Value>
          <ControlTemplate TargetType='Button'>
            <Border x:Name='B' Background='#00FFFFFF' BorderBrush='#00FFFFFF' BorderThickness='1.5' CornerRadius='10' Padding='16,9'>
              <ContentPresenter HorizontalAlignment='Center' TextElement.Foreground='#BBBBBB'/>
            </Border>
            <ControlTemplate.Triggers>
              <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='B' Property='Background' Value='#1FFFFFFF'/></Trigger>
              <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='B' Property='BorderBrush' Value='#80FFFFFF'/></Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>
    <Style x:Key='Main' TargetType='Button'>
      <Setter Property='Cursor' Value='Hand'/>
      <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
      <Setter Property='Template'>
        <Setter.Value>
          <ControlTemplate TargetType='Button'>
            <Border x:Name='B' Background='White' BorderBrush='White' BorderThickness='1.5' CornerRadius='10' Padding='24,9'>
              <ContentPresenter HorizontalAlignment='Center' TextElement.Foreground='Black' TextElement.FontWeight='SemiBold'/>
            </Border>
            <ControlTemplate.Triggers>
              <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='B' Property='Background' Value='#E6E6E6'/></Trigger>
              <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='B' Property='BorderBrush' Value='#888888'/></Trigger>
              <Trigger Property='IsEnabled' Value='False'><Setter TargetName='B' Property='Opacity' Value='0.4'/></Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>
    <Style TargetType='TextBox'>
      <Setter Property='Foreground' Value='White'/>
      <Setter Property='CaretBrush' Value='White'/>
      <Setter Property='SelectionBrush' Value='#5A8FFF'/>
      <Setter Property='FontSize' Value='15'/>
      <Setter Property='Template'>
        <Setter.Value>
          <ControlTemplate TargetType='TextBox'>
            <Border x:Name='B' Background='#14FFFFFF' BorderBrush='#40FFFFFF' BorderThickness='1.5' CornerRadius='10' Padding='12,10'>
              <ScrollViewer x:Name='PART_ContentHost'/>
            </Border>
            <ControlTemplate.Triggers>
              <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='B' Property='BorderBrush' Value='White'/></Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>
  </Window.Resources>
  <Border Background='#FA0B0B0D' BorderBrush='#33FFFFFF' BorderThickness='1' CornerRadius='18' Padding='28,26,28,22' Margin='12'>
    <Border.Effect><DropShadowEffect BlurRadius='24' ShadowDepth='4' Opacity='0.5'/></Border.Effect>
    <StackPanel>
      <TextBlock Text='Which channel?' FontSize='20' FontWeight='SemiBold'/>
      <TextBlock Text='Type its @name, or paste a link to the channel.' Margin='0,4,0,0' FontSize='13' Foreground='#A6A6A6' TextWrapping='Wrap'/>
      <Grid Margin='0,20,0,0'>
        <TextBox x:Name='Name' AutomationProperties.Name='Channel'/>
        <TextBlock x:Name='Hint' Text='@yourchannel' FontSize='15' Foreground='#777777' Margin='16,0,0,0' VerticalAlignment='Center' IsHitTestVisible='False'/>
      </Grid>
      <TextBlock x:Name='Status' Margin='2,12,0,0' FontSize='13' Foreground='#BBBBBB' TextWrapping='Wrap' MinHeight='36'/>
      <DockPanel Margin='0,10,0,0' LastChildFill='False'>
        <Button x:Name='Go' DockPanel.Dock='Right' Style='{StaticResource Main}' Content='Show it' IsDefault='True'/>
        <Button x:Name='Cancel' DockPanel.Dock='Right' Margin='0,0,8,0' Content='Cancel' IsCancel='True'/>
      </DockPanel>
    </StackPanel>
  </Border>
</Window>";

        // Asks for a channel until YouTube knows it. null when the window was closed instead.
        public static string Ask(string current)
        {
            var window = (Window)XamlReader.Parse(Xaml);
            var name = (TextBox)window.FindName("Name");
            var hint = (TextBlock)window.FindName("Hint");
            var status = (TextBlock)window.FindName("Status");
            var go = (Button)window.FindName("Go");
            string chosen = null;

            name.TextChanged += (o, e) =>
            {
                hint.Visibility = name.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
                status.Text = "";
            };
            name.Text = current ?? "";
            window.MouseLeftButtonDown += (o, e) => { if (e.ButtonState == MouseButtonState.Pressed) window.DragMove(); };
            window.Loaded += (o, e) => { window.Activate(); name.Focus(); name.SelectAll(); };
            go.Click += async (o, e) =>
            {
                var channel = Channel.Parse(name.Text);
                if (channel == null)
                {
                    status.Text = name.Text.Trim().Length == 0 ? "Type a channel first."
                        : "That isn't a channel. Open the channel on YouTube and copy its link, or type its @name.";
                    name.Focus();
                    return;
                }
                go.IsEnabled = false;
                name.IsReadOnly = true;
                status.Text = "Looking for it on YouTube…";
                var wrong = await Channel.Check(channel);
                if (!window.IsVisible) return;                                // closed while it was looking
                if (wrong == null) { chosen = channel; window.Close(); return; }
                go.IsEnabled = true;
                name.IsReadOnly = false;
                status.Text = wrong;
                name.Focus();
                name.SelectAll();
            };
            window.ShowDialog();
            return chosen;
        }
    }
}
