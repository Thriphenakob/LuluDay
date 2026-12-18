using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace LuluLife {
 public partial class Memory {public bool CuppedHands=true;}
 public sealed class Cuddle:FrameworkElement {
    readonly bool rear;
    double phase,age;
    public Cuddle(bool back){rear=back;Width=192;Height=208;IsHitTestVisible=false;Visibility=Visibility.Collapsed;}
    public static double Ease(double u){double z=Math.Max(0,Math.Min(1,u));return z*z*(3-2*z);}
    public static double Lift(double strength,double time){return -strength*(5.5+1.4*Math.Sin(time*3.2));}
    public static int SmileFrame(double t){
       // One gradual, open-eyed smile. The original mouth opens once and relaxes.
       if(t<.20)return 10+(int)Math.Round(Ease(t/.20)*3);
       if(t<.64)return 13+(int)Math.Round(Ease((t-.2)/.44)*9);
       if(t<.87)return 22+(int)Math.Round(Math.Sin((t-.64)/.23*Math.PI));
       return 22-(int)Math.Round(11*Ease((t-.87)/.51));
    }
    public static int HeartIndex(double t){
       if(t<.78)return 10+(int)Math.Round(20*Ease(t/.78));
       if(t<1.4)return 30+(int)Math.Round(2*Ease((t-.78)/.62));
       return 32+(int)Math.Round(8*(1-Math.Cos((t-1.4)*1.5)));
    }
    public static BitmapSource HeartFrame(Art art,double t){return art.Show("heart",HeartIndex(t));}
    public void State(double p,double seconds){
       if(p<=.002){Visibility=Visibility.Collapsed;return;}
       phase=p;age=seconds;Visibility=Visibility.Visible;InvalidateVisual();
    }
    static readonly Lazy<BitmapSource> cotton=new Lazy<BitmapSource>(Load);
    static BitmapSource Load(){
      using(var file=typeof(Cuddle).Assembly.GetManifestResourceStream("cuff.png")){
        var b=new BitmapImage();b.BeginInit();b.StreamSource=file;b.CacheOption=BitmapCacheOption.OnLoad;b.EndInit();b.Freeze();return b;
      }
    }
    static readonly Geometry heart=Geometry.Parse("M0 7 C-16 -2 -6 -13 0 -5 C6 -13 16 -2 0 7Z");
    static readonly Brush coral=UI.Paint("EE937B");
    static readonly Brush occlusion=Shadow();
    static Brush Shadow(){var b=new RadialGradientBrush(Color.FromArgb(105,126,57,27),Colors.Transparent);b.Freeze();return b;}
    protected override void OnRender(DrawingContext g){
       g.PushOpacity(Ease(phase*2.2));
       for(int sign=-1;sign<=1;sign+=2){
          double a=phase,breathe=Math.Sin((age-.3)*3.2);
          double squeeze=age<.47?0:age<1.75?Math.Pow(Math.Sin(Math.PI*(age-.47)/1.28),2)*a:0;
          double px=96+sign*(84-39*a-3.4*squeeze),py=179-12.5*a+breathe*1.25*a-1.75*squeeze+Lift(a,age);
          g.PushTransform(new TranslateTransform(px,py));
          g.PushTransform(new ScaleTransform(-sign,1));
          g.PushTransform(new RotateTransform(-22+27*a+1.7*breathe*a-3*squeeze));
          if(rear){
             g.DrawEllipse(UI.Paint("EDD1A9"),null,new Point(2,3),8,8);
          }else{
             g.DrawEllipse(occlusion,null,new Point(14,5),23,18);
             g.DrawImage(cotton.Value,new Rect(-29,-33,72,72));
          }
          g.Pop();g.Pop();g.Pop();
       }
       if(!rear&&age>.52&&age<1.73){
          double z=(age-.52)/1.21;g.PushOpacity(Math.Sin(z*Math.PI));
          g.PushTransform(new TranslateTransform(151+5*Math.Sin(z*4),89-42*z));
          g.DrawGeometry(coral,null,heart);g.Pop();g.Pop();
       }
       g.Pop();
    }
 }
 public partial class Desktop {
    readonly Cuddle backHands=new Cuddle(true),frontHands=new Cuddle(false);
    double lastHeldTime,letGoAt,closedStrength;
    bool embracing;
    void InstallCuddle(){
       canvas.Children.Insert(canvas.Children.IndexOf(body),backHands);
       canvas.Children.Insert(canvas.Children.IndexOf(body)+1,frontHands);
    }
    void DrawCuddle(bool active,double age){
       if(active){
         lastHeldTime=age;closedStrength=Cuddle.Ease(age/.53);embracing=true;
       }else if(embracing){letGoAt=L.Now;embracing=false;}
       double u=active?closedStrength:closedStrength*(1-Cuddle.Ease((L.Now-letGoAt)/.21));
       if(flying||rubbing||L.DeepSleep||visitor!=null)u=closedStrength=0;
       if(u<=.002){
         if(!active)closedStrength=0;
         Canvas.SetTop(body,92);
         backHands.State(0,0);frontHands.State(0,0);return;
       }
       double z=size/192;
       Canvas.SetTop(body,92+z*Cuddle.Lift(u,lastHeldTime));
       foreach(var part in new[]{backHands,frontHands}){
          if(!(part.RenderTransform is ScaleTransform)||Math.Abs(((ScaleTransform)part.RenderTransform).ScaleX-z)>.001)
            part.RenderTransform=new ScaleTransform(z,z);
          Canvas.SetLeft(part,(Width-size)*.5);Canvas.SetTop(part,92);
          part.State(M.CuppedHands?u:0,lastHeldTime);
       }
    }
 }
}
