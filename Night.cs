using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Media.Imaging;

static class Night {
    static Color C(string hex){return ColorTranslator.FromHtml("#"+hex);}
    static Color Mix(Color a,Color b,double t){
        t=Math.Min(1,Math.Max(0,t));
        return Color.FromArgb((int)(a.R+(b.R-a.R)*t),(int)(a.G+(b.G-a.G)*t),(int)(a.B+(b.B-a.B)*t));
    }
    static BitmapSource Source(Bitmap b){
        using(var stream=new MemoryStream()){
            b.Save(stream,ImageFormat.Png);stream.Position=0;
            var frame=BitmapFrame.Create(stream,BitmapCreateOptions.None,BitmapCacheOption.OnLoad);
            frame.Freeze();return frame;
        }
    }
    public static Bitmap Ghost(){
        string[] sprite={
            "       oooooo       ",
            "     oo******oo     ",
            "    o**********o    ",
            "   o***********+o   ",
            "  o*************+o  ",
            "  o*************+o  ",
            " o***************+o ",
            " o****xx****xx***+o ",
            " o****xx****xx***+o ",
            " o****xx****xx***+o ",
            " o**pp********pp*+o ",
            " o**pp***xx***pp*+o ",
            " o***************+o ",
            "o****************+o ",
            "o***************++o ",
            "o***++***++****+++o ",
            "o**+oo**+oo+**+oo+o ",
            "o++o  o+o  o++o  oo ",
            " oo    o    oo      "};
        var b=new Bitmap(20,20);
        for(int y=0;y<sprite.Length;y++)
        for(int x=0;x<sprite[y].Length;x++){
            char c=sprite[y][x];
            if(c!=' ')b.SetPixel(x,y,C(c=='o'?"8471cc":c=='+'?"c9bbff":c=='x'?"211938":c=='p'?"f899c7":"f5f1ff"));
        }
        return b;
    }
    public static BitmapSource Mark(){using(var g=Ghost())return Source(g);}
    public static BitmapSource Scene(){
        const int W=512,H=136;
        var r=new Random(173);
        using(var b=new Bitmap(W,H)){
            Action<int,int,int,int,Color> rect=(x,y,w,h,c)=>{
                for(int j=Math.Max(0,y);j<Math.Min(H,y+h);j++)
                for(int i=Math.Max(0,x);i<Math.Min(W,x+w);i++)b.SetPixel(i,j,c);
            };
            Color top=C("171531"),haze=C("8156c3"),glow=C("ef93c4"),earth=C("141320"),ink=C("100e20");
            for(int y=0;y<H;y++)
            for(int x=0;x<W;x++){
                double d=Math.Sqrt(Math.Pow(x-352,2)+Math.Pow(y-42,2));
                var color=Mix(Mix(top,haze,Math.Pow(y/83.0,1.6)),glow,(y-66)/33.0);
                color=Mix(color,C("efbaff"),0.42*Math.Exp(-d*d/1100));
                if(d<24)color=Mix(color,glow,.13);
                if(d<19)color=Mix(color,C("fff4ce"),.13);
                if(d<15)color=C("ffebcb");
                if(d<14)color=C("fff5d8");
                b.SetPixel(x,y,color);
            }
            for(int i=0;i<182;i++){
                int x=r.Next(W),y=r.Next(0,76);
                var c=Mix(b.GetPixel(x,y),C("fff2fd"),r.NextDouble()*.75+.2);
                rect(x,y,1,1,c);
                if(i%15==0){rect(x-1,y,3,1,c);rect(x,y-2,1,5,c);rect(x,y,1,1,Color.White);}
            }
            for(int n=0;n<19;n++){
                int x=r.Next(-45,W),y=r.Next(32,88),width=r.Next(23,76);
                var c=Mix(b.GetPixel(Math.Max(x,0),y),C("ffa6d4"),.22);
                for(int i=0;i<12;i++){
                    int a=r.Next(width),h=(int)(Math.Sin(a*Math.PI/width)*r.Next(2,9));
                    rect(x+a,y-h,r.Next(6,22),h,c);
                }
                rect(x-5,y,width+22,1,c);rect(x+8,y+3,width/3,1,c);
            }
            Action<int,int,int,Color> pine=(x,y,h,c)=>{
                rect(x,y-h,1,h,c);
                for(int j=3;j<h-2;j++){
                    int w=(int)(j*.18*(1+(j%6)/6.0));
                    rect(x-w,y-h+j,2*w+1,1,c);
                    if(j%5==0)rect(x-w-1,y-h+j+1,2*w+3,1,c);
                }
            };
            for(int k=0;k<3;k++){
                var c=C(new[]{"7754ac","49357f","302457"}[k]);
                double walk=0;
                for(int x=0;x<W;x++){
                    walk=walk*.91+r.NextDouble()*2-1;
                    int y=(int)(87+k*10+5*Math.Cos(.043*x+k*4)+3*Math.Sin(.093*x+k)+walk-12*Math.Abs(x-256)/256.0);
                    rect(x,y,1,H-y,c);
                    if(k>0&&r.Next(4)==0)pine(x,y+1,r.Next(4,9+k*6),c);
                }
            }
            var dark=C("1d183c");
            for(int i=0;i<36;i++){
                int x=r.Next(164);if(i%2==0)x=511-x;
                pine(x,111,r.Next(26,Math.Max(28,104-(int)(Math.Min(x,511-x)*.46))),dark);
            }
            for(int x=0;x<W;x++){
                int y=109+(int)(4*Math.Sin(x*.03));
                if(x<216||x>295){
                    rect(x,y-14,1,2,ink);rect(x,y-7,1,1,ink);
                    if(x%6==0){rect(x,y-17,1,28,ink);rect(x-1,y-16,3,2,ink);}
                    if(x%36==0){rect(x-1,y-21,3,30,ink);rect(x-2,y-20,5,2,ink);}
                }
                int floor=117-(int)(13*Math.Pow(Math.Abs(x-256)/256.0,1.35))+r.Next(-1,2);
                rect(x,floor-1,1,3,C("574177"));rect(x,floor,1,H-floor,ink);
                if(r.Next(3)==0)rect(x,floor-r.Next(2,7),1,7,ink);
            }
            Action<int,int,int,bool> grave=(x,y,w,cross)=>{
                var side=C("8061aa");var face=C("31284f");
                if(cross){
                    rect(x-2,y-w*2-1,5,w*2,side);rect(x-w/2,y-w*2+4,w,5,side);
                    rect(x-2,y-w*2,4,w*2,ink);rect(x-w/2,y-w*2+5,w,4,ink);
                }else{
                    int h=w*3/2;
                    for(int i=0;i<w;i++){
                        int a=(int)(3.6*Math.Pow((i-w*.5)/(w*.5),2));
                        rect(x+i-w/2,y-h+a,1,h-a,i==w-1?side:face);
                        rect(x+i-w/2,y-h+a,1,1,side);
                    }
                    rect(x-1,y-h+5,2,8,dark);rect(x-3,y-h+7,6,2,dark);
                    rect(x-w/4,y-6,w/2,1,dark);rect(x-w/4,y-4,w/2,1,dark);
                }
                rect(x-w/2-2,y-1,w+4,3,ink);
            };
            grave(104,114,21,false);grave(144,117,22,true);grave(190,119,14,false);
            grave(317,118,17,true);grave(366,116,21,false);grave(398,115,13,false);grave(452,111,21,true);
            for(int i=0;i<90;i++){
                int x=r.Next(W),y=r.Next(114,135);
                if(Math.Abs(x-256)<30)continue;
                rect(x,y,1,4,C("372550"));rect(x,y,2,1,C(i%3==0?"ad70ef":"6a448b"));
            }
            for(int i=0;i<8;i++){
                int x=i<4?r.Next(99,181):r.Next(290,337),y=r.Next(27,67);
                rect(x,y,2,2,dark);rect(x-2,y-1,2,1,dark);rect(x+2,y-1,2,1,dark);
            }
            for(int i=0;i<28;i++){
                int x=r.Next(65,445),y=r.Next(77,123);
                rect(x,y,1,1,C("ffe09f"));
            }
            rect(240,121,32,1,C("292042"));rect(244,122,24,1,C("221b38"));
            using(var g=Ghost()){
                for(int y=0;y<20;y++)for(int x=0;x<20;x++){
                    var c=g.GetPixel(x,y);if(c.A>0)rect(236+x*2,61+y*2,2,2,c);
                }
            }
            rect(226,78,5,1,C("fff4be"));rect(228,75,1,7,C("fff4be"));
            rect(281,67,3,1,Color.White);rect(282,65,1,5,Color.White);
            for(int y=120;y<H;y++)for(int x=0;x<W;x++)b.SetPixel(x,y,Mix(b.GetPixel(x,y),earth,(y-120)/15.0));
            return Source(b);
        }
    }
}
