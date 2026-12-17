using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

// Parse only the structure needed for editing. Every node refers to an
// exact range of the original string. Unchanged TeX is never serialized.
sealed class TexBoxes {
    internal sealed class Node {
        internal string Kind,Name;
        internal int Start,End;
        internal bool Argument;
        internal string Insert;
        internal Node Parent;
        internal readonly List<Node> Items=new List<Node>();
        internal Node(string kind,string name,int start){
            Kind=kind;Name=name;Start=End=start;
        }
        internal void Add(Node child){child.Parent=this;Items.Add(child);}
        internal bool Leaf{get{return Items.Count==0;}}
        internal string Value(string source){return source.Substring(Start,End-Start);}
        internal IEnumerable<Node> Walk(){
            yield return this;
            foreach(var child in Items)foreach(var node in child.Walk())yield return node;
        }
        internal string Replace(string source,string value){
            if(value==Value(source))return source;
            string left=source.Substring(0,Start),right=source.Substring(End);
            if(Insert!=null)return left+Insert+"{"+value+"}"+right;
            if(Argument&&!Regex.IsMatch(value,@"^(?:\\[a-zA-Z]+|\\.|[^\\{}^_])$"))value="{"+value+"}";
            if(value.Length>0&&Char.IsLetter(value[0])&&Regex.IsMatch(left,@"\\[A-Za-z]+$"))left+=" ";
            if(right.Length>0&&Char.IsLetter(right[0])&&Regex.IsMatch(left+value,@"\\[A-Za-z]+$"))value+=" ";
            return left+value+right;
        }
    }
    internal readonly Node Root;
    internal readonly string Source;
    internal readonly List<Node> Nodes;
    internal bool Valid=true;
    int pos,count;
    char Current{get{return pos>=Source.Length?'\0':Source[pos];}}
    internal TexBoxes(string source){
        Source=source??"";
        try{
            if(Source.Length>1200)throw new FormatException();
            Root=Sequence("Expression",'\0',0);
            if(pos!=Source.Length)throw new FormatException();
        }catch(FormatException){
            Valid=false;
            Root=new Node("atom","Expression",0){End=Source.Length};
        }
        Nodes=Root.Walk().ToList();
    }
    void Skip(){while(Char.IsWhiteSpace(Current))pos++;}
    Node Sequence(string name,char closing,int depth){
        if(depth>24)throw new FormatException();
        var row=new Node("row",name,pos);
        while(pos<Source.Length){
            Skip();
            if(pos==Source.Length||Current==closing)break;
            if(Current=='}'||++count>220)throw new FormatException();
            if(Current=='$'){pos++;continue;}
            if(Current=='^'||Current=='_'){
                char script=Source[pos++];
                var arg=Argument(script=='^'?"Exponent":"Subscript",depth+1);
                arg.Kind=arg.Kind=="row"?(script=='^'?"upper":"lower"):arg.Kind;
                var wrap=new Node(script=='^'?"power":"sub","Script",arg.Start){End=pos};
                wrap.Add(arg);row.Add(wrap);
            }else row.Add(Atom(depth,false));
        }
        row.End=pos;
        if(closing!='\0'){
            if(Current!=closing)throw new FormatException();
            pos++;
        }
        ArrangeOperators(row);
        return row;
    }
    static bool Script(Node item){return item.Kind=="power"||item.Kind=="sub";}
    // Group upper and lower scripts into one column, regardless of source
    // order. Optional slots occupy no source characters until filled.
    void ArrangeOperators(Node row){
        var list=row.Items;
        for(int i=list.Count-1;i>=0;i--){
            var sign=list[i];
            if(sign.Kind!="atom")continue;
            string op=sign.Value(Source);
            bool integral=new[]{@"\int",@"\iint",@"\iiint",@"\oint","∫","∬","∭","∮"}.Contains(op);
            if(!integral&&op!=@"\sum"&&op!=@"\prod"&&op!="∑"&&op!="∏"&&op!=@"\lim")continue;
            int j=i+1;
            while(j<list.Count&&list[j].Kind=="space")j++;
            int anchor=list[j-1].End;
            Node high=null,low=null;
            while(j<list.Count&&Script(list[j])){
                var item=list[j];
                if(item.Kind=="power"&&high==null)high=item.Items[0];
                else if(item.Kind=="sub"&&low==null)low=item.Items[0];
                else break;
                j++;
            }
            if(low==null)low=new Node("atom","Lower limit",anchor){Insert="_"};
            if(high==null)high=new Node("atom","Upper limit",list[j-1].End){Insert="^"};
            low.Name="Lower limit";high.Name="Upper limit";
            var opBox=new Node("large",integral?"Integral":"Operator",sign.Start){Parent=row,End=j>i+1?list[j-1].End:sign.End};
            opBox.Add(sign);opBox.Add(low);
            if(op!=@"\lim"||high.Insert==null)opBox.Add(high);
            list.RemoveRange(i,j-i);list.Insert(i,opBox);
            if(!integral)continue;
            int body=i+1;
            while(body<list.Count&&list[body].Kind=="space")body++;
            if(body>=list.Count)continue;
            int d=body+1;
            while(d<list.Count&&list[d].Value(Source)!="d"&&list[d].Kind!="large"&&list[d].Value(Source)!="=")d++;
            if(d>=list.Count||list[d].Value(Source)!="d"||d+1>=list.Count)continue;
            int variable=d+1;
            while(variable<list.Count&&list[variable].Kind=="space")variable++;
            if(variable==list.Count)continue;
            list[d].Kind="differential";list[variable].Name="Integration variable";
            int last=d-1;
            while(last>body&&list[last].Kind=="space")last--;
            if(last==body){list[body].Name="Integrand";continue;}
            var group=new Node("row","Integrand",list[body].Start){End=list[last].End,Parent=row};
            foreach(var child in list.GetRange(body,last-body+1))group.Add(child);
            list.RemoveRange(body,last-body+1);list.Insert(body,group);
        }
    }
    Node Argument(string name,int depth){
        Skip();
        if(depth>24||pos>=Source.Length||Current=='}'||Current=='^'||Current=='_')throw new FormatException();
        if(Current=='{'){pos++;return Sequence(name,'}',depth);}
        var arg=Atom(depth,true);
        arg.Name=name;arg.Argument=true;
        return arg;
    }
    Node Atom(int depth,bool single){
        int start=pos;
        char first=Source[pos++];
        if(first=='{')return Sequence("Group",'}',depth+1);
        if(first=='\\'){
            if(pos==Source.Length)throw new FormatException();
            int word=pos;
            while((Current>='a'&&Current<='z')||(Current>='A'&&Current<='Z'))pos++;
            if(pos==word)pos++;
            string command=Source.Substring(word,pos-word);
            if(command=="frac"||command=="dfrac"||command=="tfrac"){
                var fraction=new Node("fraction","Fraction",start);
                fraction.Add(Argument("Numerator",depth+1));
                fraction.Add(Argument("Denominator",depth+1));
                fraction.End=pos;return fraction;
            }
            if(command=="sqrt"){
                var root=new Node("root","Root",start);
                Skip();
                if(Current=='['){pos++;root.Add(Sequence("Root index",']',depth+1));}
                root.Add(Argument("Radicand",depth+1));
                root.End=pos;return root;
            }
            if(new[]{"left","right","displaystyle","textstyle","limits","nolimits","quad","qquad"," ",",",";",":","!","(",")","[","]"}.Contains(command))
                return new Node("space","Formatting",start){End=pos};
            return new Node("atom","Symbol",start){End=pos};
        }
        if(!single&&Char.IsDigit(first)){
            while(Char.IsDigit(Current))pos++;
            if(Current=='.'&&pos+1<Source.Length&&Char.IsDigit(Source[pos+1])){
                pos++;while(Char.IsDigit(Current))pos++;
            }
        }
        if(Char.IsHighSurrogate(first)&&Char.IsLowSurrogate(Current))pos++;
        return new Node("atom",Char.IsDigit(first)?"Number":Char.IsLetter(first)?"Variable":"Symbol",start){End=pos};
    }
}
