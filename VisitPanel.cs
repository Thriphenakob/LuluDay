using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Shapes;
namespace LuluLife {
 public partial class PanelWindow {
   static void Ink(Canvas c,string path,string paint,string pen,double weight){
     var p=new System.Windows.Shapes.Path{Data=Geometry.Parse(path)};
     if(paint!=null)p.Fill=UI.Paint(paint);
     if(pen!=null){p.Stroke=UI.Paint(pen);p.StrokeThickness=weight;p.StrokeLineJoin=PenLineJoin.Round;p.StrokeEndLineCap=PenLineCap.Round;p.StrokeStartLineCap=PenLineCap.Round;}
     c.Children.Add(p);
   }
   static UIElement Symbol(int which){
     var c=new Canvas{Width=21,Height=22,IsHitTestVisible=false};
     if(which==0){
       Ink(c,"M2 10Q2 5 6 5H15Q19 5 19 10V17Q19 19 17 19H4Q2 19 2 17Z","F3AD53","925524",1.35);
       Ink(c,"M2 11H19 M6 5V11 M15 5V11",null,"925524",1.2);
       Ink(c,"M9 10H12V14H9Z","FFF4C5","925524",1);
     }else if(which==1){
       Ink(c,"M8 5Q10 -1 13 4Q14 6 11 8V10L2 16Q1 18 4 18H18Q20 18 19 16L11 10",null,"6C815E",1.9);
       Ink(c,"M8 17Q7 11 12 15Q17 11 16 17Q15 19 12 21Z","EE9D7F",null,0);
     }else if(which==2){
       Ink(c,"M4 4H17Q19 4 19 6V15H2V6Q2 4 4 4Z","B6D8DD","456C77",1.3);
       Ink(c,"M1 16H20L18 19H3Z","F7F0DA","456C77",1.3);
       Ink(c,"M8 9L10 11L14 7",null,"487C77",1.7);
     }else{
       Ink(c,"M2 2L5 18L9 14L13 20L16 18L12 12L18 11Z","FFF8DF","547562",1.4);
       Ink(c,"M15 1L16 4L20 5L16 6L15 9L14 6L11 5L14 4Z","F4AD3C",null,0);
     }
     return c;
   }
   Border LaunchTile(string label,int target,int symbol){
     var box=new Grid{Height=33};
     var icon=Symbol(symbol);((FrameworkElement)icon).HorizontalAlignment=HorizontalAlignment.Left;
     ((FrameworkElement)icon).Margin=new Thickness(5,0,0,0);
     var name=UI.Text(label,12,"514635",true);name.VerticalAlignment=VerticalAlignment.Center;name.Margin=new Thickness(30,0,15,0);name.HorizontalAlignment=HorizontalAlignment.Left;
     var arrow=UI.Text("›",18,"897962",true);arrow.HorizontalAlignment=HorizontalAlignment.Right;arrow.VerticalAlignment=VerticalAlignment.Center;arrow.Margin=new Thickness(0,0,5,1);
     box.Children.Add(icon);box.Children.Add(name);box.Children.Add(arrow);
     var tile=UI.Click(box,()=>Go(target),"FFFCF4","FFEBC7",9);
     tile.BorderThickness=new Thickness(1);tile.BorderBrush=UI.Paint("E8DCC5");tile.Margin=new Thickness(3,2,3,3);
     return tile;
   }
   void PointerSettings(StackPanel root){
     root.Children.Add(Label("牵手与指针互动"));
     root.Children.Add(Toggle("点小手牵着走",m.HandWalk,()=>m.HandWalk=!m.HandWalk));
     root.Children.Add(Toggle("主动找鼠标玩",m.PlayWithPointer,()=>m.PlayWithPointer=!m.PlayWithPointer));
     if(m.PlayWithPointer)root.Children.Add(Toggle("心情低落或累了会走近",m.SeekComfort,()=>m.SeekComfort=!m.SeekComfort));
     root.Children.Add(Hint("光标在身旁停一会儿，它会偶尔伸手，或用两只爪子抱一下。停在头顶上方，它可能把橘子顶起来。"));
     root.Children.Add(Hint("它会走到附近停住的指针旁边，等你安抚。四种主动动作共用 30 ～ 50 分钟的间隔。陪工、计时、睡觉和安静模式下暂停。"));
     root.Children.Add(Label("试给我看"));
     root.Children.Add(Hint("「走来靠靠」时可以自己选距离，在同一屏幕上把指针向左或向右移远，停半秒并等它走到。其他动作把指针放进小圆圈即可。"));
     var row=new UniformGrid{Columns=2,Rows=2};
     string[] labels={"碰一下","抱指针","顶橘子","走来靠靠"};
     for(int i=0;i<4;i++){
       int n=i+1;
       row.Children.Add(Btn(labels[i],()=>{
         if(!l.AvailableForPlay||m.Quiet||l.IsDrowsy||l.WorkingWithYou||l.Offer!=""){
            Message("等它空闲再试。工作、计时、休息、安静或等待回复时会暂停。");return;
         }
         if(n==3&&m.Outfit>=6){Message("先换下睡帽或恐龙头套，让橘子露出来。");return;}
         Close();host.TryMoment(n);
       }));
     }
     root.Children.Add(row);
     root.Children.Add(Hint("按住身体是抱抱，按住左右小手是牵手。轻点手也能短暂跟随，再点击或停下就松手。"));
     root.Children.Add(Btn("返回百宝箱",()=>Go(13)));
   }
 }
}
