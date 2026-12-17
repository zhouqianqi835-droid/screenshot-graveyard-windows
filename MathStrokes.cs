using System;
using System.Linq;

static partial class InkSymbols {
    static int[] Path(params int[] xy){return xy;}
    static int[] Oval(int x,int y,int a,int b){
        return Enumerable.Range(0,25).SelectMany(i=>{
            double angle=Math.PI*i/12;
            return new[]{x+(int)Math.Round(a*Math.Sin(angle)),y-(int)Math.Round(b*Math.Cos(angle))};
        }).ToArray();
    }
    static int[] Mirror(int[] points){
        return points.Select((v,i)=>i%2==0?100-v:v).ToArray();
    }
    static void MoreExamples(){
        var bar=Path(0,50,100,50);
        var up=Path(50,0,50,100);
        var slash=Path(90,0,10,100);
        var cross=Path(10,0,90,100);
        var circle=Oval(50,50,49,49);
        var smallBar=Path(20,50,80,50);
        var smallUp=Path(50,20,50,80);
        var wave=Path(0,57,11,46,23,41,35,43,64,56,79,59,90,55,100,44);
        var u=Path(0,0,0,56,4,78,15,93,34,100,53,99,72,90,82,68,82,0);
        var cup=Path(100,0,47,0,20,6,6,20,0,40,5,61,22,76,45,80,100,80);
        var h1=Path(0,0,100,0);
        var h2=Path(0,100,100,100);
        var stem=Path(0,0,0,100);
        var vee=Path(0,0,50,100,100,0);
        var hat=Path(0,100,50,0,100,100);
        var tip=Path(70,20,100,50,70,80);
        var right=Path(0,50,100,50,70,20,100,50,70,80);
        // Relations, arithmetic, logic and set notation.
        Add(@"\times",Path(0,0,100,100),Path(100,0,0,100));
        Add(@"\div",bar,Path(50,9),Path(50,91));
        Add(@"\mp",h1,Path(0,60,100,60),Path(50,20,50,100));
        Add(@"\approx",wave,wave.Select((v,i)=>i%2==1?v+33:v).ToArray());
        Add(@"\sim",wave);
        Add(@"\equiv",h1,Path(0,34,100,34),Path(0,68,100,68));
        Add(@"\propto",Path(96,8,83,1,63,10,34,47,18,53,5,46,0,28,8,9,23,4,40,15,62,42,80,51,97,45));
        Add(@"\oplus",circle,smallBar,smallUp);
        Add(@"\otimes",circle,Path(22,22,78,78),Path(22,78,78,22));
        Add(@"\perp",h2,up);
        Add(@"\parallel",stem,Path(36,0,36,100));
        Add(@"\angle",Path(65,28,0,100,100,100));
        Add(@"\forall",vee,Path(18,42,82,42));
        Add(@"\exists",Path(0,0,75,0,75,100,0,100),Path(0,50,75,50));
        Add(@"\neg",Path(0,0,100,0,100,44));
        Add(@"\land",hat);
        Add(@"\lor",vee);
        Add(@"\in",cup,Path(0,40,89,40));
        Add(@"\notin",cup,Path(0,40,89,40),Path(90,-12,10,92));
        Add(@"\subset",cup);
        Add(@"\supset",Mirror(cup));
        Add(@"\subseteq",cup,h2);
        Add(@"\supseteq",Mirror(cup),h2);
        Add(@"\cup",u);
        Add(@"\cap",u.Select((v,i)=>i%2==1?100-v:v).ToArray());
        Add(@"\emptyset",circle,Path(100,-10,0,110));
        Add(@"\therefore",Path(50,0),Path(0,87),Path(100,87));
        Add(@"\because",Path(0,0),Path(100,0),Path(50,87));
        // Arrows with joined and separate arrowheads.
        Add(@"\to",bar,tip);
        Add(@"\to",right);
        Add(@"\leftarrow",bar,Mirror(tip));
        Add(@"\leftarrow",Mirror(right));
        Add(@"\leftrightarrow",bar,tip,Mirror(tip));
        Add(@"\Rightarrow",Path(0,36,85,36),Path(0,64,85,64),tip);
        Add(@"\Leftarrow",Path(15,36,100,36),Path(15,64,100,64),Mirror(tip));
        Add(@"\Leftrightarrow",Path(15,36,85,36),Path(15,64,85,64),tip,Mirror(tip));
        Add(@"\uparrow",up,Path(20,30,50,0,80,30));
        Add(@"\downarrow",up,Path(20,70,50,100,80,70));
        Add(@"\mapsto",bar,tip,Path(0,20,0,80));
        // Greek letters, including alternate handwritten forms.
        Add(@"\alpha",Oval(30,37,29,35),Path(72,0,57,41,60,61,73,73));
        Add(@"\beta",Path(0,100,4,35,10,12,20,2,36,0,46,7,46,20,39,32,19,42,40,40,51,47,53,62,45,76,30,80,13,73));
        Add(@"\gamma",Path(0,11,13,1,23,8,35,39,44,86,39,99,30,96,31,80,48,39,74,0));
        Add(@"\gamma",Path(0,0,17,8,29,27,37,68,35,99,34,69,44,38,59,13,73,0));
        Add(@"\delta",Path(54,5,32,0,17,6,21,17,50,40,63,59,63,79,49,97,24,99,6,87,1,65,11,47,32,39,52,43));
        Add(@"\epsilon",Path(65,6,45,0,21,3,7,15,9,34,24,44,48,47,25,48,5,58,0,76,10,93,34,100,62,92));
        Add(@"\varepsilon",Path(67,8,43,0,18,11,2,35,1,64,13,90,37,100,62,91),Path(2,49,56,49));
        Add(@"\zeta",Path(0,0,66,0,40,12,10,40,2,59,10,72,50,77,59,88,53,100));
        Add(@"\eta",Path(0,9,10,3,14,13,11,64,14,23,33,6,48,3,61,10,63,26,55,100));
        Add(@"\iota",Path(11,0,1,66,1,91,11,100,28,96));
        Add(@"\kappa",stem,Path(69,0,3,51,70,100));
        Add(@"\lambda",Path(3,0,17,4,29,27,59,90,70,100),Path(35,41,0,100));
        Add(@"\lambda",Path(0,0,23,10,64,100),Path(38,40,0,100));
        Add(@"\mu",Path(0,100,13,0,10,48,18,64,35,60,54,27,62,0,55,49,57,65,70,63));
        Add(@"\nu",Path(0,1,14,10,22,47,24,91,54,62,76,25,79,0));
        Add(@"\xi",Path(55,5,21,0,5,13,10,29,50,34,15,35,4,47,8,57,51,62,14,62,0,77,9,86,50,89,49,100));
        Add(@"\pi",Path(0,20,12,3,91,0),Path(29,4,22,61,10,82),Path(67,3,64,62,70,77,89,71));
        Add(@"\rho",Path(0,100,7,47,16,15,31,1,49,3,60,15,59,40,45,57,27,59,9,45));
        Add(@"\sigma",Path(99,0,38,2,12,9,0,32,6,58,24,73,51,72,71,54,70,26,48,4));
        Add(@"\tau",Path(0,13,12,3,83,0),Path(44,1,34,65,37,87,51,99,64,95));
        Add(@"\upsilon",Path(0,0,13,4,13,59,18,85,31,99,53,97,75,72,83,35,74,0));
        Add(@"\phi",Oval(43,50,42,32),Path(54,0,31,100));
        Add(@"\varphi",Path(21,9,3,26,2,48,15,63,40,69,70,65,82,46,82,21,73,8,56,11,44,29,35,100));
        Add(@"\chi",Path(0,9,14,0,25,10,57,86,70,100,86,96),slash);
        Add(@"\psi",Path(0,7,6,43,18,58,42,65,69,62,86,43,91,5),up);
        Add(@"\omega",Path(13,0,2,25,0,52,11,71,28,70,43,55,49,24,51,55,64,71,82,72,98,53,100,27,88,0));
        Add(@"\Gamma",stem,Path(0,0,72,0));
        Add(@"\Theta",Oval(39,50,39,50),Path(15,50,63,50));
        Add(@"\Lambda",Path(0,100,39,0,78,100));
        Add(@"\Xi",h1,Path(15,50,85,50),h2);
        Add(@"\Pi",h1,stem,Path(100,0,100,100));
        Add(@"\Sigma",Path(77,0,0,0,42,48,0,100,77,100));
        Add(@"\Phi",Oval(50,50,49,32),up);
        Add(@"\Psi",Path(0,0,5,39,19,56,50,60,82,56,95,39,100,0),up);
        Add(@"\Omega",Path(0,99,34,99,11,70,5,45,12,20,30,5,50,0,73,6,91,25,95,50,88,74,66,99,100,99));
        // Digits and common variables. Similar glyphs remain selectable.
        Add("0",Oval(32,50,32,50));
        Add("1",up);
        Add("2",Path(0,23,12,6,31,0,49,3,62,17,58,38,40,61,0,100,69,99));
        Add("3",Path(0,9,25,0,47,6,54,22,45,38,20,48,44,49,59,64,56,86,38,99,18,99,0,90));
        Add("4",Path(49,0,0,68,73,68),Path(54,0,54,100));
        Add("5",Path(60,0,7,0,2,44,23,37,45,39,60,54,60,79,42,98,19,100,0,89));
        Add("6",Path(51,0,27,13,6,40,1,66,8,89,26,100,49,96,63,77,56,55,40,46,19,49,3,66));
        Add("7",Path(0,0,67,0,16,100));
        Add("7",Path(0,0,67,0,16,100),Path(16,47,63,47));
        Add("8",Path(30,48,5,28,5,12,20,0,42,0,57,14,55,31,30,48,2,67,0,87,19,100,43,99,60,85,58,67,30,48));
        Add("9",Oval(30,28,30,28),Path(60,20,55,79,41,100));
        Add("9",Path(58,34,49,51,30,57,10,51,0,30,5,12,28,0,50,5,59,24,57,61,42,100));
        Add("a",Oval(31,34,31,34),Path(62,0,61,60,74,69));
        Add("b",stem,Oval(31,68,31,32));
        Add("c",Path(73,12,52,0,24,3,5,23,0,54,9,84,29,99,54,99,75,86));
        Add("d",Path(62,0,62,100),Oval(31,68,31,32));
        Add("e",Path(0,41,74,37,68,15,49,1,22,4,4,24,0,58,10,83,32,98,57,96,74,83));
        Add("i",Path(5,0),Path(5,29,5,100));
        Add("k",stem,Path(63,34,0,68,62,100));
        Add("m",Path(0,60,0,0,2,24,16,3,31,1,42,13,45,60,46,19,61,1,80,3,90,15,91,60));
        Add("n",Path(0,100,0,0,3,32,18,8,40,0,63,8,74,32,74,100));
        Add("p",stem,Oval(31,30,31,30));
        Add("r",stem,Path(0,32,18,8,39,0,58,6));
        Add("t",Path(26,0,23,83,32,99,52,94),Path(0,32,54,32));
        Add("u",u,Path(82,0,82,100));
        Add("v",Path(0,0,40,100,80,0));
        Add("w",Path(0,0,24,70,50,10,75,70,100,0));
        Add("x",cross,slash);
        Add("y",Path(0,0,11,51,27,61,49,46,63,0,44,81,25,100,3,93));
        Add("y",Path(0,0,38,58),Path(71,0,19,100));
        Add("z",Path(0,0,92,0,0,100,95,100));
        Add("(",Path(32,0,13,17,1,42,3,66,15,88,32,100));
        Add(")",Path(0,0,19,17,31,42,29,66,17,88,0,100));
        Add("[",Path(33,0,0,0,0,100,33,100));
        Add("]",Path(0,0,33,0,33,100,0,100));
    }
}
