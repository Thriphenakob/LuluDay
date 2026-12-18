using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Threading;

namespace LuluLife
{
    public static class UI
    {
        static Dictionary<string, SolidColorBrush> colors = new Dictionary<string, SolidColorBrush>();
        public static SolidColorBrush Paint(string hex)
        {
            SolidColorBrush b;
            if (!colors.TryGetValue(hex, out b))
            {
                b = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#" + hex));
                b.Freeze();
                colors[hex] = b;
            }

            return b;
        }

        public static TextBlock Text(string s, double size = 13, string color = "412E20", bool bold = false)
        {
            return new TextBlock
            {
                Text = s,
                FontFamily = new FontFamily("Microsoft YaHei UI, Microsoft YaHei, Segoe UI"),
                FontSize = size,
                Foreground = Paint(color),
                FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
                VerticalAlignment = VerticalAlignment.Center
            };
        }

        public static Border Box(string color, double r)
        {
            return new Border
            {
                CornerRadius = new CornerRadius(r),
                Background = Paint(color)
            };
        }

        public static Image Pic(BitmapSource pic, double h)
        {
            var img = new Image
            {
                Source = pic,
                Height = h,
                Width = h * 192 / 208,
                Stretch = Stretch.Uniform
            };
            RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
            return img;
        }

        public static Border Click(UIElement content, Action click, string bg, string hover, double radius = 12)
        {
            var c = Box(bg, radius);
            c.Cursor = Cursors.Hand;
            c.Focusable = true;
            c.Child = content;
            c.MouseEnter += (s, e) => c.Background = Paint(hover);
            c.MouseLeave += (s, e) => c.Background = Paint(bg);
            c.MouseLeftButtonDown += (s, e) =>
            {
                e.Handled = true;
                c.Focus();
                c.CaptureMouse();
            };
            c.MouseLeftButtonUp += (s, e) =>
            {
                if (!c.IsMouseCaptured)
                    return;
                var p = e.GetPosition(c);
                c.ReleaseMouseCapture();
                e.Handled = true;
                if (p.X >= 0 && p.Y >= 0 && p.X < c.ActualWidth && p.Y < c.ActualHeight)
                    click();
            };
            c.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Space || e.Key == Key.Enter)
                {
                    e.Handled = true;
                    click();
                }
            };
            return c;
        }

        public static Border Button(string label, Action click, string bg = "F5F0E6", string fg = "59432E", double size = 13, bool primary = false)
        {
            var text = Text(label, size, fg, true);
            text.HorizontalAlignment = HorizontalAlignment.Center;
            var b = Click(text, click, bg, primary ? "345841" : "FCE1AA");
            b.Padding = new Thickness(5, 7, 5, 7);
            b.Margin = new Thickness(3);
            return b;
        }
    }

    public partial class PanelWindow : Window
    {
        readonly Desktop host;
        readonly Life l;
        readonly Art art;
        Memory m
        {
            get
            {
                return l.M;
            }
        }

        int page, actionTab, minutes;
        TextBlock timerText, status, toast;
        bool shownTimed;
        Border progress;
        double last = 0;
        TextBox input, nick;
        string draft = "";
        public PanelWindow(Desktop d)
        {
            host = d;
            art = d.Art;
            l = d.L;
            minutes = m.Duration;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Width = 402;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            UseLayoutRounding = true;
            Topmost = true;
            Title = "噜噜陪你";
            Closed += (s,e) => StopGuide();
            Deactivated += (s, e) =>
            {
                if (IsVisible)
                    Close();
            };
            KeyDown += (s, e) =>
            {
                if (e.Key == Key.Escape)
                    Close();
            };
        }

        public void Go(int p)
        {
            StopGuide();
            if(p!=10)confirmForget=false;
            if (input != null)
                draft = input.Text;
            page = p;
            shownTimed = l.Timed;
            timerText = null;workStatus=null;
            progress = null;
            status = null;
            toast = null;
            input = null;
            nick = null;
            var shell = Create();
            shell.Measure(new Size(Width, double.PositiveInfinity));
            Height = Math.Min(Math.Ceiling(shell.DesiredSize.Height) + 4, Math.Max(280, SystemParameters.WorkArea.Height - 20));
            if (Math.Ceiling(shell.DesiredSize.Height) > Height)
                Content = new ScrollViewer
                {
                    Content = shell,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                    HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
                };
            else
                Content = shell;
            host.PlacePanel(this);
            UpdateTime();
        }

        public void UpdateTime()
        {
            if (l.Now - last < .45)
                return;
            last = l.Now;
            if (shownTimed != l.Timed && (page == 0 || page == 2))
            {
                Go(page);
                return;
            }

            if(workStatus!=null)workStatus.Text=l.WorkStatus;
            if (timerText != null)
                timerText.Text = l.Timed ? Life.ClockText(l.Remaining) : (minutes.ToString("00") + ":00");
            if (status != null)
                status.Text = l.TimeLabel;
            if (progress != null)
                progress.Width = l.Timed ? 315 * (1 - Math.Min(1, l.Remaining / Math.Max(1, m.Length))) : 0;
        }

        static TextBlock Label(string text)
        {
            var b = UI.Text(text, 12, "826D53", true);
            b.Margin = new Thickness(4, 9, 4, 6);
            return b;
        }

        static TextBlock Hint(string text)
        {
            var b = UI.Text(text, 12, "786751");
            b.TextWrapping = TextWrapping.Wrap;
            b.LineHeight = 19;
            b.Margin = new Thickness(4, 6, 4, 6);
            return b;
        }

        static TextBox Edit(string text, int n = 60)
        {
            return new TextBox
            {
                Text = text,
                MaxLength = n,
                VerticalContentAlignment = VerticalAlignment.Center,
                FontFamily = new FontFamily("Microsoft YaHei UI"),
                FontSize = 13,
                Foreground = UI.Paint("463828"),
                Background = UI.Paint("FFFEFA"),
                BorderBrush = UI.Paint("DAD3BD"),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(8, 5, 8, 5),
                Margin = new Thickness(3, 4, 3, 4),
                Height = 35
            };
        }

        Border Btn(string text, Action a, bool on = false, double font = 13)
        {
            return UI.Button(text, a, on ? "345E4B" : "F2EDDF", on ? "FFFFFF" : "574631", font, on);
        }

        Border GoPlay(string label, string id, bool primary = false)
        {
            return Btn(label, () => ActionKey(id), primary);
        }

        static UniformGrid Row(int n)
        {
            return new UniformGrid
            {
                Rows = 1,
                Columns = n
            };
        }

        void Refresh()
        {
            host.Apply();
            last = 0;
            Go(page);
        }

        void ActionKey(string id)
        {
            Close();
            host.RunAction(id);
        }

        void Message(string text)
        {
            if (toast != null)
            {
                toast.Text = text;
                toast.Visibility = Visibility.Visible;
            }
        }

        void SetTask(bool start)
        {
            if (input != null && !string.IsNullOrWhiteSpace(input.Text))
            {
                l.Add(input.Text);
                input.Text = "";
                draft = "";
            }
            else if (!start)
            {
                Message("在框里写点想做的事吧。");
                return;
            }

            if (start)
            {
                m.Duration = minutes;
                ActionKey("go");
            }
            else
            {
                page = 1;
                Refresh();
                Message("已经记下。点便签就能选中。");
            }
        }

        void AddEntry(StackPanel root)
        {
            var row = new DockPanel();
            var add = Btn("记下", () => SetTask(false));
            add.Width = 70;
            DockPanel.SetDock(add, Dock.Right);
            row.Children.Add(add);
            input = Edit(draft);
            input.ToolTip = "按回车记下。只保存在这台电脑。";
            input.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Enter)
                {
                    e.Handled = true;
                    SetTask(false);
                }
            };
            row.Children.Add(input);
            root.Children.Add(row);
        }

        Border Create()
        {
            var card = UI.Box("FFFCF4", 22);
            card.Margin = new Thickness(11);
            card.Padding = new Thickness(13, 13, 13, 11);
            card.BorderThickness = new Thickness(1);
            card.BorderBrush = UI.Paint("E3D7C0");
            card.Effect = new DropShadowEffect
            {
                BlurRadius = 15,
                ShadowDepth = 3,
                Opacity = .13,
                Color = Colors.Black
            };
            var root = new StackPanel();
            card.Child = root;
            if(page==16){MakeGuide(root);return card;}
            var header = UI.Box("FFE5AA", 16);
            header.Margin = new Thickness(3, 1, 3, 8);
            header.Padding = new Thickness(7, 7, 8, 8);
            root.Children.Add(header);
            var grid = new Grid();
            header.Child = grid;
            var portrait=UI.Pic(m.Sleeping?art.Get(l.BedPose):art.Portrait(m.Outfit,m.Bag),76);
            portrait.HorizontalAlignment = HorizontalAlignment.Left;
            grid.Children.Add(portrait);
            var intro = new StackPanel
            {
                Margin = new Thickness(84, 1, 26, 1),
                VerticalAlignment = VerticalAlignment.Center
            };
            grid.Children.Add(intro);
            intro.Children.Add(UI.Text("噜噜的小屋", 17, "4F321A", true));
            status = UI.Text(l.TimeLabel, 13, "624321", true);
            intro.Children.Add(status);
            var days = UI.Text("相伴第 " + l.Days + " 天   ·   " + l.Rank, 12, "82602C");
            days.Margin = new Thickness(0, 3, 0, 0);
            intro.Children.Add(days);
            var close = UI.Button("×", () => Close(), "FFF4D8", "674D2A", 17);
            close.Width = 27;
            close.Height = 27;
            close.Padding = new Thickness(0);
            close.HorizontalAlignment = HorizontalAlignment.Right;
            close.VerticalAlignment = VerticalAlignment.Top;
            grid.Children.Add(close);
            grid.Children.Add(GuideLink());
            var nav = Row(5);
            root.Children.Add(nav);
            for (int j = 0; j < 5; j++)
            {
                int p = j;
                string label = new[]
                {
                    "专注",
                    "便签",
                    "陪伴",
                    "手帐",
                    "偏好"
                }[j];
                if(j==4 && l.NewBuild && m.RemoteTag!=m.IgnoreTag)label+=" ·";
                nav.Children.Add(Btn(label, () => Go(p), page == j || (page>=5 && page!=8 && page!=13 && page!=14 && page!=15 && j==4) || ((page==8||page==13||page==14||page==15) && j==2)));
            }

            if(page==0||page==2)HomeShortcuts(root);
            toast = Hint("");
            toast.Foreground = UI.Paint("466650");
            toast.Visibility = Visibility.Collapsed;
            root.Children.Add(toast);
            if(page==15)PointerSettings(root);
            else if(page==14)HowOften(root);
            else if(page==13)TreasureChest(root);
            else if(page==11)Closet(root);
            else if(page==12)WorkRoom(root);
            else if (page == 7) PersonalityPage(root);
            else if (page == 8) FoodPage(root);
            else if (page == 9) UpdatePage(root);
            else if (page == 10) LittleDays(root);
            else if (page == 0)
                FocusPage(root);
            else if (page == 1)
                Notes(root);
            else if (page == 2)
                Actions(root);
            else if (page == 3)
                Days(root);
            else if (page == 5)
                About(root);
            else if (page == 6)
                NightPage(root);
            else
                Settings(root);
            var end = Row(2);
            end.Margin = new Thickness(0, 7, 0, 0);
            end.Children.Add(Btn("暂时藏起", () =>
            {
                Close();
                host.Tuck();
            }, false, 12));
            end.Children.Add(Btn("保存并退出", () =>
            {
                Close();
                host.Close();
            }, false, 12));
            root.Children.Add(end);
            return card;
        }

        void FocusPage(StackPanel root)
        {
            if (m.Sleeping)
            {
                root.Children.Add(UI.Pic(art.Get(l.BedPose), 144));
                root.Children.Add(Hint(l.DeepSleep ? (l.StandingAsleep ? "眼睛又合上了，站着也能睡着。要叫醒它，请点下方按钮。" : "现在是深睡时间。挪动或轻点不会叫醒它，想让它陪你一会儿就点下方按钮。") : "噜噜在打盹，轻点它就能叫醒。"));
                root.Children.Add(GoPlay("叫醒噜噜", "wake", true));
                return;
            }

            var panel = UI.Box("EAF1E5", 14);
            panel.Padding = new Thickness(12, 12, 12, 12);
            panel.Margin = new Thickness(3, 10, 3, 5);
            var col = new StackPanel();
            panel.Child = col;
            root.Children.Add(panel);
            var line = new DockPanel();
            var small = UI.Text(l.Break ? "放松一下" : l.Timed ? "一起专注" : "下一轮", 13, "45624A", true);
            var rounds = UI.Text("今天 " + m.TodayCount + " 轮  ·  " + Math.Floor(m.TodaySeconds / 60) + " 分钟", 12, "53705C");
            DockPanel.SetDock(rounds, Dock.Right);
            line.Children.Add(rounds);
            line.Children.Add(small);
            col.Children.Add(line);
            timerText = UI.Text(l.Timed ? Life.ClockText(l.Remaining) : minutes.ToString("00") + ":00", 36, "254A37", true);
            timerText.FontFamily = new FontFamily("Segoe UI");
            timerText.HorizontalAlignment = HorizontalAlignment.Center;
            timerText.Margin = new Thickness(0, 2, 0, 3);
            col.Children.Add(timerText);
            if (l.Timed)
            {
                var bg = UI.Box("D7E3D4", 4);
                bg.Height = 5;
                progress = UI.Box("4C8164", 4);
                progress.HorizontalAlignment = HorizontalAlignment.Left;
                bg.Child = progress;
                col.Children.Add(bg);
            }

            var which = UI.Text(l.Active != null ? Life.Short(l.Active.Name, 23) : l.Break ? "喝口水，动一动肩膀。" : l.Busy ? "你忙你的，我就在旁边。" : "这段时间只做一件事。", 13, "42614D");
            which.HorizontalAlignment = HorizontalAlignment.Center;
            which.Margin = new Thickness(0, 7, 0, 0);
            col.Children.Add(which);
            if (!l.Timed)
            {
                var pick = Row(4);
                root.Children.Add(pick);
                foreach (int k in new int[]
                {
                    5,
                    15,
                    25,
                    45
                }

                )
                {
                    int n = k;
                    pick.Children.Add(Btn(n + " 分", () =>
                    {
                        minutes = m.Duration = n;
                        Refresh();
                    }, minutes == n, 12));
                }

                root.Children.Add(Label(l.Active == null ? "一起做什么？可以留空" : "输入新任务，或留空继续选中的便签"));
                AddEntry(root);
                var go = Btn(l.Active == null ? "开始专注" : "继续这件事", () => SetTask(true), true, 15);
                go.Height = 42;
                root.Children.Add(go);
            }
            else
            {
                var actions = Row(2);
                root.Children.Add(actions);
                actions.Children.Add(GoPlay(m.Paused ? "继续计时" : "暂停", "pause", true));
                actions.Children.Add(GoPlay("结束计时", "stop"));
                if (l.Busy)
                {
                    root.Children.Add(GoPlay("先歇 " + m.Gap + " 分钟", "break"));
                }

                if (l.Break)
                    root.Children.Add(GoPlay("继续下一轮", "next", true));
                root.Children.Add(Hint(l.Break ? "到点我会回来问你，要不要继续。" : "轻点噜噜看时间。到点会邀请你歇一会儿，便签由你决定什么时候完成。"));
            }

            if (l.Active != null)
                root.Children.Add(Btn("这件事做完了", () =>
                {
                    int k = l.Active.Id;
                    Close();
                    host.NoteDone(k);
                }, !l.Timed));
            if (!l.Timed)
            {
                root.Children.Add(Label("和噜噜说一句"));
                var check = Row(3);
                root.Children.Add(check);
                check.Children.Add(GoPlay("卡住了", "stuck"));
                check.Children.Add(GoPlay("有点累", "tired"));
                check.Children.Add(GoPlay("有好消息", "good"));
                root.Children.Add(Hint("写完按回车存便签，或直接开始。去「陪伴」可以喂食、玩耍和点播动作。"));
            }
        }

        void Notes(StackPanel root)
        {
            root.Children.Add(Label("记下手边的事   ·   " + l.OpenCount + " 件待办"));
            AddEntry(root);
            if (l.OpenCount > 0)
            {
                var noteList = new StackPanel();
                foreach (var n in m.Notes.Where(x => !x.Done))
                {
                    int id = n.Id;
                    bool picked = id == m.ActiveMemo;
                    var tile = UI.Box(picked ? "EBF2E7" : "F8F2E6", 12);
                    tile.Margin = new Thickness(2, 4, 2, 4);
                    tile.Padding = new Thickness(7, 6, 7, 6);
                    var body = new StackPanel();
                    tile.Child = body;
                    var title = UI.Text((picked ? "●  " : "") + n.Name, 13, "453522", true);
                    title.Margin = new Thickness(4, 3, 3, 4);
                    title.TextWrapping = TextWrapping.Wrap;
                    body.Children.Add(title);
                    var line = Row(3);
                    body.Children.Add(line);
                    line.Children.Add(Btn(picked ? "已选中" : "选中", () =>
                    {
                        if (l.Busy)
                        {
                            Message("先结束正在进行的专注。");
                            return;
                        }

                        l.PickTask(id);
                        Go(0);
                        host.Apply();
                    }, picked, 12));
                    string label = n.Due > 0 ? "取消提醒" : "10 分钟提醒";
                    var remind = Btn(label, () =>
                    {
                        l.Remind(id, n.Due > 0 ? 0 : 10);
                        Refresh();
                    }, false, 11);
                    line.Children.Add(remind);
                    line.Children.Add(Btn("做好了", () =>
                    {
                        Close();
                        host.NoteDone(id);
                    }, false, 12));
                    if (n.Due > 0)
                        body.Children.Add(Hint("约在 " + Life.Epoch.AddSeconds(n.Due).ToLocalTime().ToString("MM/dd HH:mm") + " 提醒，专注和安静模式下顺延。"));
                    noteList.Children.Add(tile);
                }

                root.Children.Add(new ScrollViewer { MaxHeight = 235, Content = noteList, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
            }
            else
                root.Children.Add(Hint("这里留给想做的事。例：给今天的实验记两行结论。"));
            int completed = m.Notes.Count(x => x.Done);
            if (completed > 0)
            {
                root.Children.Add(Label("已完成   ·   " + completed));
                var old = new StackPanel();
                foreach (var n in m.Notes.Where(x => x.Done))
                {
                    int id = n.Id;
                    var line = new DockPanel();
                    var undo = Btn("恢复", () =>
                    {
                        l.Complete(id);
                        Refresh();
                    }, false, 11);
                    undo.Width = 57;
                    DockPanel.SetDock(undo, Dock.Right);
                    line.Children.Add(undo);
                    var txt = UI.Text("✓   " + Life.Short(n.Name, 19), 12, "5A745C");
                    txt.ToolTip = n.Name;
                    txt.Margin = new Thickness(7, 1, 1, 1);
                    line.Children.Add(txt);
                    old.Children.Add(line);
                }

                root.Children.Add(new ScrollViewer { MaxHeight = 95, Content = old, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
            }

            root.Children.Add(Hint("只存本机。到点提醒一次，点气泡可直接开始专注。"));
        }

        void Actions(StackPanel root)
        {
            if (l.Timed || m.Sleeping)
            {
                root.Children.Add(UI.Pic(art.Get(m.Sleeping ? l.BedPose : l.Busy ? "desk" : "drink"), 126));
                root.Children.Add(Hint(m.Sleeping ? (l.DeepSleep ? "现在睡得很沉，只有点下方按钮才能叫醒它。" : "让它多睡一会，或者轻轻叫醒。") : "正在计时。想换个玩法，可以先结束这一轮。"));
                root.Children.Add(GoPlay(m.Sleeping ? "叫醒噜噜" : "结束计时", m.Sleeping ? "wake" : "stop", true));
                return;
            }


            var bar = Row(4);
            bar.Margin = new Thickness(0, 7, 0, 3);
            root.Children.Add(bar);
            for (int i = 0; i < 4; i++)
            {
                int n = i;
                bar.Children.Add(Btn(new[] { "找你玩", "一起忙", "歇一歇", "小剧场" }[n], () =>
                {
                    actionTab = n;
                    Go(page);
                }, actionTab == n, 12));
            }

            var features=Row(2);
            features.Children.Add(Btn("日常集  ·  "+art.Items.Count(c=>Life.FreshClip(c.Name)),()=>SelectTab(4),actionTab==4,12));
            features.Children.Add(Btn("奇遇册  ·  "+m.Shared.Count+" / "+Life.Moments.Count,()=>SelectTab(5),actionTab==5,12));
            root.Children.Add(features);
            string kind = new[]{"play","work","rest","story","",""}[actionTab];
            var rows = art.Items.Where(c => actionTab==4 ? Life.FreshClip(c.Name) :
                actionTab==5 ? Life.Moments.ContainsKey(c.Name) : c.Kind == kind).ToList();
            if(actionTab==5)root.Children.Add(Hint("选一段，等气泡出现再点噜噜。一起完成的奇遇会亮起。"));
            var tiles = new UniformGrid
            {
                Columns = 4,
                Rows = (rows.Count + 3) / 4
            };
            foreach (var c in rows)
            {
                string key = c.Name;
                var box = new StackPanel
                {
                    VerticalAlignment = VerticalAlignment.Center
                };
                box.Children.Add(UI.Pic(art.Get(key), 57));
                var label = UI.Text(c.Label, 12, "553A22", true);
                label.HorizontalAlignment = HorizontalAlignment.Center;
                box.Children.Add(label);
                bool shared=actionTab==5 && m.Shared.Contains(key);
                var b = UI.Click(box, () => ActionKey("play/" + key), shared?"DDEEDC":"F8F1E5", "FFE6AE");
                if(actionTab==5)b.ToolTip=shared?Life.Moments[key].Note:"等它开口，点一下试试。";
                b.Height = 87;
                b.Margin = new Thickness(3);
                tiles.Children.Add(b);
            }

            root.Children.Add(new ScrollViewer { MaxHeight = 282, Content = tiles, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
            var quick = Row(3);
            quick.Margin = new Thickness(0, 6, 0, 4);
            root.Children.Add(quick);
            quick.Children.Add(Btn("开饭啦",()=>Go(8),true));
            quick.Children.Add(GoPlay(l.Stage < 0 ? "种花" : l.Stage == 3 ? "收花" : "看看小芽", "plant"));
            quick.Children.Add(GoPlay("睡觉", "sleep"));
            var lifeChoices=Row(2);
            lifeChoices.Children.Add(GoPlay("今天玩什么？","event"));
            lifeChoices.Children.Add(Btn("自己的小日子",()=>Go(10),true));
            root.Children.Add(lifeChoices);
            var stories=Row(2);
            stories.Children.Add(GoPlay("闻闻小花","play/daisy"));
            stories.Children.Add(GoPlay("预演晚安", "dream"));
            root.Children.Add(stories);
            root.Children.Add(Hint("白天摸摸头、戳肚皮，长按可以抱抱。夜里睡着后右键打开小屋，选「叫醒噜噜」。"));
        }

        void Days(StackPanel root)
        {
            root.Children.Add(Label("相伴第 " + l.Days + " 天   ·   累计 " + m.FocusCount + " 轮专注"));
            var stats = Row(3);
            root.Children.Add(stats);
            string[] labels =
            {
                "今天专注",
                "完成便签",
                "共同收藏"
            };
            int[] v =
            {
                (int)(m.TodaySeconds / 60),
                m.TodayDone,
                m.Treasures
            };
            for (int i = 0; i < 3; i++)
            {
                var box = UI.Box("FFEDC8", 12);
                var col = new StackPanel
                {
                    Margin = new Thickness(9)
                };
                var n = UI.Text(v[i] + new[] { " 分", " 件", " 件" }[i], 18, "664018", true);
                col.Children.Add(n);
                col.Children.Add(UI.Text(labels[i], 11, "846646"));
                box.Child = col;
                box.Margin = new Thickness(3);
                stats.Children.Add(box);
            }

            var parts = new List<string>();
            for (int i = 0; i < m.Pocket.Length; i++)
                if (m.Pocket[i] > 0)
                    parts.Add(Life.Items[i] + " × " + m.Pocket[i]);
            if (m.PaperCranes > 0)
                parts.Insert(0, "纸鹤 × " + m.PaperCranes);
            if (parts.Count > 0)
                root.Children.Add(Hint(string.Join("　", parts)));
            if(m.Shared.Count>0)
                root.Children.Add(Btn("一起经历了 "+m.Shared.Count+" 件小事    ·    打开奇遇册",()=>SelectTab(5)));
            root.Children.Add(Label("我们的日记"));
            var lines = new StackPanel();
            foreach (string s in m.Diary)
            {
                var text = Hint(s);
                text.Foreground = UI.Paint("534537");
                lines.Children.Add(text);
            }

            root.Children.Add(new ScrollViewer { Height = 218, Content = lines, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
            if (!l.Timed && !m.Sleeping)
                root.Children.Add(GoPlay("去找一件小东西", "find"));
        }

        Border Toggle(string s, bool on, Action cb)
        {
            var b = new DockPanel();
            var r = UI.Text(on ? "开" : "关", 12, on ? "36553A" : "8C7961", true);
            DockPanel.SetDock(r, Dock.Right);
            b.Children.Add(r);
            b.Children.Add(UI.Text(s, 12, "493B29", true));
            var bt = UI.Click(b, () =>
            {
                cb();
                Refresh();
            }, on ? "EAF1E5" : "F7F0E4", "FFE5AF");
            bt.Padding = new Thickness(11, 8, 11, 8);
            bt.Margin = new Thickness(3, 2, 3, 2);
            return bt;
        }

        void Choose(StackPanel root, string title, string[] choices, int selected, Action<int> cb)
        {
            root.Children.Add(Label(title));
            var row = Row(choices.Length);
            root.Children.Add(row);
            for (int i = 0; i < choices.Length; i++)
            {
                int k = i;
                row.Children.Add(Btn(choices[i], () =>
                {
                    cb(k);
                    Refresh();
                }, selected == i, 12));
            }
        }

        void Settings(StackPanel root)
        {
            root.Children.Add(Btn("性格与心情    ·    "+l.Style,()=>Go(7),true));
            root.Children.Add(Btn("指针小互动   ·   "+(m.PlayWithPointer?"偶尔":"已关"),()=>Go(15)));
            root.Children.Add(Btn("自己的小日子    ·    玩耍与偷吃",()=>Go(10)));
            root.Children.Add(Btn(l.NewBuild?"发现新版本  "+m.RemoteTag:"检查更新    ·    "+Distribution.Label,()=>Go(9)));
            root.Children.Add(Btn("作息与午睡   ·   " + (m.DailyRhythm ? Life.WallClock(m.BedMinute) + " – " + Life.WallClock(m.RiseMinute) : "夜间作息已关"), () => Go(6),true));
            root.Children.Add(Label("希望噜噜怎么叫你？可留空"));
            var entry = new DockPanel();
            var set = Btn("保存", () =>
            {
                m.Nick = Life.Clean(nick.Text, 9);
                Refresh();
                Message("记住啦。");
            }, false, 12);
            set.Width = 66;
            DockPanel.SetDock(set, Dock.Right);
            entry.Children.Add(set);
            nick = Edit(m.Nick, 9);
            entry.Children.Add(nick);
            root.Children.Add(entry);
            Choose(root, "休息时长", new[] { "3 分", "5 分", "10 分" }, Array.IndexOf(new[] { 3, 5, 10 }, m.Gap), k => m.Gap = new[] { 3, 5, 10 }[k]);
            Choose(root, "大小", new[] { "小巧", "标准", "大只" }, m.Zoom, k => m.Zoom = k);
            Choose(root, "主动邀请", new[] { "偶尔", "平常", "活泼" }, m.Pace, k => m.Pace = k);
            root.Children.Add(Toggle("安静模式 · 不主动打扰", m.Quiet, () =>
            {
                m.Quiet = !m.Quiet;
                if (m.Quiet)
                {
                    l.Cancel();
                    l.Idle();
                }
            }));
            root.Children.Add(Toggle("计时期间在头顶显示倒计时", m.PinTime, () => m.PinTime = !m.PinTime));
            root.Children.Add(Toggle("离开时打盹，回来时迎接", m.Welcome, () => m.Welcome = !m.Welcome));
            root.Children.Add(Toggle("桌前 45 分钟后邀我歇一歇", m.DeskBreak, () => m.DeskBreak = !m.DeskBreak));
            root.Children.Add(Toggle("允许自己散步", m.Roaming, () => m.Roaming = !m.Roaming));
            root.Children.Add(Toggle("快速甩动时抛起", m.ThrowEnabled, () => m.ThrowEnabled = !m.ThrowEnabled));
            root.Children.Add(Toggle("保持在其他窗口上方", m.Pin, () => m.Pin = !m.Pin));
            root.Children.Add(Hint("离席判断只用系统空闲时长，不读取按键、窗口内容或聊天。"));
            root.Children.Add(Btn("回到主屏右下角", () =>
            {
                host.ResetPlace();
                Refresh();
            }));
            root.Children.Add(Btn("关于噜噜陪你 · 代码与素材许可", () => Go(5)));
        }

        void AdjustClock(bool bedtime, int delta)
        {
            int t=((bedtime ? m.BedMinute : m.RiseMinute)+delta+1440)%1440;
            if(t==(bedtime?m.RiseMinute:m.BedMinute))
            {
                Message("起床和睡觉时间需要错开。");
                return;
            }
            if(bedtime)m.BedMinute=t; else m.RiseMinute=t;
            l.RhythmChanged();
            Refresh();
        }
        void ClockRow(StackPanel root, bool bedtime)
        {
            root.Children.Add(Label(bedtime ? "睡觉时间" : "起床时间"));
            var row=Row(3);
            row.Children.Add(Btn("早半小时",()=>AdjustClock(bedtime,-30)));
            var clock=UI.Text(Life.WallClock(bedtime?m.BedMinute:m.RiseMinute),20,"315B47",true);
            clock.HorizontalAlignment=HorizontalAlignment.Center;
            row.Children.Add(clock);
            row.Children.Add(Btn("晚半小时",()=>AdjustClock(bedtime,30)));
            root.Children.Add(row);
        }
        void NightPage(StackPanel root)
        {
            root.Children.Add(Label("跟着这台电脑的本地时间生活"));
            root.Children.Add(Toggle("晚上自己睡，早上自己醒",m.DailyRhythm,()=>{
                m.DailyRhythm=!m.DailyRhythm; l.RhythmChanged();
            }));
            ClockRow(root,true);
            ClockRow(root,false);
            Choose(root,"睡姿 · 自动时白天枕手，夜里用小枕头",new[]{"自动","枕手趴睡","枕头晚安"},m.BedStyle,k=>m.BedStyle=k);
            root.Children.Add(Hint("睡觉到起床之间是深睡时间，拖动、轻点和长按都不会吵醒它。右键选「叫醒噜噜」，它会困困地陪你，最长约 15 分钟，有时站着就睡着了。计时优先。"));
            root.Children.Add(Toggle("午后或特别困时小睡 8 分钟",m.PowerNaps,()=>{
                m.PowerNaps=!m.PowerNaps; l.RhythmChanged();
            }));
            root.Children.Add(Hint("13:00 到 13:30 或精力低时，一天最多小睡一次。手动点「睡觉」会睡到你叫醒。"));
            if(!m.Sleeping && !l.Timed) root.Children.Add(GoPlay("预演一次晚安 · 约半分钟","dream",true));
            if(m.Sleeping) root.Children.Add(GoPlay("叫醒噜噜","wake",true));
            root.Children.Add(Btn("返回偏好",()=>Go(4)));
        }

        internal static string CodeLicense()
        {
            var assembly = typeof(PanelWindow).Assembly;
            using (var text = new System.IO.StreamReader(assembly.GetManifestResourceStream("LICENSE")))
                return text.ReadToEnd();
        }

        void About(StackPanel root)
        {
            root.Children.Add(Label("噜噜陪你   ·   " + typeof(PanelWindow).Assembly.GetName().Version.ToString(3)));
            root.Children.Add(Hint("水豚噜噜非官方同人桌宠。角色相关权利归原权利人所有。"));
            root.Children.Add(Hint("以下 MIT 许可仅适用于程序代码。角色形象、图标和内置动画不包含在授权范围内。"));
            root.Children.Add(new ScrollViewer
            {
                Height = 210,
                Content = Hint(CodeLicense()),
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto
            });
            root.Children.Add(Btn("返回偏好", () => Go(4), true));
        }

        internal void SelectTab(int tab)
        {
            actionTab = tab;
            Go(2);
        }
    }
}
