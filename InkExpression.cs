using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Ink;

// A fast reading for separated, single-line handwriting. Keep the pieces
// editable and leave stacked layouts to the full equation model.
static class InkExpression {
    internal class Part {
        internal string Tex;
        internal char Script;
        internal Rect Bounds;
        internal InkSymbols.Match[] Candidates;
    }
    internal static string Join(string left,string right){
        if(String.IsNullOrEmpty(right))return left;
        if(String.IsNullOrEmpty(left))return right;
        return left+(Regex.IsMatch(left,@"\\[A-Za-z]+$")&&Char.IsLetter(right[0])?" ":"")+right;
    }
    internal static string Format(List<Part> parts){
        string result="";
        for(int i=0;i<parts.Count;i++){
            var p=parts[i];
            string value=p.Tex;
            if(p.Script!=0){
                while(i+1<parts.Count&&parts[i+1].Script==p.Script)value=Join(value,parts[++i].Tex);
                value=p.Script+"{"+value+"}";
            }
            result=Join(result,value);
        }
        return Functions(result);
    }
    internal static string Functions(string value){
        return Regex.Replace(value,@"(?<![a-zA-Z\\])(arcsin|arccos|arctan|sinh|cosh|tanh|sin|cos|tan|log|ln|lim|exp|max|min)(?![a-zA-Z])",
            m=>"\\"+m.Value);
    }
    static bool Near(Part part,string tex,double margin){
        return part.Candidates.Any(m=>m.Tex==tex&&m.Error<=part.Candidates[0].Error+margin);
    }
    static void Context(List<Part> parts){
        for(int i=0;i<parts.Count;i++){
            var p=parts[i];
            string prev=i==0?"":parts[i-1].Tex;
            string next=i+1==parts.Count?"":parts[i+1].Tex;
            bool digitBefore=Regex.IsMatch(prev,@"^\d$"),digitAfter=Regex.IsMatch(next,@"^\d$");
            if(new[]{"x","X",@"\times",@"\chi"}.Contains(p.Tex))
                p.Tex=digitBefore&&digitAfter&&Near(p,@"\times",.03)?@"\times":"x";
            if(p.Tex=="l"&&Near(p,"1",.018))p.Tex="1";
            if((p.Tex=="O"||p.Tex=="o")&&Near(p,"0",.04)&&(p.Script!=0||digitBefore||prev=="="))p.Tex="0";
            if(p.Tex=="Z"&&p.Script!=0&&Near(p,"2",.05))p.Tex="2";
            if(p.Tex=="S"&&next=="i"&&Near(p,"s",.055))p.Tex="s";
            if(p.Tex=="C"&&Near(p,"c",.03)&&i>0&&p.Bounds.Height<parts[i-1].Bounds.Height*1.2)p.Tex="c";
            if(p.Tex==@"\Pi"&&Near(p,@"\pi",.03))p.Tex=@"\pi";
            if((p.Tex==@"\cap"||p.Tex==@"\eta")&&Near(p,"n",.025))p.Tex="n";
        }
    }
    static bool CanHaveScript(string tex){
        return Regex.IsMatch(tex,@"^[a-zA-Z0-9)\]]$|^\\(alpha|beta|gamma|delta|pi|theta|sigma|lambda|mu|phi|omega|int|sum|prod)$");
    }
    internal static List<Part> Read(StrokeCollection strokes){
        if(strokes.Count<2||strokes.Count>64)return null;
        // Pen width should not join adjacent characters. Use the actual
        // centerlines and group by horizontal overlap regardless of pen order.
        var glyphs=new List<StrokeCollection>();
        var pieces=new List<Part>();
        foreach(var item in strokes.Select(s=>new{Ink=s,Box=s.StylusPoints.Aggregate(Rect.Empty,(r,p)=>{
            r.Union(new Point(p.X,p.Y));return r;
        })}).OrderBy(s=>s.Box.Left).ThenByDescending(s=>s.Box.Width)){
            var last=pieces.LastOrDefault();
            if(last==null||item.Box.Left>last.Bounds.Right+1.5){
                pieces.Add(new Part{Bounds=item.Box});
                glyphs.Add(new StrokeCollection());
            }else last.Bounds.Union(item.Box);
            glyphs.Last().Add(item.Ink);
        }
        if(pieces.Count<2||pieces.Count>24)return null;
        double[] heights=pieces.Select(p=>p.Bounds.Height).Where(h=>h>7).OrderBy(h=>h).ToArray();
        if(heights.Length==0)return null;
        double height=heights[heights.Length/2];
        Part basis=null;
        for(int i=0;i<pieces.Count;i++){
            var p=pieces[i];
            var b=p.Bounds;
            var ranks=InkSymbols.Rank(glyphs[i]);
            if(ranks.Length==0||ranks[0].Error>.115)return null;
            p.Candidates=ranks;
            p.Tex=ranks[0].Tex;
            if(basis!=null&&CanHaveScript(basis.Tex)&&b.Height<.84*basis.Bounds.Height&&
                b.Left-pieces[i-1].Bounds.Right<height*.9){
                double dy=(b.Top+b.Height/2-basis.Bounds.Top)/basis.Bounds.Height;
                if(dy<.10)p.Script='^';
                if(dy>.94)p.Script='_';
            }
            if(p.Script==0)basis=p;
        }
        Context(pieces);
        return pieces;
    }
}
