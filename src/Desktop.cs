using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using System.Threading;
using Forms = System.Windows.Forms;
using System.Diagnostics;
using System.Windows.Interop;
using System.Runtime.InteropServices;

[assembly: System.Reflection.AssemblyTitle("噜噜陪你 · 1.6.1")]
[assembly: System.Reflection.AssemblyProduct("LuluDay")]
[assembly: System.Reflection.AssemblyDescription("非官方同人桌宠 · 仅程序代码采用 MIT 许可")]
[assembly: System.Reflection.AssemblyVersion("1.6.1.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.6.1.0")]

namespace LuluLife
{
    public static class Entry
    {
        [STAThread]
        public static int Main(string[] args)
        {
            try
            {
                if (args.Length > 0 && (args[0] == "--test" || args[0] == "--window-test"))
                {
                    if (args.Length != 2 || string.IsNullOrWhiteSpace(args[1]))
                        return 2;
                    // A test writes (and intentionally breaks) its own sample save file.
                    if (Directory.Exists(args[1]) && Directory.GetFileSystemEntries(args[1]).Length != 0)
                        return 2;
                    Directory.CreateDirectory(args[1]);
                }

                if (args.Length > 0 && args[0] == "--test")
                {
                    Test.Run(args[1]);
                    return 0;
                }

                if (args.Length == 2 && args[0] == "--window-test")
                {
                    Store.FileName = Path.Combine(args[1], "sample-window.json");
                    using (var testGate = new EventWaitHandle(false, EventResetMode.AutoReset))
                    {
                        var a = new Application
                        {
                            ShutdownMode = ShutdownMode.OnMainWindowClose
                        };
                        var d = new Desktop(testGate);
                        a.MainWindow = d;
                        d.ContentRendered += (s, e) => d.WindowTest(args[1]);
                        a.Run(d);
                        return File.Exists(Path.Combine(args[1], "window-passed.txt")) ? 0 : 1;
                    }
                }

                bool owner;
                EventWaitHandle old;
                string other = Distribution.IsPreview ? @"Local\LuluLife-Capybara-4" : @"Local\LuluLife-15-Preview";
                if (EventWaitHandle.TryOpenExisting(other,out old) ||
                    (!Distribution.IsPreview && EventWaitHandle.TryOpenExisting(@"Local\LuluLife-16-GuidePreview",out old)) ||
                    EventWaitHandle.TryOpenExisting(@"Local\LuluLife-16-PlayPreview",out old) ||
                    EventWaitHandle.TryOpenExisting(@"Local\LuluLife-15-DragFixPreview",out old) ||
                    EventWaitHandle.TryOpenExisting(@"Local\LuluLife-15-StepPreview",out old) ||
                    EventWaitHandle.TryOpenExisting(@"Local\LuluLife-16-Preview",out old) ||
                    EventWaitHandle.TryOpenExisting(@"Local\LuluLife-14-Preview",out old) || EventWaitHandle.TryOpenExisting(@"Local\LuluLife-13-Preview",out old) || EventWaitHandle.TryOpenExisting(@"Local\LuluLife-NightPreview-1",out old))
                {
                    old.Dispose();
                    MessageBox.Show("另一个版本的噜噜正在运行。请先右键噜噜，选择「保存并退出」。","噜噜陪你 · "+Distribution.Label);
                    return 0;
                }
                if (EventWaitHandle.TryOpenExisting(@"Local\LuluLife-Capybara-1", out old) || EventWaitHandle.TryOpenExisting(@"Local\LuluLife-Capybara-2", out old) || EventWaitHandle.TryOpenExisting(@"Local\LuluLife-Capybara-3", out old))
                {
                    old.Dispose();
                    MessageBox.Show("旧版噜噜还在桌面上。请先右键旧版，点「保存并退出」，再双击新版。原来的花盆、收藏和日记会保留。", "水豚噜噜");
                    return 0;
                }

                using (var gate = new EventWaitHandle(false, EventResetMode.AutoReset, Distribution.Gate, out owner))
                {
                    if (!owner)
                    {
                        gate.Set();
                        return 0;
                    }

                    var app = new Application
                    {
                        ShutdownMode = ShutdownMode.OnMainWindowClose
                    };
                    var desktop = new Desktop(gate);
                    app.MainWindow = desktop;
                    app.Run(desktop);
                }

                return 0;
            }
            catch (Exception ex)
            {
                if (args.Length > 1 && args[0].EndsWith("test"))
                {
                    File.WriteAllText(Path.Combine(args[1], "failed.txt"), ex.ToString());
                    return 1;
                }

                MessageBox.Show("噜噜没能正常启动。\n" + ex.Message, "水豚噜噜");
                return 1;
            }
        }
    }

    // One pointer owns placement from mouse-down to release. Ignore noisy final samples.
    public sealed class Grab
    {
        const double Threshold = 10;
        public bool Held, Moved;
        public double SteadySince;
        Point restPoint;
        public double X, Y, T0;
        Point initial, start;
        struct Sample
        {
            public Point P;
            public double T;
        }

        readonly Sample[] history = new Sample[40];
        int tail, count;
        public void Begin(Point p, Point at, double t)
        {
            Held = true;
            Moved = false;
            initial = restPoint = p;SteadySince=t;
            start = at;
            X = at.X;
            Y = at.Y;
            T0 = t;
            tail = count = 0;
            Push(p, t);
        }

        void Push(Point p, double t)
        {
            int prev = (tail + history.Length - 1) % history.Length;
            if (count > 0 && t - history[prev].T < .004)
                return;
            history[tail] = new Sample
            {
                P = p,
                T = t
            };
            tail = (tail + 1) % history.Length;
            count = Math.Min(history.Length, count + 1);
        }

        public bool SampleAt(Point p, double t)
        {
            if (!Held)
                return false;
            Push(p, t);
            if((p-restPoint).Length>5){restPoint=p;SteadySince=t;}
            Vector d = p - initial;
            if (!Moved && d.LengthSquared < Threshold * Threshold)
                return false;
            Moved = true;
            X = start.X + d.X;
            Y = start.Y + d.Y;
            return true;
        }

        public bool End(Point p, double t, bool enable, out Vector velocity)
        {
            velocity = new Vector();
            if (!Held)
                return false;
            SampleAt(p, t);
            Held = false;
            if (!enable || !Moved || (p - initial).Length < 95)
                return false;
            double duration = 0;
            Vector last = new Vector(), total = new Vector();
            for (int i = 1; i <= count; i++)
            {
                Sample s = history[(tail + history.Length - i) % history.Length];
                double age = t - s.T;
                if (age > .113)
                    break;
                duration = age;
                total = p - s.P;
                if (age <= .042)
                    last = total;
            }

            if (duration < .048 || last.Length < 20 || total.Length < 84 || total.Length / duration < 1190 || Vector.Multiply(last, total) < .82 * last.Length * total.Length)
                return false;
            velocity = total / duration;
            velocity = velocity * (Math.Min(1420, velocity.Length) / velocity.Length);
            return true;
        }
    }

    public partial class Desktop : Window
    {
        public readonly Life L;
        public readonly Art Art;
        public Memory M
        {
            get
            {
                return L.M;
            }
        }

        readonly Canvas canvas = new Canvas();
        readonly Image body = new Image
        {
            Stretch = Stretch.Fill,
            Cursor = Cursors.Hand
        };
        readonly TextBlock sentence = UI.Text("", 13, "493424", true);
        readonly Border bubble = UI.Box("FFFFFA", 16);
        readonly DispatcherTimer timer = new DispatcherTimer();
        readonly EventWaitHandle activate;
        Forms.NotifyIcon tray;
        PanelWindow panel;
        double dpi = 1, x, y, size, lastTick, saveAt, velocityX, velocityY, checkScreen;
        readonly Grab grab = new Grab();
        bool held
        {
            get
            {
                return grab.Held;
            }
        }

        bool flying, closed, saveWarning, justShown;
        Rect bounds;
        IntPtr hwnd;
        int winX = int.MinValue, winY = int.MinValue;
        [DllImport("user32.dll", SetLastError = true)]
        static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hgt, uint flags);
        [StructLayout(LayoutKind.Sequential)]
        struct BoxRect
        {
            public int left, top, right, bottom;
        }

        [DllImport("user32.dll")]
        static extern bool GetWindowRect(IntPtr hwnd, out BoxRect box);
        public Desktop(EventWaitHandle ev)
        {
            activate = ev;
            Art = new Art();
            L = new Life(Store.Load(Store.FileName), Art, Life.Clock, Environment.TickCount);
            Art.Wear(M.Outfit,M.Bag);
            Width = 316;
            Title = "噜噜陪你 · "+Distribution.Label;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            Topmost = M.Pin;
            ShowInTaskbar = false;
            ShowActivated = false;
            Content = canvas;
            canvas.Children.Add(body);
            canvas.Children.Add(bubble);
            UseLayoutRounding = true;
            RenderOptions.SetBitmapScalingMode(body, BitmapScalingMode.HighQuality);
            sentence.TextAlignment = TextAlignment.Center;
            sentence.TextWrapping = TextWrapping.Wrap;
            sentence.MaxWidth = 214;
            sentence.LineHeight = 19;
            bubble.Padding = new Thickness(14, 8, 14, 8);
            bubble.BorderBrush = UI.Paint("DBCAAC");
            bubble.BorderThickness = new Thickness(1);
            bubble.Child = sentence;
            bubble.Cursor = Cursors.Hand;
            bubble.Visibility = Visibility.Hidden;
            bubble.MouseLeftButtonUp += (s, e) =>
            {
                if (L.Offer != "" || L.ReactionHold)
                    L.Tap(true);
                else
                    L.SpeechEnd = 0;
                Save();
                Draw();
                CheckNotes();
            };
            body.MouseLeftButtonDown += Down;
            body.MouseMove += Greet;
            PreviewKeyDown += (s,e)=>{if(e.Key==Key.Escape&&gameWindow!=null){gameWindow.Close();e.Handled=true;}};
            InstallMitten();InstallCuddle();canvas.Children.Add(glint);
            farPaw.SetArt(Art);farPaw.Grip=stroll;canvas.Children.Insert(0,farPaw);
            PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape&&stroll.Active){EndHand(true);e.Handled=true;}};
            firstVisit=L.Now+visitRandom.Next(180,361);
            body.MouseLeftButtonUp += Up;
            body.LostMouseCapture += (s, e) =>
            {
                if (held)
                {
                    grab.Held = false;rubbing=false;rubAmount=0;
                    if(stroll.Active){EndHand(false);return;}
                    flying = false;
                    ResolveDrop();
                    if(grab.Moved) L.ReleaseCarry();
                    L.Schedule();
                }
            };
            MouseRightButtonUp += (s, e) =>
            {
                if (held)
                    return;
                if(gameWindow!=null){gameWindow.Close();Menu(13);}else Menu();
                e.Handled = true;
            };
            SourceInitialized += (s, e) =>
            {
                hwnd = new WindowInteropHelper(this).Handle;
                dpi = PresentationSource.FromVisual(this).CompositionTarget.TransformToDevice.M11;
                AdjustSize();
#if DRAGBENCH
                if(isolatedHost){ Locate(); Draw(); return; }
#endif
                x = M.X;
                y = M.Y;
                if (!ValidLocation())
                    ResetPlace();
                else
                {
                    SetBounds(x, y);
                    Constrain();
                }

                Locate();
                Draw();
                SetupTray();
                lastTick = Life.Clock;
                saveAt = lastTick + 2;
                timer.Tick += Tick;
                timer.Interval = TimeSpan.FromMilliseconds(350);
                IsVisibleChanged += (s2, e2) =>
                {
                    if (IsVisible)
                        timer.Stop();
                    else if (!closed)
                        timer.Start();
                };
                CompositionTarget.Rendering += PaintFrame;
            };
            ContentRendered += (s, e) =>
            {
                winX = int.MinValue;
                Locate();
            };
            Closed += (s, e) =>
            {
                closed = true;
                if(VisitActive||passing)FinishMoment(false);
                if(gameWindow!=null)gameWindow.Close();
                CompositionTarget.Rendering -= PaintFrame;
                timer.Stop();
                if (panel != null && panel.IsVisible)
                    panel.Close();
                if (tray != null)
                {
                    tray.Visible = false;
                    tray.Dispose();
                }

                Save();
            };
        }

        public void AdjustSize()
        {
            size = new double[]
            {
                112,
                154,
                204
            }[M.Zoom];
            body.Width = size;
            body.Height = size * 208 / 192;
            Height = body.Height + 184;
            Canvas.SetLeft(body, (Width - size) / 2);
            Canvas.SetTop(body, 92);
        }

        void SetupTray()
        {
            tray = new Forms.NotifyIcon
            {
                Icon = System.Drawing.Icon.ExtractAssociatedIcon(Process.GetCurrentProcess().MainModule.FileName),
                Text = "噜噜陪你 · 右键打开小屋"
            };
            tray.MouseClick += (s, e) =>
            {
                if (e.Button == Forms.MouseButtons.Left)
                    Restore();
            };
            var ctx = new Forms.ContextMenuStrip();
            ctx.Items.Add("打开噜噜小屋", null, (s, e) =>
            {
                Restore();
                Menu();
            });
            ctx.Items.Add("百宝箱",null,(s,e)=>{Restore();if(panel==null)Menu(13);else panel.Go(13);});
            ctx.Items.Add("相处手册",null,(s,e)=>{Restore();if(panel==null)Menu(16);else panel.Go(16);});
            ctx.Items.Add("衣橱",null,(s,e)=>{Restore();if(panel==null)Menu(11);else panel.Go(11);});
            ctx.Items.Add("记一张便签", null, (s, e) =>
            {
                Restore();
                Menu(1);
            });
            ctx.Items.Add("安静模式 开 / 关", null, (s, e) =>
            {
                M.Quiet = !M.Quiet;
                L.Cancel();
                L.Idle();
                Save();
            });
            ctx.Items.Add("叫到主屏幕", null, (s, e) =>
            {
                ResetPlace();
                Restore();
            });
            ctx.Items.Add("显示 / 暂时藏起", null, (s, e) =>
            {
                if (IsVisible)
                    Tuck();
                else
                    Restore();
            });
            ctx.Items.Add("检查更新…",null,(s,e)=>{
                Restore();
                if(panel==null)Menu(9);else panel.Go(9);
                CheckRelease(true);
                if(panel!=null)panel.UpgradeChanged();
            });
            ctx.Items.Add("退出噜噜", null, (s, e) => Close());
            tray.ContextMenuStrip = ctx;
            tray.Visible = true;
        }

        public void Restore()
        {
            if(gameWindow!=null){gameWindow.Close();return;}
            if (closed)
                return;
            if (!ValidLocation())
                ResetPlace();
            Locate();
            Show();
            if (!M.Sleeping && !L.Busy)
                L.Speak("我在这儿！右键找我玩。");
            Draw();
            justShown = true;
        }

        public void Tuck()
        {
            ClearGesture();
            if(stroll.Active)EndHand(true);
            if(VisitActive||passing)FinishMoment(false);
            if(gameWindow!=null)gameWindow.Close();
            Hide();
            Save();
        }

        void CheckNotes()
        {
            if(L.JoinToy>0){int toy=L.JoinToy;L.JoinToy=0;StartPlay(false,toy);return;}
            if(L.OpenUpdates || L.OpenFood)
            {
                int target=L.OpenUpdates?9:8;
                L.OpenUpdates=L.OpenFood=false;
                if(panel==null)Menu(target);else panel.Go(target);
                return;
            }
            if (L.OpenNotes)
            {
                L.OpenNotes = false;
                Menu(1);
            }
        }

        public void NoteDone(int id)
        {
            L.Complete(id);
            Save();
            Draw();
        }

        public void Menu(int page = 0)
        {
            ClearGesture();
            if(stroll.Active)EndHand(true);
            if(VisitActive||passing)FinishMoment(false);
            if(gameWindow!=null)gameWindow.Close();
            if (panel != null)
            {
                panel.Close();
                return;
            }

            flying = false;
            velocityX = velocityY = 0;
            if (L.Pose == "walk")
                L.Idle();
            panel = new PanelWindow(this);
            var p = panel;
            panel.Closed += (a, e) =>
            {
                if (panel == p)
                    panel = null;
                L.Schedule();
                Save();
            };
            p.Owner = this;
            p.Go(page);
            p.Show();
            p.Activate();
        }

        public void PlacePanel(Window w)
        {
            var width = w.Width;
            var height = w.Height;
            w.Left = Clamp(x + size * .5 + width + 16 < bounds.Right ? x + size * .5 + 4 : x - size * .5 - width - 4, bounds.Left + 4, bounds.Right - width - 4);
            w.Top = Clamp(y - height + 12, bounds.Top + 4, bounds.Bottom - height - 4);
        }

        public void RunAction(string item)
        {
            L.Tick(Life.Clock, true);
            L.Do(item);
            flying = false;
            Save();
            Draw();
        }

        public void Apply()
        {
            Art.Wear(M.Outfit,M.Bag);
            Topmost = M.Pin;
            AdjustSize();
            Constrain();
            Locate();
            L.Schedule();
            Save();
            Draw();
        }

        public void ResetPlace()
        {
            if(gameWindow!=null)gameWindow.Close();
            var b = Forms.Screen.PrimaryScreen.WorkingArea;
            x = (b.Right - 115 * dpi) / dpi;
            y = b.Bottom / dpi - 24;
            SetBounds(x, y);
            Constrain();
            flying = false;
        }

        void Save()
        {
            M.X = x;
            M.Y = y;
            try
            {
                Store.Save(Store.FileName, M);
                L.Dirty = false;
            }
            catch (Exception)
            {
                if (!saveWarning)
                    L.Speak("这次没能保存，请检查本机存储空间。");
                saveWarning = true;
            }

            saveAt = Life.Clock + 180;
        }

        bool ValidLocation()
        {
            foreach (var s in Forms.Screen.AllScreens)
                if (s.WorkingArea.Contains((int)(x * dpi), (int)((y - 20) * dpi)))
                    return true;
            return false;
        }

        void SetBounds(double a, double b)
        {
            var w = Forms.Screen.FromPoint(new System.Drawing.Point((int)(a * dpi), (int)(b * dpi))).WorkingArea;
            bounds = new Rect(w.Left / dpi, w.Top / dpi, w.Width / dpi, w.Height / dpi);
        }

        static double Clamp(double a, double l, double r)
        {
            return Math.Max(l, Math.Min(a, r));
        }

        void Constrain()
        {
            x = Clamp(x, bounds.Left + size * .46, bounds.Right - size * .46);
            y = Clamp(y, bounds.Top + body.Height, bounds.Bottom - 3);
        }

        void Locate()
        {
            // ContentRendered runs again after swapping the desktop canvas for a game.
            // Only PlaceProps owns the window origin while a game is mounted.
            if(gameWindow!=null)return;
            double visitX=visitor==null?0:visitor.DX*size/192;
            double visitY=visitor==null?0:visitor.DY*size/192;
            int px=(int)Math.Round((x+visitX-Width/2)*dpi),py=(int)Math.Round((y+visitY-92-body.Height)*dpi);
            if (px == winX && py == winY)
                return;
            if (hwnd != IntPtr.Zero && SetWindowPos(hwnd, IntPtr.Zero, px, py, 0, 0, 0x0015))
            {
                winX = px;
                winY = py;
            }
        }

        Point MousePoint()
        {
            var m = Forms.Control.MousePosition;
            return new Point(m.X / dpi, m.Y / dpi);
        }

        void Down(object sender, MouseButtonEventArgs e)
        {
            if (panel != null)
                panel.Close();
            if(stroll.Active){EndHand(true);e.Handled=true;return;}
            StartGrab(); e.Handled=true;
        }

        void FollowDrag(Point m, double t)
        {
            if(TryRub(m,t))return;
            bool moving = grab.Moved;
            if (!grab.SampleAt(m, t))
                return;
            if (!moving)
            {
                L.BeginCarry(t);
            }

            x = grab.X;
            y = grab.Y;
            Locate();
        }

        void ResolveDrop()
        {
#if DRAGBENCH
            if(isolatedHost){Constrain();Locate();return;}
#endif
            // Keep the anchor at a shared monitor seam. Only clamp to an exposed outer edge.
            SetBounds(x, y - body.Height * .45);
            bool left = false, right = false, above = false, below = false;
            foreach (var screen in Forms.Screen.AllScreens)
            {
                var b = screen.WorkingArea;
                int cx = (int)(x * dpi), cy = (int)((y - body.Height * .45) * dpi);
                left |= b.Contains((int)((x - size * .46) * dpi), cy);
                right |= b.Contains((int)((x + size * .46) * dpi), cy);
                above |= b.Contains(cx, (int)((y - body.Height) * dpi));
                below |= b.Contains(cx, (int)((y - 1) * dpi));
            }

            if (!(left && right))
                x = Clamp(x, bounds.Left + size * .46, bounds.Right - size * .46);
            if (!(above && below))
                y = Clamp(y, bounds.Top + body.Height, bounds.Bottom - 3);
            Locate();
        }

        void Up(object sender, MouseButtonEventArgs e)
        {
            if (!held)
                return;
            double now = Life.Clock;
            L.Tick(now, true);
            var m = MousePoint();
            if(stroll.Active){
               LeadAt(now,m);
               if(stroll.Active&&stroll.CanLatch(m.X,now)){
                  stroll.Latched=true;grab.Held=false;body.ReleaseMouseCapture();
               }else EndHand(true);
               e.Handled=true;Draw();return;
            }
            FollowDrag(m, now);
            if(rubbing){
               grab.Held=false;body.ReleaseMouseCapture();EndRub();e.Handled=true;Draw();return;
            }
            bool heldClose=Hugging(now);
            Vector v;
            flying = grab.End(m, now, M.ThrowEnabled && !M.Sleeping && !L.SleepyCarry && !L.Timed, out v);
            body.ReleaseMouseCapture();
            if (!grab.Moved&&heldClose){L.EndHug();Save();}
            else if (!grab.Moved)
            {
                Point touch=e.GetPosition(body);
                bool fruit=touch.Y<body.Height*.24 && Math.Abs(touch.X-body.Width/2)<body.Width*.16;
                L.Tap(touch.Y < body.Height * .64, now - grab.T0 > .65,fruit);
            }
            else
            {
                ResolveDrop();
                velocityX = v.X;
                velocityY = v.Y;
                L.Schedule();
                L.ReleaseCarry();
                if(flying)L.StartThrow();else if(heldClose)L.EndHug();
                Save();
            }

            e.Handled = true;
            Draw();
            CheckNotes();
        }

        void Physics(double dt)
        {
            velocityY += 1820 * dt;
            x += velocityX * dt;
            y += velocityY * dt;
            double oldX = x, oldY = y;
            Constrain();
            if (Math.Abs(x - oldX) > .001)
                velocityX *= -.53;
            if (oldY < y)
                velocityY = Math.Abs(velocityY) * .46;
            if (oldY > y)
            {
                velocityY *= -.41;
                velocityX *= .72;
                if (Math.Abs(velocityY) < 90)
                {
                    flying = false;
                    L.Landed();
                    Save();
                }
            }

            Locate();
        }

        [StructLayout(LayoutKind.Sequential)]
        struct ActivityStamp
        {
            public uint Size, At;
        }

        [DllImport("user32.dll")]
        static extern bool GetLastInputInfo(ref ActivityStamp info);
        double observe;
        TimeSpan lastRender = TimeSpan.MinValue;
        void PaintFrame(object sender, EventArgs e)
        {
            var stamp = ((RenderingEventArgs)e).RenderingTime;
            if (!IsVisible || closed || stamp == lastRender)
                return;
            lastRender = stamp;
            Tick(sender, e);
        }

        void Tick(object sender, EventArgs e)
        {
            double t = Life.Clock, dt = Clamp(t - lastTick, 0, .05);
            lastTick = t;
            if (activate.WaitOne(0))
            {
                if(gameWindow!=null)gameWindow.Close();
                if (!IsVisible)
                    Restore();
                else
                {
                    ResetPlace();
                    Locate();
                    Restore();
                    if (panel == null)
                        Menu();
                }
            }

            if(gameWindow!=null){gameWindow.Pulse(dt);return;}
            if(stroll.Active){
               L.Tick(t,true);
               if(stroll.Latched&&(Forms.Control.MouseButtons!=Forms.MouseButtons.None||Forms.Control.ModifierKeys!=Forms.Keys.None))EndHand(true);
               else LeadAt(t,MousePoint());
               Draw();return;
            }
            bool paused = held || flying || panel != null || !IsVisible;
            L.Tick(t,paused||VisitActive);
            GestureTick(t);
            ObserveVisits(t,paused);
            if(VisitActive){Draw();return;}
            UpdateTick(paused);
            if (!paused && !testing && t >= observe)
            {
                observe = t + 2;
                var stamp = new ActivityStamp
                {
                    Size = 8
                };
                if (M.Welcome || M.DeskBreak || M.DailyLife || M.SenseWork || M.PassBall)
                {
                    if (GetLastInputInfo(ref stamp))
                    {
                        double seconds = unchecked((uint)Environment.TickCount - stamp.At) / 1000.0;
                        L.ObserveDesk(seconds);
                        L.Sense(M.SenseWork?workHints.Sample():Signal.Unknown,seconds);
                        if (seconds > 135 && M.DeskBreak && !L.Timed)
                            M.NextBreak = t + 2700;
                        L.SetAway(seconds, true);
                    }
                }
                else if (L.Away)
                    L.SetAway(0, false);
                if (tray != null)
                    tray.Text = L.Timed ? "噜噜陪你 · " + L.TimeLabel : "噜噜陪你 · 右键打开小屋";
            }

            if(!paused&&!testing&&L.CanRollBall()){
                if(!L.OfferToy()){M.OfferAnother=true;StartPlay(true);}return;
            }
            if (!held && !flying && (t >= saveAt || L.Dirty && t > saveAt - 178))
                Save();
            if (!IsVisible)
                return;
            if (held)
            {
                if (!testing)
                    FollowDrag(MousePoint(), t);
                Draw();
                return;
            }

            if (t > checkScreen && !paused)
            {
                checkScreen = t + 5;
                if (!ValidLocation())
                {
                    ResetPlace();
                    Locate();
                }
                else
                    ResolveDrop();
            }

            if (panel != null)
                panel.UpdateTime();
            if (flying)
            {
                Physics(dt);
            }
            else if (!paused && L.Pose == "walk")
            {
                Clip c = Art.Clips["walk"];
                int i = L.FrameIndex(t);
                if (i >= c.A && i <= c.B && L.WalkCode != 0)
                {
                    double last = x;
                    x += L.WalkCode * dt * 45;
                    ResolveDrop();
                    if (Math.Abs(x - last) < .001 && dt > .001)
                        L.WalkCode *= -1;
                }
            }

            if (justShown)
            {
                justShown = false;
                SetBounds(x, y - 10);
                Constrain();
                Locate();
            }

            Draw();
        }

        void Draw()
        {
            double t = L.Now;
            bool carrying = held && grab.Moved || flying;
            if(gameWindow!=null)return;
            bool close=!stroll.Active&&Hugging(t);
            double hugAge=close?Math.Max(0,t-Math.Max(grab.T0+.48,grab.SteadySince+.34)):0;
            var f=stroll.Active?Art.Show(stroll.Pose,stroll.Frame,stroll.Flip):
                  visitor!=null?Art.Show(visitor.Clip,visitor.Frame,visitor.Flip):
                  rubbing?Art.Show("blink",55+(int)(rubAmount*9)):
                  close?Cuddle.HeartFrame(Art,hugAge):Art.Frame(L,t,carrying);
            DrawCuddle(close,hugAge);
            DrawGlove();
            bool flip=stroll.Active?stroll.Flip:visitor!=null?visitor.Flip:!rubbing&&!close&&!carrying && ((L.Pose=="walk"&&L.WalkCode>0)||L.SpinMirror(t));
            double targetLeft=(Width-size)*.5+(held?0:L.SpinOffset(t)*size/192);
            if(Math.Abs(Canvas.GetLeft(body)-targetLeft)>.01)Canvas.SetLeft(body,targetLeft);
            if (flip != (body.RenderTransform is ScaleTransform))
            {
                body.RenderTransformOrigin = new Point(.5, .5);
                body.RenderTransform = flip ? (Transform)new ScaleTransform(-1, 1) : Transform.Identity;
            }

            if (body.Source != f)
                body.Source = f;
            bool talking = t < L.SpeechEnd && L.Speech != "";
            bool show = (!VisitActive||practice==4)&&(talking || M.PinTime && L.Timed) && !held && !flying && panel == null;
            if (!show)
            {
                bubble.Visibility = Visibility.Hidden;
                return;
            }

            bubble.Visibility = Visibility.Visible;
            string label = talking ? L.Speech : L.TimeLabel;
            if (sentence.Text != label)
                sentence.Text = label;
            bubble.Measure(new Size(260, 85));
            double w = bubble.DesiredSize.Width, h = bubble.DesiredSize.Height;
            Canvas.SetLeft(bubble, Clamp(Width / 2 - w / 2, bounds.Left + 3 - Left, bounds.Right - 3 - Left - w));
            Canvas.SetTop(bubble, Top + 85 - h > bounds.Top ? 85 - h : Height - 87);
        }

        bool testing;
        internal void WindowTest(string dir)
        {
            if (testing)
                return;
            testing = true;
            var timeout = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(10)
            };
            timeout.Tick += (a, b) =>
            {
                timeout.Stop();
                File.WriteAllText(Path.Combine(dir, "stalled.txt"), "Missing display callbacks");
                Close();
            };
            timeout.Start();
            int frames = 0, decoded = Art.Decoded, pulls = 0;
            double start = Life.Clock, peakError = 0;
            double ox = x, oy = y;
            var p0 = new Point(x - 4, y - size * .55);
            var history = new System.Collections.Generic.List<double>();
            EventHandler bench = null;
            bench = (a, b) =>
            {
                double t = Life.Clock, dt = t - start;
                frames++;
                if (Art.Decoded != decoded)
                {
                    history.Add(dt);
                    decoded = Art.Decoded;
                }

                if (dt >= 1 && dt < 3.25)
                {
                    if (!grab.Held)
                        grab.Begin(p0, new Point(ox, oy), t);
                    var p = p0 + new Vector(-270 * Math.Pow(Math.Sin((dt - 1) / 2.25 * Math.PI), 2), -45 + 36 * Math.Sin((dt - 1) * 3.4));
                    FollowDrag(p, t);
                    BoxRect pos;
                    if (GetWindowRect(hwnd, out pos))
                    {
                        peakError = Math.Max(peakError, Math.Abs((pos.left + Width * .5 * dpi) - (p.X + 4) * dpi));
                        peakError = Math.Max(peakError, Math.Abs((pos.top + 92 * dpi + body.Height * dpi) - (p.Y + size * .55) * dpi));
                    }

                    pulls++;
                }
                else if (grab.Held)
                {
                    grab.Held = false;
                    ResolveDrop();
                    L.Idle();
                }

                if (dt < 4.25)
                    return;
                CompositionTarget.Rendering -= bench;
                timeout.Stop();
                string stat = String.Format("Rendering {0:F2} seconds, {1} callbacks, {2} distinct frame updates, {3:F2} updates/s. Drag {4} positions, worst anchor error {5:F2}px\n", dt, frames, history.Count, history.Count / dt, pulls, peakError);
                RunWindowChecks(dir, stat);
            };
            CompositionTarget.Rendering += bench;
        }

        void RunWindowChecks(string dir, string stats)
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                try
                {
                    if (tray == null || !tray.Visible || !IsVisible || !AllowsTransparency || body.Source == null || !ValidLocation())
                        throw new Exception("Startup state");
                    var info = "Working areas: " + Forms.Screen.AllScreens.Length + " DPI: " + dpi + "\n" + stats;
                    var screens = Forms.Screen.AllScreens;
                    if (screens.Length > 1)
                    {
                        var a0 = screens[0].WorkingArea;
                        var b0 = screens[1].WorkingArea;
                        Point a1 = new Point((a0.Left + a0.Width * .5) / dpi, (a0.Top + a0.Height * .5) / dpi);
                        Point b1 = new Point((b0.Left + b0.Width * .5) / dpi, (b0.Top + b0.Height * .5) / dpi);
                        grab.Begin(a1, a1 + new Vector(8, 30), 0);
                        double peak = 0;
                        for (int j = 1; j <= 160; j++)
                        {
                            Point p = a1 + (b1 - a1) * (j / 160.0);
                            FollowDrag(p, j * .016);
                            BoxRect loc;
                            if (!GetWindowRect(hwnd, out loc))
                                throw new Exception("Window bounds");
                            peak = Math.Max(peak, Math.Abs(loc.left - (p.X + 8 - Width / 2) * dpi));
                            peak = Math.Max(peak, Math.Abs(loc.top - (p.Y + 30 - body.Height - 92) * dpi));
                        }

                        grab.Held = false;
                        ResolveDrop();
                        info += "Across monitors 160 samples, worst offset " + peak.ToString("F2") + " px\n";
                        if (peak > 1.6)
                            throw new Exception(info);
                    }

                    foreach (var display in Forms.Screen.AllScreens)
                    {
                        var b = display.WorkingArea;
                        SetBounds((b.Left + 50) / dpi, (b.Top + 50) / dpi);
                        foreach (int scale in new[]
                        {
                            0,
                            1,
                            2
                        }

                        )
                        {
                            M.Zoom = scale;
                            AdjustSize();
                            foreach (double sx in new[]
                            {
                                bounds.Left - 50,
                                bounds.Right + 50
                            }

                            )
                                foreach (double sy in new[]
                                {
                                    bounds.Top - 50,
                                    bounds.Bottom + 50
                                }

                                )
                                {
                                    x = sx;
                                    y = sy;
                                    Constrain();
                                    Locate();
                                    if (!ValidLocation() || x < bounds.Left || x > bounds.Right || y > bounds.Bottom || y - body.Height < bounds.Top - 1)
                                        throw new Exception("Edge clamp");
                                }
                        }
                    }

                    M.Zoom = 1;
                    AdjustSize();
                    ResetPlace();
                    Locate();
                    velocityX = 1000;
                    velocityY = -880;
                    flying = true;
                    for (int i = 0; flying && i < 500; i++)
                        Physics(.0167);
                    if (flying || !ValidLocation())
                        throw new Exception("Ballistic landing");
                    RunAction("play/read");
                    Draw();
                    Menu();
                    if (panel == null || !panel.IsVisible)
                        throw new Exception("Menu open");
                    for (int j = 0; j < 6; j++)
                    {
                        panel.Go(j);
                        Test.Export((UIElement)panel.Content, (int)Math.Ceiling(panel.Width), (int)Math.Ceiling(panel.Height), Path.Combine(dir, "page" + j + ".png"));
                    }

                    for (int j = 0; j < 4; j++)
                    {
                        panel.SelectTab(j);
                        Test.Export((UIElement)panel.Content, (int)Math.Ceiling(panel.Width), (int)Math.Ceiling(panel.Height), Path.Combine(dir, "act" + j + ".png"));
                    }

                    L.Add("把今天的结果整理成一页");
                    panel.Go(1);
                    Test.Export((UIElement)panel.Content, 402, (int)Math.Ceiling(panel.Height), Path.Combine(dir, "tasks.png"));
                    L.BeginWork(25);
                    panel.Go(0);
                    Test.Export((UIElement)panel.Content, 402, (int)Math.Ceiling(panel.Height), Path.Combine(dir, "focus.png"));
                    L.StopWork(false);
                    panel.Go(0);
                    if (panel.Height < 350 || panel.Left < bounds.Left || panel.Top < bounds.Top)
                        throw new Exception("Panel bounds");
                    panel.Close();
                    RunAction("plant");
                    Save();
                    if (Store.Load(Store.FileName).Plant <= 0)
                        throw new Exception("Save");
                    Tuck();
                    if (IsVisible)
                        throw new Exception("Hide");
                    Restore();
                    if (!IsVisible)
                        throw new Exception("Restore");
                    File.WriteAllText(Path.Combine(dir, "window-passed.txt"), info + "PASS launch, tray, 3 scales, edges, throw, menu, actions, storage, hide and restore");
                }
                catch (Exception ex)
                {
                    File.WriteAllText(Path.Combine(dir, "window-failed.txt"), ex.ToString());
                }
                finally
                {
                    Close();
                }
            }), DispatcherPriority.Background);
        }
    }
}
