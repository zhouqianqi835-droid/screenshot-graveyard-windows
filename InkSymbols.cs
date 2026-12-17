using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Ink;

// Compare the actual pen paths before rasterizing the pad for equation OCR.
// Every example uses its own coordinate system. Keep the aspect ratio so
// that a tall integral and a round S remain distinguishable.
static class InkSymbols {
    internal class Match {
        internal string Tex;
        internal double Error;
    }
    class Example {
        internal string Tex;
        internal Point[][] Paths;
    }
    const int Samples=32;
    static readonly List<Example> examples=new List<Example>();
    static void Add(string tex,params int[][] paths){
        var points=paths.Select(p=>Enumerable.Range(0,p.Length/2)
            .Select(i=>new Point(p[i*2],p[i*2+1])).ToArray()).ToArray();
        examples.Add(new Example{Tex=tex,Paths=Normalize(points)});
    }
    static InkSymbols(){
        var integral=new[]{40,7,36,1,30,0,25,5,22,18,19,55,15,87,11,97,6,100,0,94};
        Add(@"\int",integral);
        Add(@"\int",new[]{24,4,19,0,14,4,12,24,12,80,9,96,5,100,0,96});
        Add(@"\int",new[]{64,6,58,0,49,3,42,16,21,83,14,97,7,100,0,95});
        Add(@"\int",new[]{45,5,34,0,24,6,20,21,24,75,20,92,12,100,0,96});
        Add(@"\int",new[]{49,2,38,0,27,4,21,16,20,39,23,65,21,87,13,99,0,98});
        Add("S",new[]{59,9,44,0,19,1,3,14,2,29,14,41,48,55,60,70,57,86,42,99,20,100,0,89});
        Add("S",new[]{45,8,24,0,5,9,2,26,12,39,38,57,43,75,35,93,16,100,0,91});
        Add("s",new[]{70,9,46,0,16,7,5,25,17,40,57,56,68,73,56,93,30,100,0,90});
        Add(@"\sum",new[]{85,0,0,0,51,50,0,100,87,100});
        Add(@"\sum",new[]{77,12,73,0,0,1,42,55,1,99,77,98,82,87});
        Add(@"\sqrt",new[]{0,46,14,44,32,98,58,1,140,0});
        Add(@"\sqrt",new[]{0,43,20,100,53,0,88,0});
        Add(@"\sqrt",new[]{0,48,11,42,23,100,59,0});
        Add(@"\infty",new[]{50,25,29,4,12,1,1,13,1,35,12,49,28,45,50,25,72,5,89,1,99,15,98,35,87,49,72,45,50,25});
        Add(@"\infty",new[]{0,24,5,7,18,0,32,6,70,42,85,47,98,37,100,22,93,6,79,0,63,11,29,42,15,48,4,42,0,24});
        Add(@"\partial",new[]{10,6,26,0,45,6,57,24,56,53,47,82,30,99,10,98,0,84,5,64,22,51,42,50,54,64});
        Add(@"\Delta",new[]{48,0,0,86,96,86,48,0});
        Add(@"\nabla",new[]{0,0,50,90,100,0,0,0});
        Add(@"\alpha",new[]{83,0,56,50,37,69,12,69,0,46,11,16,34,6,53,18,63,55,81,67});
        Add("<",new[]{70,0,0,50,70,100});
        Add(">",new[]{0,0,70,50,0,100});
        Add("1",new[]{0,24,24,0,24,100});
        Add("l",new[]{0,0,0,100});
        Add("/",new[]{55,0,0,100});
        Add("-",new[]{0,0,100,0});
        Add("=",new[]{0,0,100,0},new[]{0,38,100,38});
        Add("+",new[]{0,50,100,50},new[]{50,0,50,100});
        Add(@"\pm",new[]{0,39,86,39},new[]{43,0,43,75},new[]{0,98,86,98});
        Add(@"\neq",new[]{0,30,100,30},new[]{0,70,100,70},new[]{81,0,19,100});
        Add("x",new[]{0,0,87,100},new[]{87,0,0,100});
        Add(@"\leq",new[]{70,0,0,36,70,73},new[]{0,97,70,97});
        Add(@"\geq",new[]{0,0,70,36,0,73},new[]{0,97,70,97});
        Add(@"\pi",new[]{0,0,100,0},new[]{30,0,25,58,16,80},new[]{70,0,69,65,75,78,91,74});
        Add(@"\prod",new[]{0,0,100,0},new[]{15,0,15,100},new[]{85,0,85,100});
        Add(@"\theta",new[]{30,0,9,13,0,55,6,88,21,100,39,94,54,65,55,26,44,2,30,0},new[]{0,50,55,50});
        Add("f",integral,new[]{3,43,39,43});
        Add(@"\oint",integral,new[]{20,33,6,37,1,51,6,65,20,69,34,65,39,51,34,37,20,33});
        Add(@"\iint",integral,integral.Select((n,i)=>i%2==0?n+32:n).ToArray());
    }
    // Sample at equal distances along each stroke, independent of pen speed.
    static Point[][] Normalize(Point[][] paths){
        var bounds=Rect.Empty;
        foreach(var path in paths)foreach(var point in path)bounds.Union(point);
        double size=Math.Max(bounds.Width,bounds.Height);
        if(size<3)return null;
        var center=new Point(bounds.X+bounds.Width/2,bounds.Y+bounds.Height/2);
        var result=new Point[paths.Length][];
        for(int i=0;i<paths.Length;i++){
            var path=paths[i];
            var lengths=new double[path.Length];
            for(int j=1;j<path.Length;j++)lengths[j]=lengths[j-1]+(path[j]-path[j-1]).Length;
            if(lengths.Last()<size*.06)return null;
            var samples=result[i]=new Point[Samples];
            int end=1;
            for(int j=0;j<Samples;j++){
                double d=lengths.Last()*j/(Samples-1);
                while(end<path.Length-1&&lengths[end]<d)end++;
                double t=(d-lengths[end-1])/Math.Max(.000001,lengths[end]-lengths[end-1]);
                var p=path[end-1]+(path[end]-path[end-1])*t;
                samples[j]=new Point((p.X-center.X)/size,(p.Y-center.Y)/size);
            }
        }
        return result;
    }
    // At most three strokes. Try both pen directions and every stroke order.
    static double Distance(Point[][] input,Point[][] example,int index,int used){
        if(index==input.Length)return 0;
        double best=Double.PositiveInfinity;
        for(int i=0;i<example.Length;i++){
            if((used&(1<<i))!=0)continue;
            double forward=0,backward=0;
            for(int j=0;j<Samples;j++){
                forward+=(input[index][j]-example[i][j]).Length;
                backward+=(input[index][j]-example[i][Samples-1-j]).Length;
            }
            best=Math.Min(best,Math.Min(forward,backward)/Samples+Distance(input,example,index+1,used|(1<<i)));
        }
        return best;
    }
    internal static Match[] Rank(StrokeCollection ink){
        if(ink.Count<1||ink.Count>3)return new Match[0];
        var input=Normalize(ink.Select(s=>s.StylusPoints.Select(p=>new Point(p.X,p.Y)).ToArray()).ToArray());
        if(input==null)return new Match[0];
        return examples.Where(e=>e.Paths.Length==input.Length)
            .Select(e=>new Match{Tex=e.Tex,Error=Distance(input,e.Paths,0,0)/input.Length})
            .OrderBy(m=>m.Error).GroupBy(m=>m.Tex).Select(g=>g.First()).ToArray();
    }
}
