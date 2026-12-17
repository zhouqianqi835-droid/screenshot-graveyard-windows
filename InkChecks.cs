#if INK_TESTS
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Ink;
using System.Windows.Input;

// Simulated pen traces independent of the recognition templates. No user
// screenshots, gallery data, OCR models or network service are required.
static class InkChecks {
    [STAThread] static void Main(){
        try{
            new Application();
            Graveyard.CheckMixedInk();
        }catch(Exception e){
            Console.Error.WriteLine(e.Message);
            Environment.ExitCode=1;
        }
    }
}
partial class Graveyard {
    static readonly Dictionary<char,string> shape=new Dictionary<char,string>{
    {'2',"1,22,9,9,23,4,38,6,44,16,41,31,26,48,3,65,48,64"},
    {'3',"2,9,15,4,30,5,38,15,32,27,16,33,32,36,42,45,39,59,29,65,12,64,5,59"},
    {'1',"2,21,16,6,17,66"},
    {'0',"21,4,6,15,2,34,7,57,22,66,36,58,43,34,36,11,21,4"},
    {'π',"1,22,54,19;16,22,14,49,8,66;39,20,38,56,42,65,52,62"},
    {'r',"0,20,1,66;1,38,9,26,21,19,29,22"},
    {'x',"1,24,15,33,33,55,44,64;43,21,34,30,3,65"},
    {'y',"0,21,4,38,13,54,21,62;42,20,30,50,16,78,7,86,0,83"},
    {'d',"34,34,24,23,12,22,3,34,1,52,9,64,22,65,34,50,36,24,37,0,36,66"},
    {'n',"0,65,0,23,2,38,12,26,25,21,34,30,35,64"},
    {'i',"3,25,3,64;4,9,4,10"},
    {'s',"32,27,23,22,9,24,3,34,12,41,28,47,34,55,27,64,12,67,0,61"},
    {'θ',"18,1,5,11,1,40,7,60,20,66,32,58,41,28,34,8,18,1;3,34,37,33"},
    {'β',"0,83,4,28,9,10,22,3,31,7,32,19,23,30,13,32,30,34,40,43,37,57,20,63,10,58"},
    {'α',"45,22,30,53,19,65,9,65,1,55,3,35,13,24,26,25,32,32,36,55,43,65,49,64"},
    {'≤',"46,11,1,32,44,51;2,65,47,64"},
    {'∫',"39,0,34,-5,27,-4,23,5,19,38,16,65,13,81,7,87,0,83"},
    {'²',"0,0,6,-6,14,-7,21,-4,20,4,4,19,25,18"},
    {'=',"0,36,45,35;0,51,43,52"},
    {'+',"0,41,45,41;23,20,22,65"},
    {'-', "0,44,47,43"},
    {'→',"0,42,62,41;41,21,63,41,41,62"},
    {'∞',"36,45,18,25,6,26,0,36,3,54,14,60,24,56,51,28,63,22,74,29,78,44,73,56,62,61,49,55,36,45"},
    {'(', "20,0,8,13,1,33,4,51,19,73"},{')',"0,1,14,15,18,36,13,55,0,74"},
    {'₁',"0,64,10,56,10,85"},
    {'A',"0,66,29,2,56,64;14,44,45,44"},
    {'E',"42,3,2,3,1,65,44,64;1,33,33,35"},
    {'m',"0,66,0,24,1,43,12,24,23,28,27,65,27,40,38,25,47,29,52,64"},
    {'c',"34,26,24,21,9,24,2,38,3,54,15,65,32,61"}
    };
    static StrokeCollection WriteSample(string sample){
        var strokes=new StrokeCollection();
        double pos=0;
        foreach(char c in sample){
            double width=0;
            foreach(var segment in shape[c].Split(';')){
                var points=segment.Split(',').Select(int.Parse).ToArray();
                var path=new StylusPointCollection();
                for(int j=0;j<points.Length;j+=2){
                    width=Math.Max(width,points[j]);
                    path.Add(new StylusPoint(pos+points[j],points[j+1]+46));
                }
                strokes.Add(new Stroke(path));
            }
            pos+=width+12;
        }
        return strokes;
    }
    internal static void CheckMixedInk(){
        var samples=new[]{"2πr","x≤3","∫x²dx","sin(θ)","α+β","x→∞","πr²","A=πr²",
                          "E=mc²","x₁+2","x²+y²","2x+3=π","n→∞","3(x+2)"};
        foreach(string sample in samples){
            var parts=InkExpression.Read(WriteSample(sample));
            if(parts==null||parts.Any(p=>p.Candidates[0].Error>=.10))
                throw new Exception("No confident reading for "+sample);
            var latex=InkExpression.Format(parts);
            string key=MathKey(latex);
            if(key!=MathKey(sample)||Typeset(latex)==null||
               MathScore(new Shot{FoundMath=sample},key)<1||MathScore(new Shot{Text=sample},key)<1)
                throw new Exception("Failed to read, render or match "+sample+" with "+latex);
        }
        var bounded=new Shot{FoundMath=@"{\int_{0}^{1}}{x^{2}}dx{=}\frac13"};
        if(MathScore(bounded,MathKey("∫x²dx"))==0||MathScore(bounded,MathKey(@"\int_0^2 x^2 dx"))!=0)
            throw new Exception("Incorrect handling of integral bounds");
        if(InkExpression.Join(@"2\pi","r")!=@"2\pi r")throw new Exception("Lost command boundary");
        CheckBoxes();
        Console.WriteLine("Passed {0} mixed expressions, integral bounds and LaTeX joining.",samples.Length);
    }
    static void CheckBoxes(){
        Func<string,string,string,string> replace=(tex,role,value)=>{
            var tree=new TexBoxes(tex);
            var slot=tree.Nodes.First(n=>n.Name==role);
            return slot.Replace(tex,value);
        };
        string first=replace("x^2+x^2","Exponent","17");
        if(first!="x^{17}+x^2")throw new Exception("Wrong repeated term");
        var nested=replace(@"\int_0^1\frac{x^2}{\sqrt[3]{x+1}}\,dx","Root index","5");
        if(nested!=@"\int_0^1\frac{x^2}{\sqrt[5]{x+1}}\,dx")throw new Exception("Wrong root index");
        var integral=replace(@"\int x dx","Lower limit","0");
        integral=replace(integral,"Upper limit",@"\infty");
        integral=replace(integral,"Integration variable","t");
        if(integral!=@"\int_{0}^{\infty} x dt")throw new Exception("Wrong integral slot");
        var fraction=replace(@"\frac12","Denominator","a+b");
        if(fraction!=@"\frac1{a+b}")throw new Exception("Unbraced argument was split");
        if(new TexBoxes(@"\frac{1}{x").Valid)throw new Exception("Accepted missing brace");
        Console.WriteLine("Passed box editing checks.");
    }
}
#endif
