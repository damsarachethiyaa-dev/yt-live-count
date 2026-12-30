using System; using System.IO; using System.Linq; using System.Threading.Tasks; using System.Windows; using System.Windows.Controls; using System.Windows.Controls.Primitives; using System.Windows.Media; using System.Windows.Media.Imaging; using YTCount;
static class U { static int bad; static string data=Environment.GetEnvironmentVariable("YTCOUNT_DATA");
 static void Say(string t,bool ok){ if(!ok)bad++; Console.WriteLine((ok?"ok   ":"FAIL ")+t); }
 static Window Asker(){ return Application.Current.Windows.Cast<Window>().FirstOrDefault(w=>w.Title.Contains("choose")&&w.IsVisible); }
 static async Task<bool> Until(Func<bool> f,double s){ var t=DateTime.Now.AddSeconds(s); while(!f()){ if(DateTime.Now>t) return false; await Task.Delay(50);} return true; }
 static void Click(Window w,string n){ ((Button)w.FindName(n)).RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)); }
 static void Shot(Window w,string f){ var e=(FrameworkElement)w.Content; w.UpdateLayout(); double W=w.ActualWidth,H=w.ActualHeight; var v=new DrawingVisual(); using(var d=v.RenderOpen()){ d.DrawRectangle(new LinearGradientBrush(Color.FromRgb(38,44,58),Color.FromRgb(14,16,22),60),null,new Rect(0,0,W,H)); d.DrawRectangle(new VisualBrush(w){Stretch=Stretch.None},null,new Rect(0,0,W,H)); } var b=new RenderTargetBitmap((int)(W*2),(int)(H*2),192,192,PixelFormats.Pbgra32); b.Render(v); var p=new PngBitmapEncoder(); p.Frames.Add(BitmapFrame.Create(b)); using(var s=File.Create(f)) p.Save(s); }
 static void MenuClick(Card c,string t){ c.Menu.Items.OfType<MenuItem>().First(i=>((string)i.Header).StartsWith(t)).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent)); }
 static string Channel(){ return File.ReadAllLines(data+"\\settings.txt").Where(l=>l.StartsWith("channel=")).Single(); }
 static async Task Type(Window w,string s){ ((TextBox)w.FindName("Name")).Text=s; Click(w,"Go"); await Task.Delay(30); }
 static string Status(Window w){ return ((TextBlock)w.FindName("Status")).Text; }
 static async void Run(){ try{
  var c=new Card("@xCinzel"); Card.SaveChannel("@xCinzel"); File.WriteAllText(data+"\\position.txt","3000,250,1"); c.Window.Show(); c.ShowTrayIcon();
  Say("offline channel shows subscribers",await Until(()=>c.Summary.StartsWith("NOT LIVE")||c.Summary.StartsWith("LIVE"),15)); await Task.Delay(1800); Console.WriteLine("     "+c.Summary); Shot(c.Window,"card-offline.png");
  c.Window.Dispatcher.BeginInvoke(new Action(()=>MenuClick(c,"Change channel"))); await Until(()=>Asker()!=null,5); var w=Asker(); w.Left=3000; w.Top=420; await Task.Delay(300);
  Shot(w,"ask.png"); Say("current channel is filled in",((TextBox)w.FindName("Name")).Text=="@xCinzel");
  await Type(w,""); Say("empty: "+Status(w),Status(w).StartsWith("Type")); Shot(w,"ask-empty.png");
  await Type(w,"https://www.youtube.com/watch?v=4t4AQ15yj1M"); Say("video link: "+Status(w),Status(w).StartsWith("That isn't")); Shot(w,"ask-video.png");
  await Type(w,"@thisdoesnotexist_qq918"); Say("while looking: "+Status(w),Status(w).StartsWith("Looking")&&!((Button)w.FindName("Go")).IsEnabled); await Until(()=>!Status(w).StartsWith("Looking"),15); Say("missing: "+Status(w),Status(w).StartsWith("YouTube has no")&&((Button)w.FindName("Go")).IsEnabled); Shot(w,"ask-missing.png");
  Click(w,"Cancel"); w.Close(); await Task.Delay(200); Say("cancel keeps the old channel",Channel()=="channel=@xCinzel"&&c.Summary.Contains("SUBSCRIBERS"));
  c.Window.Dispatcher.BeginInvoke(new Action(()=>MenuClick(c,"Change channel"))); await Until(()=>Asker()!=null,5); w=Asker(); w.Left=3000; w.Top=420;
  c.Window.Dispatcher.BeginInvoke(new Action(()=>MenuClick(c,"Change channel"))); await Task.Delay(300); Say("only one window opens",Application.Current.Windows.Cast<Window>().Count(x=>x.Title.Contains("choose")&&x.IsVisible)==1);
  await Type(w,"youtube.com/@LofiGirl"); Say("closes when found",await Until(()=>Asker()==null,15)); Say("saved",Channel()=="channel=@LofiGirl");
  Say("shows the new channel live",await Until(()=>c.Summary.StartsWith("LIVE")&&c.Summary.Contains("WATCHING"),20)); await Task.Delay(2750); Console.WriteLine("     "+c.Summary); Shot(c.Window,"card-live.png");
  MenuClick(c,"Background"); Say("other settings keep the channel",Channel()=="channel=@LofiGirl"&&File.ReadAllText(data+"\\settings.txt").Contains("background=0")); MenuClick(c,"Background");
  Say("read back after a restart",Card.SavedChannel()=="@LofiGirl"); c.Window.Close();
  var d=new Card("@thisdoesnotexist_qq918"); d.Window.Show(); Say("a channel that vanished: "+d.Summary,await Until(()=>d.Summary.Contains("CHANNEL NOT FOUND"),15)); Console.WriteLine("     "+d.Summary); d.Window.Close();
 }catch(Exception x){ bad++; Console.WriteLine(x); } Console.WriteLine(bad+" failed"); Application.Current.Shutdown(bad); }
 [STAThread] static int Main(){ var a=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown}; a.Startup+=(o,e)=>Run(); return a.Run(); } }
