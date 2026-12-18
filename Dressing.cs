using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;
namespace LuluLife {
 public static partial class Clothes {
   sealed class Fit {
     public double x=95,y=156,w=41,yaw,slope,lean;
     public byte[] hands;
   }
   static readonly Fit plain=new Fit();
   static readonly Dictionary<string,Fit[]> motion=new Dictionary<string,Fit[]>();
   static readonly byte[][] tex=new byte[14][],part=new byte[57][];
   static readonly double[] arcs=new double[2001];
   static readonly HashSet<string> original=Names("sleep pillow flop peek pine soak");
   static readonly HashSet<string> props=Names("desk read paper brush notes melon sand light drink tea rice noodle leaf daisy yam toy apple card star scarf pillowhug towel clock boat blocks drawing milk mug brushteeth tailor biscuit bubble focusbird glasses windmill");
   static readonly HashSet<string> folded=Names("stretcharm clap wait fingers sorry rumble chin patbelly belly bashful");
   static readonly HashSet<string> food=Names("ice savor iceoops nibble guilty lick stash");
   static HashSet<string> Names(string words){return new HashSet<string>(words.Split(' '));}
   static byte[] Read(BinaryReader r,int length){
     byte[] a=new byte[length];int size=r.ReadInt32();
     using(var z=new DeflateStream(new MemoryStream(r.ReadBytes(size)),CompressionMode.Decompress)){
       int offset=0;while(offset<a.Length){int n=z.Read(a,offset,a.Length-offset);if(n<=0)throw new InvalidDataException("Costume stream");offset+=n;}
     }
     return a;
   }
   static Clothes(){
     for(int j=0;j<arcs.Length;j++)arcs[j]=Math.Asin((j-1000)/1000.0);
     using(var r=new BinaryReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("cloth.bin"))){
       for(int i=0;i<14;i++)tex[i]=Read(r,792*270*4);
       for(int i=0;i<57;i++)part[i]=Read(r,192*208*4);
       int n=r.ReadInt32();
       for(int i=0;i<n;i++){
         string key=Encoding.ASCII.GetString(r.ReadBytes(r.ReadInt32()));
         var poses=new Fit[r.ReadInt32()];motion.Add(key,poses);
         for(int m=0;m<poses.Length;m++){
           poses[m]=new Fit{x=r.ReadSingle(),y=r.ReadSingle(),w=r.ReadSingle(),yaw=r.ReadSingle(),slope=r.ReadSingle(),lean=r.ReadSingle(),hands=Read(r,19200)};
         }
       }
     }
   }
   static Fit Find(string k,int frame){
     Fit[] poses;
     if(!motion.TryGetValue(k,out poses))return plain;
     if(k=="walk"&&frame>=42)frame=frame>=95?0:frame>=84?(95-frame)*14/11:28+(frame-28)%13;
     if(k=="juggle"&&(frame<16||frame>33))return plain;
     if(k=="jump"&&frame>=16)return plain;
     return frame>=poses.Length?plain:poses[Math.Max(0,frame)];
   }
   static double Unit(double a){return a<0?0:a>1?1:a;}
   static byte Byte(double a){return a<0?(byte)0:a>255?(byte)255:(byte)(a+.5);}
   static void Over(byte[] p,int j,byte[] t,int m,double strength,double light){
     if(m<0||m+3>=t.Length)return;
     double u=t[m+3]*strength/255;
     if(u<.006)return;
     double a=p[j+3]/255.0,full=u+(1-u)*a;
     double w=u/full;
     for(int b=0;b<3;b++)p[j+b]=Byte(p[j+b]*(1-w)+t[m+2-b]*light*w);
     p[j+3]=Byte(full*255);
   }
   static void Tint(byte[] p,int j,double r,double g,double b,double q){
     if(q<=0)return;
     p[j+2]=Byte(p[j+2]*(1-q)+r*q);p[j+1]=Byte(p[j+1]*(1-q)+g*q);p[j]=Byte(p[j]*(1-q)+b*q);
   }
   static double Hand(Fit f,int x,int y){
      return f.hands==null||y<94||y>193?0:f.hands[(y-94)*192+x]/255.0;
   }
   static bool Pants(byte[] p,int j){return p[j+3]>50&&p[j+2]>96&&p[j+1]<p[j+2]*.632&&p[j+2]-p[j+1]>39;}
   // Compositing is performed only when a frame enters the cache.
   public static void Dress(byte[] p,string k,int frame,int suit,bool bag,bool mirror){
     if(suit==6){Sleepwear(p,k,frame);return;}
     if(suit==6){Sleepwear(p,k,frame);return;}
     if((suit==0&&!bag)||original.Contains(k))return;
     Fit f=Find(k,frame);
     bool pj=suit==6,box=suit==7,back=k=="spin"&&frame<=13;
     bool busy=props.Contains(k)&&frame>9&&frame<=92;
     bool foldedArms=folded.Contains(k)&&frame>12&&frame<=79;
     bool cone=food.Contains(k)&&frame>10&&frame<80;
     bool seated=(k=="slump"||k=="snooze"||k=="desk"||k=="read"||k=="paper"||k=="brush")&&frame>15&&frame<88;
     double cx=f.x,cy=f.y,rad=f.w;
     if(f==plain){
       int topCount=0,topSum=0;
       for(int x=63;x<=126;x+=4){
         int j=(168*192+x)*4;if(!Pants(p,j))continue;
         int t=168;while(t>145&&Pants(p,(t*192+x)*4))t--;
         if(t>145){topCount++;topSum+=t;}
       }
       if(topCount>=5)cy=Math.Max(150,Math.Min(166,topSum/(double)topCount+2));
       if(k=="slump"&&seated)cy=166;
     }
     // Track the top tangerine to anchor the soft cap, separately from the belt.
     int orangeTop=210,mean=0,count=0;
     if(pj||box){
       for(int y=6;y<78&&y<orangeTop+15;y++){
          for(int x=52;x<143;x++){
            int j=4*(y*192+x);
            if(p[j+3]<200||p[j+2]<213||p[j+1]<85||p[j+1]>179||p[j]>100)continue;
            if(y<orangeTop)orangeTop=y;
            mean+=x;count++;
          }
       }
       if(count<20){orangeTop=35;mean=95;count=1;}
     }
     if(box){
       if(props.Contains(k)||k=="tangerine"||k=="plane"||k=="offer")return;
       int yaw=Math.Max(0,Math.Min(54,18+(int)Math.Round(f.yaw*36/Math.PI)));
       byte[] dino=part[2+yaw];
       int center=(int)Math.Round(cx),belt=(int)Math.Round(cy),shift=(int)(.29*(mean/(double)count-cx));
       int crown=Math.Max(-8,Math.Min(17,orangeTop-36));
       for(int y=3;y<198;y++){
         double pct=Unit((125-y)/54.0);
         int adj=(int)Math.Round(shift*pct),drop=(int)Math.Round(pct*crown);
         int row=y-(int)Math.Round((belt-156)*(1-pct))-drop;
         if(row<0||row>=208)continue;
         for(int x=Math.Max(0,center-79);x<Math.Min(center+79,192);x++){
           int dx=x-center-adj,j=(y*192+x)*4,m=(row*192+dx+95)*4;
           double hands=Hand(f,x,y);
           bool skin=p[j+3]>120&&p[j+2]>147&&p[j+1]>p[j+2]*.595;
           if(y>=111&&y<177&&skin&&(hands>.42||Math.Abs(dx)>35&&Math.Abs(Math.Cos(f.yaw))>.72||foldedArms&&Math.Abs(dx)<35&&y<155))continue;
           if(k=="juggle"&&y>90&&y<176&&(p[j+1]>p[j+2]+12||y>125&&Math.Abs(dx)<34))continue;
           if(cone&&dx<5&&dx>-57&&y>102&&y<173&&p[j+3]>125){
             bool handArea=skin&&dx< -15&&y<158;
             bool topping=p[j+2]>183&&(p[j]>97||p[j+1]<80);
             if(handArea||topping||Math.Abs(dx+24-(145-y)*.23)<11&&y<162)continue;
           }
           if(y>61+drop&&y<124&&Math.Abs(dx)<51&&p[j+3]<64){p[j]=40;p[j+1]=84;p[j+2]=106;p[j+3]=255;}
           Over(p,j,dino,m,1,1);
         }
       }
       return;
     }
     double theta=f.yaw+(mirror?.44:-.44),cs=Math.Cos(theta),sn=Math.Sin(theta);
     double bagX=cx+sn*(rad+2),bagY=cy+7+f.slope*rad*sn-sn*sn*3;
     if(k=="walk")bagY+=Math.Sin(frame*.92)*1.18;
     if(cone||busy||seated)bag=false;
     byte[] cloth=tex[suit*2+(bag?1:0)];
     bool upper=(suit==5||pj||bag)&&!busy;
     int minY=upper?107:140;
     for(int x=24;x<=169;x++){
       double jaw=back?115:121;
       if(upper&&!back){
         for(int y=(int)Math.Min(154,cy-8);y>120;y--){
           int j=(y*192+x)*4;
           if(p[j+3]>118&&p[j+2]>189&&p[j+1]<p[j+2]*.635&&p[j]<p[j+2]*.27){jaw=y+1;break;}
         }
         if(k=="doze")jaw=Math.Max(jaw,cy-23+11*Unit((cy-155)/12)-.0105*(x-cx)*(x-cx));
         if(k=="spin"&&frame<=18&&x<cx-4)jaw=114;
       }
       double rel=x-cx,ax=Math.Abs(rel);
       // Sample the original leg above each pixel before re-colouring it.
       for(int y=194;y>=minY;y--){
         int j=(y*192+x)*4;double a=p[j+3]/255.0;
         if(a<.03&&(!bag||Math.Abs(x-bagX)>19||Math.Abs(y-bagY)>20))continue;
         double r=p[j+2],g=p[j+1],b=p[j];
         double dy=cy-y,dx=rel-f.lean*Unit(dy/30),rho=rad-.0072*Math.Max(0,dy)*Math.Max(0,dy);
         double u=dx/rho,ty=-dy-f.slope*dx+(back?.3:3.25)*u*u;
         double area=ty< -9?0:Unit((r*.659-g-1)/17)*Unit((r-90)/42)*Unit((r-g-24)/30);
         if(y>175&&area>.04&&g<=r&&r>120&&p[j-768*3+1]>p[j-768*3+2]*.695)area*=.1;
         double hand=Hand(f,x,y);
         if(foldedArms&&y<cy-3&&ax<35)hand=1;
         if(cone&&rel< -7&&Math.Abs(rel)<53&&y<cy+1)hand=1;
         if(k=="juggle"&&y>114&&ax<36&&(g>r+8||ty<0))hand=1;
         if(k=="slump"&&seated&&ty>5&&ax>15&&g>r*.60)hand=1;
         if(a>.10&&area<.06&&(g>r+8||b>r*.64||r<115))hand=1;
         double visible=(1-hand)*Unit(y-jaw+1);
         if(pj&&a>.12&&y>=170&&ty>=13&&g>r*.63&&r>136&&b<r*.58&&!busy){
            double wht=Unit((y-180+Math.Cos(dx*.44)*1.4)*.67),shade=Math.Min(1.03,(r+g)/409);
            Tint(p,j,252*shade,(165+82*wht)*shade,(186+62*wht)*shade,Unit((g-r*.62)/16));continue;
         }
         if(pj&&!busy&&a>.45&&ax>34&&y>120&&y<cy-4&&g>r*.64&&b<r*.58&&r>164&&hand<.45&&y>jaw){
            double end=Math.Sqrt((ax-37)*(ax-37)+(y-130)*(y-130)),wht=Unit(end-13),lit=Unit((.42*r+.58*g)/208);
            Tint(p,j,248*lit,(171+75*wht)*lit,(194+55*wht)*lit,Unit((20-end)*.7)*Unit((ax-34)*.6));
         }
         if(visible<=.02)continue;
         if(area>.025||upper&&y>jaw&&Math.Abs(u)<1.03){
            double angle=arcs[Math.Min(2000,Math.Max(0,(int)(u*1000)+1000))]-f.yaw;
            if(angle< -Math.PI)angle+=Math.PI*2;
            if(angle>Math.PI)angle-=Math.PI*2;
            double arc=40*(mirror?-angle:angle);
            int tx=Math.Max(0,Math.Min(791,(int)((arc+132)*3+.5))),v=(int)((ty+58)*3+.5);
            if(area>.25&&v<174)v=174;
            int index=(Math.Max(0,Math.Min(269,v))*792+tx)*4;
            bool tape=bag&&ty<9&&tex[1][index+3]>126;
            double amt=area,light=Math.Max(.42,Math.Min(1.20,(.57*r+.43*g-55)/118));
            if(upper&&(tape||(pj||suit==5)&&ty<1)){
               if(ty<=0||tape){
                 amt=Math.Max(area,Unit((1.02-Math.Abs(u))*28));
                 light=(1-.19*u*u-.044*u)*(.81+.19*Unit((g-90)/92));
               }
               if(pj&&!tape&&y<cy-4&&y<jaw+5.5+1.2*Math.Cos(arc*.66)){
                 Tint(p,j,254*light,248*light,251*light,amt*visible*a);continue;
               }
            }
            if(busy&&(y<cy-3||g>r||b>r*.55))amt=0;
            Over(p,j,cloth,index,amt*visible*a,light);
         }
         if(bag&&cs>-.09&&Math.Abs(x-bagX)<20&&Math.Abs(y-bagY)<21){
            double stretch=(.31+.69*Math.Max(.04,cs))*Math.Max(.1,Unit((cs+.15)/.53));
            int px=(int)(80+(x-bagX)*4/stretch),py=(int)(80+(y-bagY)*4);
            if(px>=0&&px<160&&py>=0&&py<160)Over(p,j,part[1],(py*192+px)*4,visible*Unit((cs+.15)*3),1);
         }
       }
     }
     if(pj){
       double hx=mean/(double)count,rot=Math.Max(-.20,Math.Min(.20,(hx-cx)/70));
       double cos=Math.Cos(rot),sin=Math.Sin(rot);
       for(int y=1;y<Math.Min(102,orangeTop+56);y++)for(int x=9;x<183;x++){
         double a=x-hx,b=y-(orangeTop+18);
         int mx=(int)(96+a*cos+b*sin),my=(int)(53+b*cos-a*sin);
         if(mx>=0&&mx<192&&my>=0&&my<86)Over(p,(y*192+x)*4,part[0],(my*192+mx)*4,1,1);
       }
       if(back)for(int y=142;y<188;y++)for(int x=(int)cx-20;x<cx+20;x++){
         int m=(int)(y-cy+156)*192+(int)(x-cx+95);
         Over(p,(y*192+x)*4,part[0],m*4,1,1);
       }
     }
   }
 }
}
