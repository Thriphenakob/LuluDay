using System;
using System.Reflection;
using System.IO;
using System.IO.Compression;

namespace LuluLife {
 public static partial class Clothes {
   static readonly Lazy<byte[]> cap=new Lazy<byte[]>(LoadCap);
   static byte[] LoadCap(){
     using(var z=new DeflateStream(Assembly.GetExecutingAssembly().GetManifestResourceStream("cap.bin"),CompressionMode.Decompress)){
       var a=new byte[520*300*4];
       int i=0;while(i<a.Length){int n=z.Read(a,i,a.Length-i);if(n<1)throw new InvalidDataException();i+=n;}return a;
     }
   }
   static double Limit(double x,double lo,double hi){return Math.Min(hi,Math.Max(lo,x));}
   static void PutCap(byte[]p,double tx,double ty,double angle,double scale){
     var fabric=cap.Value;double cos=Math.Cos(angle)/scale,sin=Math.Sin(angle)/scale;
     for(int y=Math.Max(0,(int)(ty-64));y<Math.Min(208,ty+58);y++)
      for(int x=Math.Max(0,(int)(tx-65));x<Math.Min(192,tx+65);x++){
        double dx=x-tx,dy=y-ty;
        int u=(int)(260-4*(dx*cos+dy*sin)),v=(int)(220+4*(dy*cos-dx*sin));
        if(u<1||u>=518||v<1||v>=298)continue;
        int m=(v*520+u)*4,j=(y*192+x)*4;
        if(fabric[m+3]<5)continue;
        Over(p,j,fabric,m,1,1);
      }
   }
   static void Sleepwear(byte[]p,string k,int frame){
      if(k=="pine"||k=="peek"||k=="soak"||k=="flop"||k=="tangerine")return;
      Fit fit=Find(k,frame);bool profile=k=="walk"&&frame>9&&frame<92;
      bool back=k=="spin"&&frame<=14;
      bool side=k=="pillow"&&frame>=16&&frame<=113;
      bool front=k=="sleep"&&frame>=15&&frame<=91;
      bool sitting=k=="snooze"||k=="slump"||k=="desk"||k=="read"||k=="brush"||k=="paper"||k=="melon"||k=="blocks";
      bool seat=sitting&&frame>13&&frame<87;
      bool prop=props.Contains(k)&&frame>=10&&frame<=91;
      bool held=folded.Contains(k)&&frame>=13&&frame<=82;
      bool meal=food.Contains(k)&&frame>10&&frame<=82;
      double cx=fit.x,cy=fit.y;
      int orange=0,n=0;int sum=0;
      for(int y=6;y<136&&(orange==0||y<orange+15);y++){
        int hits=0,local=0;
        for(int x=30;x<169;x++){
           int j=4*(192*y+x);
           if(p[j+3]>150&&p[j+2]>213&&p[j+1]>=72&&p[j+1]<167&&p[j]<94&&p[j+2]-p[j+1]>68){hits++;local+=x;}
        }
        if(orange==0&&hits>=6)orange=y;
        if(orange>0){n+=hits;sum+=local;}
      }
      if(n<45){orange=36;sum=95;n=1;}
      double crown=sum/(double)n;
      double hx=0;int lines=0;
      for(int y=orange+32;y<Math.Min(orange+62,184);y+=3){
        int a=190,b=0;
        for(int x=13;x<180;x++){
          int j=4*(192*y+x);if(p[j+3]>152&&p[j+2]>185&&p[j+1]>72&&p[j]<144){a=Math.Min(a,x);b=x;}
        }
        if(b-a>66&&b-a<127){hx+=(a+b)*.5;lines++;}
      }
      hx=lines>0?hx/lines:cx;
      double pitch=Limit((crown-hx)/67,-.26,.26);
      if(profile)pitch=-.025;
      double dc=side?Unit((orange-49)/34):0;
      double faceX=hx,capX=crown*.63+hx*.37;
      double scale=profile?.91:1;
      if(side){pitch=Limit((crown-hx)*.015,.1,.58)*dc;capX=crown-13*dc;scale=1-.045*dc;}
      if(k=="spin"&&frame>=14&&frame<=21){pitch=.18;capX=.73*crown+.27*hx;}
      if(k=="walk"&&profile)capX=crown-4;
      if(k=="spin"&&frame>=22&&frame<=45)pitch=-.18;
      if(k=="sleep"&&front)pitch*=.5;
      double capY=orange+19.5;
      if(k=="snooze"&&seat)capY+=2.1;
      if(k=="doze"&&frame>=43&&frame<=70)capY+=1.75;
      if(k=="excited"||k=="clock"||k=="think"||k=="startle"||k=="light")capX=Limit(capX,cx-18,cx+18);
      if(k=="jump"&&frame>=16&&frame<=33)cy=153;
      if(seat)cy=Math.Max(163,cy);
      if(k=="snooze"&&seat)cy=176;
      // The muzzle stays above the scalloped collar even as the whole head tips forward.
      double bottom=orange+96.1;
      if(k=="doze")bottom=Math.Min(155,bottom+2);
      if(seat)bottom=Math.Min(179,orange+96);
      if(back)bottom=116;
      if(k=="sleep")bottom=Math.Min(188,bottom);
      if(side)bottom=Math.Min(188,orange+100);
      if(k=="pillow"&&dc>.25)capY+=4*dc;
      if(k=="spin"&&frame>=15&&frame<=21)bottom=142;
      if(k=="jump")bottom=Math.Min(bottom,149);
      if(!side&&!front&&!seat)bottom=Limit(bottom,cy-36,cy-7);
      if(k=="pillow"&&side&&dc>.15)faceX=Limit(hx+3*dc,94,123);
      double frontness=Math.Max(0,Math.Cos(fit.yaw));
      int firstY=side||front?106:Math.Max(90,(int)(bottom-38));
      for(int x=10;x<=182;x++){
        double u=x-faceX,dx=x-cx,ax=Math.Abs(dx);
        double jaw=bottom-34+34*Math.Sqrt(Unit(1-u*u/(50*50)))+u*pitch*.62;
        if(back)jaw=116-2.5*Math.Cos(dx*.115);
        if(side)jaw=Math.Max(126,Math.Min(186,jaw));
        if(front)jaw=Math.Max(126,jaw);
        if(profile)jaw=Math.Max(116,jaw);
        if(!side&&!back&&!front&&!profile){
           int found=0;
           for(int y=Math.Min(183,(int)(bottom+5));y>=Math.Max(99,(int)(bottom-22));y--){
              int j=4*(y*192+x);
              if(p[j+3]>180&&p[j+2]>202&&p[j+1]<p[j+2]*.634&&p[j]<64){found=y;break;}
           }
           if(found>0&&ax<38&&found<cy-3)jaw=Limit(found+1,jaw-2.5,jaw+5);
        }
        if(k=="spin"&&frame>=14&&frame<=20&&u< -32)jaw=Math.Min(jaw,122);
        double neck=jaw+5.9+1.22*Math.Cos(u*.57);
        for(int y=firstY;y<=200;y++){
           int j=(y*192+x)*4;double a=p[j+3]/255.0;
           if(a<.03)continue;
           double r=p[j+2],g=p[j+1],b=p[j];
           if(g>=r||b>r*.62||r<91||g<42)continue;
           if(prop&&(g>r*.9||b>r*.48||y<176&&ax<32&&g>r*.61))continue;
           if(meal&&dx<1&&dx> -54&&y>100&&y<171){
             if(g>r*.62&&y<153&&dx< -16||g<96&&y<141||Math.Abs(dx+22-(145-y)*.38)<(158-y)*.37+2&&y<158&&b>44)continue;
           }
           if(k=="juggle"&&ax<34&&y<167&&frame>10&&frame<83&&g>r*.61)continue;
           if(k=="ball"&&ax<32&&frame>13&&frame<74&&y<160)continue;
           double shade=Limit(.80+.00145*(g-100)+.001*(r-168),.59,1.04);
           double amount=Unit((y-jaw+.25)/1.6);
           bool sleeve=false;
           double white=0,edge=0;
           if(side&&dc>.35){
             double left=faceX-46*Math.Sqrt(Unit(1-Math.Pow((y-(bottom-40))/45,2)));
             if(y>=bottom-2)left=faceX-18;
             if(y<119||x>faceX-18)continue;
             double armEdge=faceX-56+.018*Math.Pow(Math.Max(0,y-156),2);
             double border=faceX-45.5*Math.Sqrt(Unit(1-Math.Pow((y-(bottom-42))/43,2)));
             double cuffEdge=y-174+(x-faceX+40)*.72;
             if(x>armEdge&&y>155&&cuffEdge>1)continue;
             amount=Unit((border-x+.4)/1.6);
             if(x>armEdge&&y>148)white=Unit((cuffEdge+5)*.72)*Unit((x-armEdge)*.55);
             if(x<faceX-77&&g>r*.64&&y>166)white=Unit((y-170)*.28)*Unit((faceX-77-x)/9);
             if(y<161)white=Math.Max(white,Unit((x-border+5)*.55)*Unit((162-y)/6));
             if(y>155&&x>faceX-51&&r>191&&g<115)continue;
             shade=Limit(.84+.15*Math.Cos((x-faceX+54)*.055)-.14*Unit((y-173)/17),.61,1);
           }else if(front&&orange>=63){
             double right=faceX-49*Math.Sqrt(Unit(1-Math.Pow((y-(bottom-37))/40,2)));
             double border=faceX-55+.025*Math.Pow(Math.Max(0,y-169),2);
             if(x>right+1||y>193||Math.Abs(x-faceX)<29&&y<bottom-6)continue;
             double edge0=y-175+(x-faceX+48)*.64;
             if(x>=border-3&&y>174&&edge0>1)continue;
             amount=Unit((right-x+1)/2);
             if(x>=border-8)white=Unit((edge0+5)*.64)*Unit((x-border+8)*.16)*Unit((1.5-edge0)*.76);
             if(x<faceX-65&&y>=181&&g>r*.62)white=Unit((y-182)*.32);
           }else{
             double hand=Hand(fit,x,y);
             bool raised=(k=="arms"&&frame>=14&&frame<78||k=="lift"&&frame>=15&&frame<75||k=="pause"||k=="stretch");
             if(held&&ax<33&&y<cy-2&&g>r*.617)continue;
             if(fit==plain&&ax<48&&y<128&&g<r*.64)continue;
             if(ax<47&&y<132&&g<r*.636&&r>180)continue;
             if(k=="grump"&&frame>=16&&frame<=81&&hand>.1)continue;
             if((k=="snooze"||k=="slump")&&seat&&y<180&&ax<33&&g>r*.62)continue;
             if(raised&&ax>38&&g>r*.64&&y<cy-4){
               sleeve=true;edge=ax-52+.015*Math.Pow(y-129,2);amount=Math.Max(amount,Unit((ax-40)/2));
             }else if((profile||k=="spin"&&frame<=22)&&hand>.46&&y<cy+12&&g>r*.59){
               sleeve=true;edge=profile?Math.Sqrt((dx-7)*(dx-7)+(y-130)*(y-130))-13:y-cy+12;
             }else if(ax>34&&g>r*.636&&y<cy+8&&!seat&&!front&&!side&&k!="spin"){
               if(y<118)continue;
               sleeve=true;
               edge=Math.Sqrt(Math.Pow(ax-36,2)+Math.Pow(y-130,2))-16;
               if(held)edge=35-ax;
             }else if(hand>.6&&g>r*.623&&y<cy+6&&!profile)continue;
             if(sleeve){
               if(edge>4.7)continue;
               white=Unit((edge+1.2)*.85);
               amount*=Unit(5.0-edge);
             }else{
               if(y<jaw-.5||ax>47&&y<cy-9)continue;
               double yy=y-cy-dx*fit.slope;
               double center=cx+Math.Sin(fit.yaw)*40;
               double belly=Math.Pow(Math.Abs((x-center)/(26.5*Math.Max(.18,frontness))),2.55)+Math.Pow(Math.Abs((yy-1)/14.4),2.65);
               white=frontness>.19?Unit((1.08-belly)*6):0;
               if(y<neck+1&&yy< -5&&(!seat||ax<=33))white=Math.Max(white,Unit(neck-y));
               if(yy>10&&g>r*.628&&!seat)white=Math.Max(white,Unit((y-180.1+Math.Cos(dx*.46)*1.45)*.8));
               if(yy>8&&seat&&ax>14&&g>r*.63)white=Math.Max(white,Unit((y-174)/3));
               if(back&&ax<1.7&&yy<1){Tint(p,j,190,143,174,amount);continue;}
               shade=Limit(.995-.18*dx*dx/(48*48)-.125*Unit((yy-11)/20)+.0014*(r-210)+.014*Math.Cos(dx*.125),.54,1.06);
             }
           }
           if(amount<=0)continue;
           if(side||front)shade=Limit(shade+.07,.64,1.02);
           if(!sleeve)shade*=.84+.16*Unit((y-jaw)/10);
           if(y>171&&g>r*.629&&white>.1)shade=Math.Max(shade,.86+.105*Unit((g-130)/50));
           if(sleeve)shade=Limit((r*.47+g*.53)/221,.66,1.025);
           if(white>.4)shade=Math.Max(shade,.84+.147*Unit((g-97)/91));
           double fur=(((x*421+y*7123+x*y*43)%17)-8)*.32;
           Tint(p,j,252*shade+fur,(173+76*white)*shade+fur,(191+60*white)*shade+fur,amount);
        }
      }
      if(back||side&&dc>.75){
         int tx=back?(int)(cx-44*Math.Sin(fit.yaw)):(int)(faceX-65);
         int ty=back?(int)cy+12:130;
         for(int y=-16;y<16;y++)for(int x=-16;x<16;x++){
            int a=tx+x,b=ty+y;if(a<0||a>=192||b<0||b>=208)continue;
            Over(p,(b*192+a)*4,part[0],((y+166)*192+x+95)*4,1,1);
         }
      }
      PutCap(p,capX,capY,pitch,scale);
   }
 }
}
