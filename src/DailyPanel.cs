using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace LuluLife
{
    public partial class PanelWindow
    {
        static Border Meter(string title,double points,string color)
        {
            var box=UI.Box("FCF2DD",10);
            box.Margin=new Thickness(3);
            var stack=new StackPanel{Margin=new Thickness(9,7,9,8)};
            var row=new DockPanel();
            var value=UI.Text(Math.Round(Life.Clamp(points)).ToString(),12,"665035",true);
            DockPanel.SetDock(value,Dock.Right);row.Children.Add(value);row.Children.Add(UI.Text(title,12));
            stack.Children.Add(row);
            var bg=UI.Box("E8DDC8",4);
            bg.Height=6;bg.Margin=new Thickness(0,6,0,0);
            var fill=UI.Box(color,4);fill.HorizontalAlignment=HorizontalAlignment.Left;
            bg.SizeChanged+=(s,e)=>fill.Width=Math.Max(0,bg.ActualWidth*Life.Clamp(points)/100);
            bg.Child=fill;stack.Children.Add(bg);box.Child=stack;return box;
        }
        void Mind(StackPanel root,bool food)
        {
            var card=UI.Box(food?"FAE6CB":"E8F0E3",14);
            card.Margin=new Thickness(3,5,3,5);card.Padding=new Thickness(6,6,10,6);
            var dock=new DockPanel();
            string id=m.Sleeping?l.BedPose:m.PoutUntil>l.Now?"pout":m.Food<=30?"rumble":m.Strain>=68?"sulk":m.Strain>=43?"slump":l.Now-m.LastIce<440?"savor":l.IsDrowsy?"droop":food?"rice":"bashful";
            var face=UI.Pic(art.Get(l.First(id,"heart")),70);
            DockPanel.SetDock(face,Dock.Left);dock.Children.Add(face);
            var text=new StackPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(5,2,0,2)};
            text.Children.Add(UI.Text(l.Feeling,16,"335945",true));
            var why=Hint(l.Thought);
            why.Margin=new Thickness(0,3,0,0);why.Foreground=UI.Paint("685339");text.Children.Add(why);
            dock.Children.Add(text);card.Child=dock;root.Children.Add(card);
            var stats=Row(3);
            stats.Children.Add(Meter("精力",m.Rest,"629571"));
            stats.Children.Add(Meter("饱腹",m.Food,"E7A047"));
            stats.Children.Add(Meter("烦躁",m.Strain,"CB8560"));
            root.Children.Add(stats);
        }
        void PersonalityPage(StackPanel root)
        {
            Mind(root,false);
            root.Children.Add(Label("性格预设   ·   "+l.Style));
            var presets=Row(2);
            var others=Row(2);
            string[] names={"安静搭子","软糯黏人","好奇贪玩","陪读伙伴"};
            for(int i=0;i<names.Length;i++){
                int k=i;
                (k<2?presets:others).Children.Add(Btn(names[k],()=>{l.Preset(k);Refresh();},l.Style==names[k]));
            }
            root.Children.Add(presets);root.Children.Add(others);
            Choose(root,"活跃度",new[]{"慢悠悠","自在","好动"},m.Activity<35?0:m.Activity<70?1:2,k=>m.Activity=new[]{15,45,90}[k]);
            Choose(root,"亲近感",new[]{"独立","随和","黏人"},m.Affection<35?0:m.Affection<70?1:2,k=>m.Affection=new[]{25,55,85}[k]);
            int[] voices={0,1,2,3,4,5,6};
            Choose(root,"主动开口上限   ·   每小时 "+m.Voice+" 次",voices.Select(n=>n==0?"关":n.ToString()).ToArray(),m.Voice,k=>m.Voice=k);
            root.Children.Add(Hint("只限制它主动说话。手动互动、计时结束、便签和版本提醒单独处理。"));
            root.Children.Add(Toggle("主动邀请我一起解锁奇遇",m.Invitations,()=>{
                m.Invitations=!m.Invitations;
                if(!m.Invitations)m.ReturnTo="";
            }));
            root.Children.Add(Toggle("跟着桌前节奏感到疲惫、烦躁",m.DailyLife,()=>{
                m.DailyLife=!m.DailyLife;
                if(!m.DailyLife){m.Strain=0;m.FollowKind="";m.Continuous=0;m.MealWait=0;m.UnwindUntil=0;}
            }));
            root.Children.Add(Toggle("饿了等 15 分钟，自己去吃饭",m.AutoMeal,()=>{
                m.AutoMeal=!m.AutoMeal;
                if(!m.AutoMeal)m.MealWait=0;
            }));
            root.Children.Add(Btn("返回偏好",()=>Go(4)));
        }
        bool confirmForget;
        void LittleDays(StackPanel root){
            root.Children.Add(Label("自己的小日子   ·   互动试演"));
            if(l.Timed || m.Sleeping || l.NightOffDuty || l.Away){
                root.Children.Add(Hint(l.Timed?"先完成这一轮计时吧。":"让它好好睡一觉，白天再来试演。"));
            }else{
                var cards=Row(3);
                string[] names={"偷吃甜筒","闹小脾气","自己玩"};
                string[] keys={"trycone","trysulk","trytoys"};
                string[] clips={"lick","grump","juggle"};
                for(int i=0;i<3;i++){
                    int k=i;
                    var col=new StackPanel {VerticalAlignment=VerticalAlignment.Center};
                    col.Children.Add(UI.Pic(art.Get(clips[k]),70));
                    var txt=UI.Text(names[k],13,"553823",true);
                    txt.HorizontalAlignment=HorizontalAlignment.Center;col.Children.Add(txt);
                    var b=UI.Click(col,()=>ActionKey(keys[k]),new[]{"FCE5D9","FFF1C8","E2EFE7"}[k],"FFE2A0");
                    b.Height=105;b.Margin=new Thickness(3);cards.Children.Add(b);
                }
                root.Children.Add(cards);
                root.Children.Add(Hint("趁它偷吃时点一下，或等它偷看时摸摸头。也试试不点它。试演不会消耗今天的甜筒额度。"));
            }
            root.Children.Add(Label("平时怎么过"));
            root.Children.Add(Toggle("自己玩、挑点心、闹脾气再消气",m.SelfPlay,()=>m.SelfPlay=!m.SelfPlay));
            root.Children.Add(Toggle("偶尔偷吃甜筒，每天最多两次",m.SweetTooth,()=>m.SweetTooth=!m.SweetTooth));
            if(!m.DailyLife||!m.AutoMeal)root.Children.Add(Hint("自主进食已暂停。请在性格与心情里开启桌前疲劳和自动吃饭。"));
            else root.Children.Add(Hint("安静模式和专注期间会暂停。只关主动说话，仍会自己玩。"));
            root.Children.Add(Label("它记住的小事"));
            root.Children.Add(Toggle("记住陪伴时段和投喂偏好",m.LearnHabits,()=>m.LearnHabits=!m.LearnHabits));
            int slot=l.FamiliarSlot;string favorite=l.FamiliarFood;
            if(m.LearnHabits){
                string when=slot<0?"还在熟悉你常来的时间。":"最近常在 "+(slot*3)+" 点到 "+(slot*3+3)+" 点见到你。";
                string food=favorite==""?"再喂几次就记住啦。":"你常喂它"+art.Clips[favorite].Label+"。";
                root.Children.Add(Hint(when+food));
            }
            root.Children.Add(Hint("仅在本机记录近两周互动过的时段和最近 12 次投喂。关闭后停止记录和使用。"));
            if(m.HandFed.Count>0 || m.VisitsBySlot.Count>0){
                if(!confirmForget)root.Children.Add(Btn("清除习惯记录",()=>{confirmForget=true;Refresh();}));
                else{
                    var choice=Row(2);
                    choice.Children.Add(Btn("保留",()=>{confirmForget=false;Refresh();},true));
                    choice.Children.Add(Btn("确认清除习惯",()=>{l.ForgetHabits();confirmForget=false;Refresh();}));
                    root.Children.Add(choice);
                }
            }
            var back=Row(2);
            back.Children.Add(Btn("性格与心情",()=>Go(7)));
            back.Children.Add(Btn("返回陪伴",()=>Go(2),true));
            root.Children.Add(back);
        }
        void FoodPage(StackPanel root)
        {
            Mind(root,true);
            if(l.Timed||m.Sleeping){
                root.Children.Add(Hint(m.Sleeping?"等睡醒再开饭吧。":"还在计时，结束后再来吃饭吧。"));
                root.Children.Add(Btn("回到小屋",()=>Go(0)));
                return;
            }
            root.Children.Add(Label("热乎的正餐"));
            var meals=Row(3);
            var snacks=new System.Windows.Controls.Primitives.UniformGrid { Columns=3 };
            foreach(string key in Life.FoodIDs){
                if(!art.Clips.ContainsKey(key))continue;
                bool food=key=="rice"||key=="noodle"||key=="yam";
                string selected=key;
                var stack=new StackPanel {VerticalAlignment=VerticalAlignment.Center};
                stack.Children.Add(UI.Pic(art.Get(key),64));
                var label=UI.Text(key=="ice"?"最爱 · 冰淇淋":art.Clips[key].Label,13,"513B22",true);
                label.HorizontalAlignment=HorizontalAlignment.Center;
                stack.Children.Add(label);
                var b=UI.Click(stack,()=>ActionKey("eat/"+selected),key=="ice"?"FBE1D8":"F7EFDF","FFE0A5");
                b.Margin=new Thickness(3);b.Height=99;
                (food?meals:snacks).Children.Add(b);
            }
            root.Children.Add(meals);
            root.Children.Add(Label("饭后小点心"));
            root.Children.Add(snacks);
            root.Children.Add(Hint("饭菜更管饱。冰淇淋最能哄它开心，刚吃过先等等。点播动作只看表演，来这里才会真的吃饱。"));
            root.Children.Add(Btn("返回陪伴",()=>Go(2)));
        }
        internal void UpgradeChanged(){if(page==9)Go(9);}
        void UpdatePage(StackPanel root)
        {
            root.Children.Add(Label("当前版本   ·   Windows   "+Distribution.Label));
            var summary=UI.Box("E9F1E5",14);summary.Margin=new Thickness(3,7,3,8);
            var stack=new StackPanel{Margin=new Thickness(13,12,13,12)};
            stack.Children.Add(UI.Text(l.NewBuild?"发现新版本 "+m.RemoteTag:"软件更新",17,"315943",true));
            string message=host.UpdateStatus;
            if(message=="" && m.LastSuccess>0)message="上次成功检查 "+Life.Epoch.AddSeconds(m.LastSuccess).ToLocalTime().ToString("MM/dd HH:mm");
            if(l.NewBuild && m.IgnoreTag==m.RemoteTag)message="已跳过本版。你仍然可以手动查看。";
            else if(l.NewBuild && m.DeferUpdate>l.Now)message="下次提醒 "+Life.Epoch.AddSeconds(m.DeferUpdate).ToLocalTime().ToString("MM/dd HH:mm");
            stack.Children.Add(Hint(message==""?"启动后自动检查，每天最多一次。":message));
            summary.Child=stack;root.Children.Add(summary);
            root.Children.Add(Btn("立即检查",()=>{host.CheckRelease(true);Go(9);},!l.NewBuild));
            root.Children.Add(Btn(l.NewBuild?"前往 GitHub 查看并下载":"查看 GitHub 发行页",()=>host.OpenRelease(),l.NewBuild));
            if(l.NewBuild){
                var later=Row(2);
                later.Children.Add(Btn("明天提醒",()=>{l.Defer(false);Refresh();}));
                later.Children.Add(Btn("跳过此版本",()=>{l.Defer(true);Refresh();}));
                root.Children.Add(later);
            }
            root.Children.Add(Toggle("自动检查正式版本",m.CheckForUpdates,()=>{
                m.CheckForUpdates=!m.CheckForUpdates;
                if(!m.CheckForUpdates&&l.Offer=="update")l.Cancel();
            }));
            root.Children.Add(Hint("只向 GitHub 查询公开版本，不发送便签和手帐。关闭后仍可手动检查。不会自动下载或运行文件。"));
            root.Children.Add(Label("怎样更新"));
            root.Children.Add(Hint("核对来源与校验值后，点「保存并退出」，再用下载的 LuluDay.exe 替换原程序。存档单独保存在本机。"));
            if(Distribution.IsPreview)root.Children.Add(Hint("本地互动预览使用独立存档，不联网检查更新。请手动打开发行页。"));
            root.Children.Add(Btn("返回偏好",()=>Go(4)));
        }
    }
}
