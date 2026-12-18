using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Input;
using System.Collections.Generic;
namespace LuluLife {
 public sealed partial class Props : FrameworkElement {
    public Court C;
    public bool Behind,Glove=true,Icon;
    static readonly Dictionary<string,Brush> palette=new Dictionary<string,Brush>();
    static readonly Dictionary<string,Geometry> contours=new Dictionary<string,Geometry>();
    static readonly Dictionary<string,Pen> pens=new Dictionary<string,Pen>();
    public Props(bool back){Width=656;Height=362;Behind=back;SnapsToDevicePixels=false;Cursor=Cursors.Hand;}
    static Color ColorAt(string s){return (Color)ColorConverter.ConvertFromString("#"+s);}
    static Brush B(string s){
       Brush b;if(palette.TryGetValue(s,out b))return b;
       var z=s.Split('/');
       if(z.Length==1)b=new SolidColorBrush(ColorAt(s));
       else{
          var v=new LinearGradientBrush{StartPoint=new Point(.42,0),EndPoint=new Point(.58,1)};
          for(int i=0;i<z.Length;i++)v.GradientStops.Add(new GradientStop(ColorAt(z[i]),i/(z.Length-1.0)));
          b=v;
       }
       b.Freeze();palette[s]=b;return b;
    }
    static Pen P(string s,double w){
       if(s==null)return null;
       string id=s+":"+w;
       Pen p;if(pens.TryGetValue(id,out p))return p;
       p=new Pen(B(s),w){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};p.Freeze();pens[id]=p;return p;
    }
    DrawingContext g;
    void L(double x,double y,double a,double b,string s,double w){g.DrawLine(P(s,w),new Point(x,y),new Point(a,b));}
    void E(double x,double y,double w,double h,string s){g.DrawEllipse(B(s),null,new Point(x,y),w,h);}
    void R(double x,double y,double w,double h,double r,string s){g.DrawRoundedRectangle(B(s),null,new Rect(x,y,w,h),r,r);}
    void D(string path,string s,string stroke=null,double strokeSize=1){
       Geometry a;if(!contours.TryGetValue(path,out a)){a=Geometry.Parse(path);a.Freeze();contours[path]=a;}
       g.DrawGeometry(s==null?null:B(s),P(stroke,strokeSize),a);
    }
    void At(double x,double y,double angle){
       g.PushTransform(new TranslateTransform(x,y));g.PushTransform(new RotateTransform(angle));
    }
    void Up(){g.Pop();g.Pop();}
    protected override void OnRender(DrawingContext dc){
      if(C==null)return;
      g=dc;switch(C.Toy){
       case 1:Tug();break;case 2:Ice();break;case 3:Feather();break;case 4:Swing();break;case 5:Meal();break;
      }
      if(!Behind&&Glove&&C.HandFade>.005)Petting();
    }
    void Petting(){
       g.PushOpacity(C.HandFade);
       At(C.HandX,C.HandY-4,6+12*C.HandSlope);
       g.PushTransform(new ScaleTransform(.71,.71));
       E(0,4,15,3,"28764420");
       // Small cream mitten with three fingers and a knitted cuff.
       D("M21 -13 Q11 -18 3 -20 Q-3 -22 -3 -17 L-12 -18 C-17 -19 -20 -15 -16 -12 C-22 -12 -23 -6 -18 -5 C-21 -2 -17 2 -13 1 L-3 1 Q0 1 2 -1 Q-3 5 2 7 C10 9 12 2 20 1Z","FFFFF3/FFFBE9/F3D4AF","BB885D",1.5);
       D("M-16 -12L-7 -11 M-18 -5L-9 -5 M-2 -17 Q2 -17 5 -16 M2 -1 Q4 -3 8 -3",null,"E3BC93",1.4);
       R(16,-16,10,21,4,"A7D7BC/65AB91/4A8977");
       L(19,-12,19,1,"D4EFD7",1.2);
       g.Pop();Up();g.Pop();
    }
    void Tug(){
       double slack=C.Slack;
       double a=C.RopeX+slack*43,b=C.RopeY+slack*(305-C.RopeY),x=C.HX,y=C.HY;
       if(Behind){
          if(C.Round<=0&&!C.ClassicTug&&!Icon){
             for(int j=0;j<9;j++)L(566,184+j*16,566,190+j*16,"AAC3A38D",2);
             L(547,172,566,172,"688D7A",2.5);L(559,166,566,172,"688D7A",2.5);L(559,178,566,172,"688D7A",2.5);
          }
          L(260,333,432,333,"DDC395",4);L(277,322,277,345,"C3844B",3);L(415,322,415,345,"C3844B",3);
          R(346+C.Contest-5,327,10,13,4,"CA5C41");
          for(int n=-2;n<=2;n++)L(346+n*23,331,346+n*23,336,"D3AA72",1.5);
          return;
       }
       double sag=(5+53*(1-Math.Min(1,C.Tension)))*(1-slack)+slack*10;
       if(C.Cheering&&C.ElapsedResult<1.9){
         double t=C.ElapsedResult;
         for(int j=0;j<6;j++){
           double z=(t-.25-.18*(j%3))/.92;
           if(z<=0||z>=1)continue;
           int sign=j<3?-1:1;
           double u=C.X+sign*(69+(j%3)*9+12*z),v=Court.Floor-136-57*z-27*(j%3);
           g.PushOpacity(Math.Sin(Math.PI*z));At(u,v,sign*(17+z*87));
           D("M0 -9 Q1.3 -1.4 8 0 Q1.6 1.4 0 9 Q-1.6 1.4 -8 0 Q-1.3 -1.4 0 -9",j%2==0?"F9B547":"E89160");Up();g.Pop();
         }
       }
       double marker=346+C.Contest,midY=b+(y-b)*.51+sag;
       double angle=Math.Atan2(y-b,x-a)*180/Math.PI;
       int num=47;
       for(int pass=0;pass<3;pass++){
        double u=a,v=b;
        for(int j=1;j<=num;j++){
         double t=(double)j/num;
         double px=a+(x-a)*t,py=b+(y-b)*t+sag*4*t*(1-t);
         if(pass<2)L(u,v,px,py,pass==0?"AD713B":"F0B861",pass==0?9:7);
         else if((j%2)==1)L(u-1,v+2,px,py-2,"FFE0A1",2.3);
         u=px;v=py;
        }
       }
       double ratio=Court.Clip((marker-a)/Math.Max(x-a,1),.22,.86);
       midY=b+(y-b)*ratio+sag*4*ratio*(1-ratio);
       At(a+ratio*(x-a),midY,0);
       D("M-5 -4H5L10 24L1 19L-8 24Z","F67D5E/C64C3C");R(-6,-6,12,11,3,"FFB980/E76850");Up();
       E(a,b,7,7,"FFD585/AB6433");
       At(x,y,angle);
       E(0,0,32,28,"01000000");
       g.DrawEllipse(null,P("99663B",12),new Point(4,0),22,17);
       g.DrawEllipse(null,P("FDD996/DB943F",9),new Point(4,0),22,17);
       R(-20,-8,11,16,4,"D9F5D6/6BAD96");
       R(17,-16,14,32,6,"FFF0C6/F0805D/C64C36");Up();
       if(C.Drag==4){
         R(x-30,y-43,60,6,3,"42694D30");
         R(x-30,y-43,60*C.Grip,6,3,C.Grip<.45?"D27357":"639C7D");
       }
    }
    void Ice(){
       if(Behind){
         E(494,328,44,6,"24795532");
         R(460,315,68,11,5,"FDF1C7/D79E5B");
         R(488,293,12,25,4,"C48347/EABB78");
         E(494,293,27,7,"BE8551");E(494,290,27,6,"F2CA86");E(494,290,15,3,"9E6337");
         return;
       }
       if(C.Eating||C.NoCone)return;
       At(C.HX,C.HY,0);
       E(0,0,32,54,"01000000");
       D("M-18 0H18L3 41Q0 47 -3 41Z","F8C575/F6B96A/C37A37","B87B39",1.25);
       for(int n=0;n<3;n++){
         double yy=6+n*9,span=14-3.3*n;
         L(-span,yy,span*.59,yy+11,"C4804281",1.7);L(span,yy,-span*.59,yy+11,"B77D36",1.4);
       }
       R(-19,-3,38,9,4,"FFE1A0/E2A34E");
       E(0,-8,20,16,"FFFFF8/FFEDD6/E7B193");
       for(int n=-2;n<3;n++)E(n*8,-5+Math.Abs(n),5,5,"FFFFF9/F6DCBE");
       E(-6,-10,2.2,2.5,"5E3625");E(6,-10,2.2,2.5,"5E3625");
       D("M-2 -8 Q0 -5 2 -8",null,"97573D",1.3);
       D("M-15 -22 Q-16 -27 -10 -32 Q-5 -41 4 -42 Q11 -42 15 -28 Q17 -19 9 -17 L-8 -17Q-13 -17 -15 -22Z","FD8298/E3335B/B41140");
       for(int n=0;n<8;n++)E((n%3-1)*7+(n/3%2)*2,-22-(n/3)*6,1,1.35,"FFE4A2");
       D("M-4 -40Q-12 -40 -10 -46 Q-3 -46 -1 -41 Q3 -50 9 -46 Q7 -40 -4 -40","669B53");
       if(C.Contact>0){R(-25,-57,50,4,2,"73BF9855");R(-25,-57,50*Math.Min(1,C.Contact/(C.Upset?.9:.355)),4,2,"4C9571");}
       Up();
    }
    void Feather(){
       if(Behind)return;
       At(C.HX,C.HY,11*C.Amused*Math.Sin(C.Now*13));
       E(20,1,35,28,"01000000");
       D("M0 0 C7 -15 20 -22 39 -11 L32 -10 L42 -7 Q43 -1 34 4 L27 4 L29 8 Q13 12 0 0","A2EAD3/66C1AF/377A75","397E74",1.1);
       D("M2 0 Q23 -10 52 8",null,"FAE7B2",2.6);
       D("M13 -3 L20 -11 M21 -3 L27 -12 M14 -3 L20 3 M23 -2 L28 2",null,"B5E5CB",1.2);
       L(44,4,69,19,"AF6E3A",8);L(44,3,69,18,"F3B768",5);L(41,6,46,0,"F5D78B",4);Up();
       if(C.Amused>.26){
        for(int j=0;j<3;j++){
           double t=(C.Now*1.5+j*.32)%1;
           g.PushOpacity(Math.Sin(t*Math.PI));At(C.X+(j%2==0?-1:1)*(78+9*t),C.Y-104-67*t,t*20);
           D("M0 4 C-16 -5 -3 -11 0 -5 C4 -11 15 -5 0 4","F39284");Up();g.Pop();
        }
       }
    }
    void Swing(){
       double theta=C.AngleS,x=C.X,y=C.Y-7;
       if(Behind){
         // Two fixed supports with independent equal-length ropes.
         L(178,23,478,23,"805235",13);L(178,20,478,20,"D09A60",9);
         for(int j=-1;j<=1;j+=2){
           double a=328+j*72,b=x+j*72;
           E(a,28,10,11,"F4B966/936637");E(a,28,6,7,"694939");
           L(a,31,b,y,"9B6839",5);L(a-1,31,b-1,y,"EDCB88",2.7);
           R(b-5,y-12,10,17,4,"AF8556/5D8C69");
         }
         for(int i=0;i<4;i++){
           int sign=i<2?-1:1;At(328+sign*(134+12*(i%2)),19,(i%2==1?36:-29)*sign);
           E(0,0,16,6.8,i%2==1?"A4CB81/659B67":"BDD989/739E62");Up();
         }
         R(x-90,y-2,180,18,8,"FCDA91/C68948/B66F37");R(x-88,y-4,176,10,5,"FFDF9C/DFAD65");
       }else{
         for(int s=-1;s<=1;s+=2){
           E(x+s*72,y+4,6,5,"FFDB97/BC8249");E(x+s*72,y+2,3,2.7,"967044");
         }
       }
    }
 }
}
