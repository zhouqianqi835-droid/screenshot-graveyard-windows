using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using WpfMath.Parsers;
using WpfMath.Rendering;
using XamlMath;

partial class Graveyard {
    bool inkOpen,inkBusy;
    int inkVersion;
    readonly DispatcherTimer inkTimer=new DispatcherTimer();
    EventHandler inkHandler;
    static readonly Dictionary<string,string> Symbols=new Dictionary<string,string>{
        {"times","×"},{"cdot","·"},{"div","÷"},{"pm","±"},{"pi","π"},{"theta","θ"},{"chi","χ"},{"sigma","σ"},
        {"alpha","α"},{"beta","β"},{"gamma","γ"},{"delta","δ"},{"Delta","Δ"},{"omega","ω"},{"mu","μ"},
        {"infty","∞"},{"int","∫"},{"sum","∑"},{"sqrt","√"},{"to","→"},{"partial","∂"},{"leq","≤"},
        {"geq","≥"},{"neq","≠"},{"approx","≈"},{"lambda","λ"},{"phi","φ"},{"rho","ρ"},{"tau","τ"},
        {"iint","∬"},{"iiint","∭"},{"oint","∮"},{"prod","∏"},{"nabla","∇"},
        {"epsilon","ϵ"},{"varepsilon","ε"},{"zeta","ζ"},{"eta","η"},{"iota","ι"},{"kappa","κ"},{"nu","ν"},
        {"xi","ξ"},{"upsilon","υ"},{"varphi","ϕ"},{"psi","ψ"},{"Gamma","Γ"},{"Theta","Θ"},{"Lambda","Λ"},
        {"Xi","Ξ"},{"Pi","Π"},{"Sigma","Σ"},{"Phi","Φ"},{"Psi","Ψ"},{"Omega","Ω"},
        {"mp","∓"},{"sim","∼"},{"equiv","≡"},{"propto","∝"},{"oplus","⊕"},{"otimes","⊗"},
        {"perp","⊥"},{"parallel","∥"},{"angle","∠"},{"forall","∀"},{"exists","∃"},{"neg","¬"},
        {"land","∧"},{"lor","∨"},{"in","∈"},{"notin","∉"},{"subset","⊂"},{"supset","⊃"},
        {"subseteq","⊆"},{"supseteq","⊇"},{"cup","∪"},{"cap","∩"},{"emptyset","∅"},
        {"therefore","∴"},{"because","∵"},{"leftarrow","←"},{"leftrightarrow","↔"},
        {"Rightarrow","⇒"},{"Leftarrow","⇐"},{"Leftrightarrow","⇔"},{"uparrow","↑"},{"downarrow","↓"},{"mapsto","↦"}
    };
    static readonly Dictionary<string,string> Aliases=new Dictionary<string,string>{
        {"le","≤"},{"ge","≥"},{"ne","≠"},{"lt","<"},{"gt",">"},{"rightarrow","→"},{"longrightarrow","→"},
        {"longleftarrow","←"},{"gets","←"},{"implies","⇒"},{"iff","⇔"},{"Longrightarrow","⇒"},
        {"wedge","∧"},{"vee","∨"},{"lnot","¬"},{"varnothing","∅"},{"notin","∉"},{"infinity","∞"},
        {"leqslant","≤"},{"geqslant","≥"},{"vartheta","θ"},{"varrho","ρ"},{"varsigma","σ"},{"mid","∣"}
    };
    static string SimpleMath(string value){
        string s=Regex.Replace(value??"",@"\\(?:left|right|displaystyle|textstyle|quad|qquad)(?![a-zA-Z])|\\[!,;: ]"," ");
        s=Regex.Replace(s,@"\\(?:intop|smallint|varint|intopnolimits)(?![a-zA-Z])","∫");
        s=Regex.Replace(s,@"\\(?:limits|nolimits)(?![a-zA-Z])","");
        s=Regex.Replace(s,@"\\(?:textsc|mathrm|mathit|mathbf|text|operatorname\*?)\s*\{([^{}]*)\}","$1");
        s=Regex.Replace(s,@"\\(arcsin|arccos|arctan|sinh|cosh|tanh|sin|cos|tan|log|ln|lim|exp|max|min)(?![a-zA-Z])","$1");
        s=Regex.Replace(s,@"\\([a-zA-Z]+)",m=>{
            string name=m.Groups[1].Value,glyph;
            return Symbols.TryGetValue(name,out glyph)||Aliases.TryGetValue(name,out glyph)?glyph:m.Value;
        });
        s=s.Replace("<=>","⇔").Replace("<->","↔").Replace("->","→").Replace("<-","←")
            .Replace("=>","⇒").Replace("<=","≤").Replace(">=","≥").Replace("!=","≠").Replace("~","∼");
        s=Regex.Replace(s,@"\\[dt]?frac\s*\{([^{}]+)\}\s*\{([^{}]+)\}","($1)/($2)");
        s=Regex.Replace(s,@"\\[dt]?frac(\d)(\d)","$1/$2");
        return s.Trim();
    }
    const string Superscripts="⁰¹²³⁴⁵⁶⁷⁸⁹";
    const string Subscripts="₀₁₂₃₄₅₆₇₈₉";
    // Typesetting is display-only. Preserve the original prediction for search and copying.
    static Geometry Typeset(string input){
        if(String.IsNullOrWhiteSpace(input)||input.Length>1200)return null;
        var tex=input.Trim().Trim('$').Trim();
        if((tex.StartsWith(@"\[")&&tex.EndsWith(@"\]"))||(tex.StartsWith(@"\(")&&tex.EndsWith(@"\)")))
            tex=tex.Substring(2,tex.Length-4);
        if(tex.Length==0||tex.EndsWith("\\")||tex.EndsWith("^")||tex.EndsWith("_"))return null;
        int depth=0;
        for(int i=0;i<tex.Length;i++){
            if(tex[i]=='\\'){i++;continue;}
            if(tex[i]=='{'&&++depth>32)return null;
            if(tex[i]=='}'&&--depth<0)return null;
        }
        if(depth!=0)return null;
        tex=Regex.Replace(tex,@"\\[dt]frac\b",@"\frac");
        tex=Regex.Replace(tex,@"\\operatorname\*?\s*\{(sin|cos|tan|log|ln|lim|max|min|exp)\}",m=>"\\"+m.Groups[1].Value+" ");
        tex=Regex.Replace(tex,@"\\underset\s*\{([^{}]+)\}\s*\{\s*\\(lim|max|min|sum|prod)\s*\}",@"\$2_{$1}");
        tex=Regex.Replace(tex,@"\\operatorname\*?",@"\mathrm");
        tex=Regex.Replace(tex,@"[⁰¹²³⁴⁵⁶⁷⁸⁹]+",m=>"^{"+String.Concat(m.Value.Select(c=>Superscripts.IndexOf(c).ToString()))+"}");
        tex=Regex.Replace(tex,@"[₀₁₂₃₄₅₆₇₈₉]+",m=>"_{"+String.Concat(m.Value.Select(c=>Subscripts.IndexOf(c).ToString()))+"}");
        tex=tex.Replace('−','-').Replace("√",@"\sqrt ");
        foreach(var sym in Symbols)tex=tex.Replace(sym.Value,"\\"+sym.Key+" ");
        try{
            var formula=WpfTeXFormulaParser.Instance.Parse(tex);
            var env=WpfTeXEnvironment.Create(TexStyle.Display,34.0,"Cambria Math");
            var geometry=formula.RenderToGeometry(env);
            if(geometry==null||geometry.Bounds.IsEmpty||geometry.Bounds.Width<=0||geometry.Bounds.Height<=0)return null;
            return geometry;
        }catch(Exception){return null;}
    }
    static string MathKey(string text){
        if(String.IsNullOrWhiteSpace(text))return "";
        // Canonicalize simple exponents before looking for nested fractions.
        text=Regex.Replace(text,@"([\^_])\s*\{\s*([a-zA-Z0-9]+)\s*\}","$1$2");
        string key=SimpleMath(text).Replace('−','-').Replace('–','-').Replace('＝','=').Replace('÷','/').Replace("√","sqrt")
            .Replace('ϵ','ε').Replace('ϕ','φ').Replace('ϑ','θ').Replace('∏','Π').Replace('∑','Σ');
        key=key.Replace("∬","∫∫").Replace("∭","∫∫∫").Replace("⨌","∫∫∫∫").Replace("∯","∮∮").Replace("∰","∮∮∮");
        key=Regex.Replace(key,@"[⁰¹²³⁴⁵⁶⁷⁸⁹]+",m=>"^"+String.Concat(m.Value.Select(c=>Superscripts.IndexOf(c).ToString())));
        key=Regex.Replace(key,@"[₀₁₂₃₄₅₆₇₈₉]+",m=>"_"+String.Concat(m.Value.Select(c=>Subscripts.IndexOf(c).ToString())));
        key=Regex.Replace(key,@"\\[dt]?frac\s*\{((?:[^{}]|\{[^{}]*\})+)\}\s*\{((?:[^{}]|\{[^{}]*\})+)\}","($1)/($2)");
        key=Regex.Replace(key,@"[\s{}$]","");
        if(key=="×"||key=="·"||key=="*")return "×";
        key=Regex.Replace(key,@"[×·*]","");
        return Regex.Replace(key,@"\(([\p{L}0-9]+)\)","$1");
    }
    static bool ContainsMath(string text,string key){
        return text.Contains(key)||(key=="∫"&&text.Contains("∮"));
    }
    static string DisplaySymbol(string tex){
        string glyph;
        return tex.StartsWith("\\")&&Symbols.TryGetValue(tex.Substring(1),out glyph)?glyph:tex;
    }
    static int MathScore(Shot s,string key){
        if(String.IsNullOrEmpty(key))return 0;
        string formulas=(s.Formulas??"")+"\n"+(s.FoundMath??"");
        string raw=s.Title+" "+s.Note+" "+s.Text+" "+s.EnhancedText;
        if(key=="×"){
            if(Regex.IsMatch(formulas,@"[×·*]|\\(?:times|cdot)(?![a-zA-Z])"))return 3;
            return Regex.IsMatch(raw,@"[×·]|\\(?:times|cdot)(?![a-zA-Z])")?2:0;
        }
        int score=0;
        foreach(string f in formulas.Split('\n')){
            var canon=MathKey(f);
            if(canon==key)return 4;
            if(ContainsMath(canon,key))score=3;
            else if(score<2&&canon.Replace('χ','x').Contains(key.Replace('χ','x')))score=2;
            if(score<2&&key.Length>1&&key.Contains("∫")&&canon.Contains("∫")){
                // When the writer omitted bounds, also try the same integrand
                // in definite integrals. Never remove bounds from the query.
                string unbounded=Regex.Replace(f,@"(\\(?:int|intop)(?![a-zA-Z])|∫)\s*(?:\\limits\s*)?(?:[_^]\s*(?:\{[^{}]*\}|\\[a-zA-Z]+|[a-zA-Z0-9])\s*){1,2}","∫");
                if(unbounded!=f&&MathKey(unbounded).Contains(key))score=2;
            }
        }
        if(score>0)return score;
        // A math symbol in normal OCR is useful even when formula detection
        // missed the region. Avoid matching every word for single Latin letters.
        if(key.Length==1&&key[0]<128){
            if(Char.IsLetterOrDigit(key[0]))return 0;
            return ContainsMath(SimpleMath((s.Text??"")+" "+s.EnhancedText+" "+s.Note).Replace('÷','/').Replace('−','-'),key)?1:0;
        }
        if(raw.Length==0)return 0;
        if(s.MathRaw!=raw){s.MathRaw=raw;s.MathCanonical=MathKey(raw);}
        string k=s.MathCanonical;
        if(ContainsMath(k,key))return 2;
        if(key.Length>=3&&key.IndexOf('^')>=0&&k.Contains(key.Replace("^","")))return 1;
        return 0;
    }
    static BitmapSource InkImage(StrokeCollection strokes){
        Rect bounds=strokes.GetBounds();
        if(bounds.IsEmpty||bounds.Width<3||bounds.Height<3)return null;
        double scale=Math.Min(2,1100/Math.Max(bounds.Width,bounds.Height));
        int w=(int)Math.Ceiling(bounds.Width*scale)+22,h=(int)Math.Ceiling(bounds.Height*scale)+22;
        var visual=new DrawingVisual();
        using(var dc=visual.RenderOpen()){
            dc.DrawRectangle(Brushes.White,null,new Rect(0,0,w,h));
            dc.PushTransform(new MatrixTransform(scale,0,0,scale,11-bounds.X*scale,11-bounds.Y*scale));
            strokes.Draw(dc);dc.Pop();
        }
        var bitmap=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
        bitmap.Render(visual);bitmap.Freeze();return bitmap;
    }
    void CloseInk(){
        if(!inkOpen)return;
        inkVersion++;inkOpen=false;
        inkTimer.Stop();inkTimer.Tick-=inkHandler;inkHandler=null;
        if(!inkBusy)RapidReader.Ink.Stop();
    }
    void OpenInk(){
        if(overlay!=null)return;
        inkOpen=true;inkVersion++;
        var pad=new InkCanvas{Height=Math.Min(224,Math.Max(116,(ActualHeight>0?ActualHeight:Height)-471)),Background=Brushes.Transparent,ClipToBounds=true,
            DefaultDrawingAttributes=new DrawingAttributes{Color=Color.FromRgb(31,23,61),Width=4.8,Height=4.8,IgnorePressure=true,FitToCurve=true}};
        var dotted=new DrawingBrush(new GeometryDrawing(B("#D6D1E7"),null,new EllipseGeometry(new Point(1,1),1,1))){
            TileMode=TileMode.Tile,ViewportUnits=BrushMappingMode.Absolute,Viewport=new Rect(0,0,22,22),
            ViewboxUnits=BrushMappingMode.Absolute,Viewbox=new Rect(0,0,22,22),Stretch=Stretch.None};
        var grid=Box(null,"Transparent",10);grid.Background=dotted;grid.IsHitTestVisible=false;
        var empty=Align(Txt("Draw a symbol or an equation",20,"#8B839F"),CenterX);
        empty.IsHitTestVisible=false;
        var white=Box(Layers(grid,pad,empty),"#F9F8FF",10);
        var symbols=Stack(false);
        var library=Box(Scroll(symbols),"#211D30",10,"#39304F");
        library.Height=pad.Height;library.Padding=Pad(10,6);library.Visibility=Visibility.Collapsed;
        var toggleLabel=Txt("Symbols",14,Violet,true);
        int replace=-1;
        var state=Txt("Quick symbols",13,Dim);
        Action<bool> browse=open=>{
            library.Visibility=open?Visibility.Visible:Visibility.Collapsed;
            toggleLabel.Text=open?"Back to pen":"Symbols";
            if(!open){
                if(replace>=0){replace=-1;state.Text="Tap to edit";}
                pad.Focus();
            }
        };
        var browseButton=Click(Stack(true,At(Txt("Ω",17,Violet),0,0,7),toggleLabel),
            ()=>browse(library.Visibility!=Visibility.Visible),"#302B40","#49405E",39,13);
        var choices=Stack(true);
        var choiceScroll=new ScrollViewer{Content=choices,VerticalScrollBarVisibility=ScrollBarVisibility.Disabled,
            HorizontalScrollBarVisibility=ScrollBarVisibility.Auto};
        var words=Input("",14);
        var hint=Txt("Also find words on the screenshot",13,Dim);
        hint.IsHitTestVisible=false;
        words.TextChanged+=delegate{hint.Visibility=words.Text.Length==0?Visibility.Visible:Visibility.Collapsed;};
        var wordBox=Field(Columns(At(Icon("\uE721",Dim,14),0,0,9),Layers(words,hint),0));
        wordBox.ToolTip="Optional. Only show pictures containing all of these words and the equation.";
        var pred=Input("",16);pred.FontFamily=new FontFamily("Consolas");pred.Height=24;
        var source=At(Field(pred),0,9);source.Visibility=Visibility.Collapsed;
        var editLabel=Txt("Edit LaTeX",13,Violet,true);
        var edit=Click(Stack(true,At(Icon("\uE70F",Violet,13),0,0,7),editLabel),()=>{
            bool open=source.Visibility!=Visibility.Visible;
            source.Visibility=open?Visibility.Visible:Visibility.Collapsed;
            editLabel.Text=open?"Hide LaTeX":"Edit LaTeX";
            if(open){pred.Focus();pred.CaretIndex=pred.Text.Length;pred.BringIntoView();}else pad.Focus();
        },"Transparent","#302745",32,10);
        var preview=Box(null,"#211D30",10,"#39304F");
        preview.Padding=Pad(14,11);
        preview.Height=106;
        Action render=()=>{
            string symbol=DisplaySymbol(pred.Text);
            if(symbol.Length==1&&Symbols.ContainsValue(symbol)){
                var glyph=Txt(symbol,48,"#F2EBFF");
                glyph.FontFamily=new FontFamily("Cambria Math");
                preview.Child=Align(glyph,CenterX);
                return;
            }
            var g=Typeset(pred.Text);
            if(g==null){
                preview.Child=Align(Txt(String.IsNullOrWhiteSpace(pred.Text)?"Your equation will appear here":"Can’t display this expression. Check Edit LaTeX.",14,Dim),CenterX);
                return;
            }
            var drawing=new DrawingGroup{Transform=new ScaleTransform(1.6,1.6)};
            drawing.Children.Add(new GeometryDrawing(B("#F2EBFF"),null,g));
            var equation=new Image{Source=new DrawingImage(drawing),Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly};
            preview.Child=equation;
        };
        render();
        var swap=Click(Txt("χ  ↔  x",14,Violet,true),()=>{
            pred.Text=pred.Text.Contains(@"\chi")?Regex.Replace(pred.Text,@"\\chi(?![a-zA-Z])","x"):Regex.Replace(pred.Text,@"(?<![a-zA-Z\\])x(?![a-zA-Z])",@"\chi ");
        },"#302745","#453861",32,11,"Switch Greek chi and Latin x");
        swap.Visibility=Visibility.Collapsed;
        bool setting=false;
        string prefix="";
        Action keepPart=null;
        List<InkExpression.Part> parts=null;
        List<InkExpression.Part> previous=null;
        var corrections=new Dictionary<Rect,string>();
        var wholeLabel=Txt("Read whole",13,Violet,true);
        var whole=Click(wholeLabel,()=>{},"Transparent","#302745",32,8,"Switch between reading parts and the entire drawing");
        whole.Visibility=Visibility.Collapsed;
        Action<string> display=tex=>{
            setting=true;pred.Text=InkExpression.Join(prefix,tex);pred.CaretIndex=pred.Text.Length;setting=false;
        };
        Action showParts=null;
        showParts=()=>{
            choices.Children.Clear();state.Text="Tap to edit";
            for(int i=0;i<parts.Count;i++){
                int index=i;
                var part=parts[i];
                string value=DisplaySymbol(part.Tex);
                var label=Txt(value,part.Script==0?20:16,White);
                if(part.Script!=0)label.Margin=part.Script=='^'?new Thickness(0,0,0,9):new Thickness(0,9,0,0);
                label.FontFamily=new FontFamily("Cambria Math");
                var chip=Click(label,()=>{
                    replace=index;
                    state.Text="Replace "+value;
                    browse(true);
                },"#302B40","#49405E",32,0,"Replace "+value);
                chip.Width=40;
                choices.Children.Add(At(chip,5));
            }
        };
        string[] quick={@"\int",@"\sum",@"\sqrt",@"\infty",@"\pi",@"\partial"};
        Action<string[]> suggest=null;
        Action<string,string[]> select=(tex,options)=>{
            inkVersion++;inkTimer.Stop();
            if(parts!=null&&replace>=0&&replace<parts.Count){
                parts[replace].Tex=tex;
                corrections[parts[replace].Bounds]=tex;replace=-1;
                display(InkExpression.Format(parts));showParts();browse(false);return;
            }
            if(library.Visibility==Visibility.Visible&&source.Visibility==Visibility.Visible){
                int start=pred.SelectionStart,end=start+pred.SelectionLength;
                string before=InkExpression.Join(pred.Text.Substring(0,start),tex);
                pred.Text=InkExpression.Join(before,pred.Text.Substring(end));
                browse(false);pred.Focus();pred.CaretIndex=before.Length;return;
            }
            if(parts!=null||previous!=null||(library.Visibility==Visibility.Visible&&
                pred.Text!=prefix&&DisplaySymbol(pred.Text).Length>1))keepPart();
            previous=null;whole.Visibility=Visibility.Collapsed;
            parts=null;replace=-1;
            display(tex);
            state.Text="Selected";
            suggest(options);
            browse(false);
        };
        suggest=options=>{
            choices.Children.Clear();
            foreach(var tex in options){
                string symbol=DisplaySymbol(tex);
                bool active=pred.Text==InkExpression.Join(prefix,tex);
                var label=Txt(symbol,22,active?Dark:White);
                label.FontFamily=new FontFamily("Cambria Math");
                var button=Click(label,()=>select(tex,options),active?Purple:"#302B40",active?"#CEBCFF":"#49405E",32,0,tex);
                button.Width=44;
                choices.Children.Add(At(button,7));
            }
        };
        suggest(quick);
        var vocabulary=InkSymbols.Vocabulary();
        Action<string,Func<string,bool>> group=(name,test)=>{
            var entries=vocabulary.Where(test).ToArray();
            var row=new WrapPanel();
            foreach(var tex in entries){
                var label=Txt(DisplaySymbol(tex),22,White);
                label.FontFamily=new FontFamily("Cambria Math");
                var tile=Click(label,()=>select(tex,new[]{tex}.Concat(entries).Distinct().Take(6).ToArray()),"#322D44","#544969",34,0,tex);
                tile.Width=39;
                row.Children.Add(At(tile,0,0,4,4));
            }
            symbols.Children.Add(At(Columns(Align(Txt(name,13,Violet,true),LeftSide,VerticalAlignment.Top),row,94),3,6));
        };
        string operators="∫∬∭∮∂∑∏√∞∇";
        string sets="∈∉⊂⊃⊆⊇∪∩∅∀∃¬∧∨∴∵";
        string arrows="→←↔⇒⇐⇔↑↓↦";
        Func<string,bool> greek=t=>Regex.IsMatch(DisplaySymbol(t),@"^[\u0370-\u03ff]$");
        group("Calculus",t=>operators.Contains(DisplaySymbol(t)));
        group("Greek",greek);
        group("Sets & logic",t=>sets.Contains(DisplaySymbol(t)));
        group("Arrows",t=>arrows.Contains(DisplaySymbol(t)));
        group("Operators",t=>!greek(t)&&!(operators+sets+arrows).Contains(DisplaySymbol(t))&&!Char.IsLetterOrDigit(DisplaySymbol(t)[0]));
        group("Digits",t=>Char.IsDigit(t[0]));
        group("Variables",t=>Char.IsLetter(t[0]));
        Action submit=()=>{
            string value=pred.Text.Trim();
            if(MathKey(value).Length==0){Toast("Write or type an expression first");return;}
            Dismiss();filter=All;page=0;
            string next="math:"+DisplaySymbol(value);
            if(!String.IsNullOrWhiteSpace(words.Text))next+=" words:"+words.Text.Trim();
            if(search.Text==next)Rebuild();else search.Text=next;
        };
        var find=Btn("\uE721","Search gallery",submit,true);
        var copy=Btn("\uE8C8","Copy LaTeX",()=>Copy(pred.Text.Trim()));
        var nextPart=Click(Txt("+ Next part",14,Violet,true),()=>{},"#302B40","#49405E",39,12,
            "Keep this expression and start the next part on a fresh pad");
        nextPart.IsEnabled=false;
        find.IsEnabled=copy.IsEnabled=false;
        pred.TextChanged+=delegate{
            if(!setting){
                inkVersion++;inkTimer.Stop();prefix="";parts=null;previous=null;replace=-1;
                whole.Visibility=Visibility.Collapsed;choices.Children.Clear();state.Text="Edited expression";
            }
            render();
            copy.IsEnabled=find.IsEnabled=!String.IsNullOrWhiteSpace(pred.Text);
            nextPart.IsEnabled=find.IsEnabled&&prefix!=pred.Text;
            swap.Visibility=parts==null&&(pred.Text.Contains(@"\chi")||Regex.IsMatch(pred.Text,@"(?<![a-zA-Z\\])x(?![a-zA-Z])"))?Visibility.Visible:Visibility.Collapsed;
        };
        pred.KeyDown+=(o,e)=>{if(e.Key==Key.Return){e.Handled=true;submit();}};
        words.KeyDown+=(o,e)=>{if(e.Key==Key.Return){e.Handled=true;submit();}};
        var pen=Btn("\uEDFB","Pen",()=>pad.EditingMode=InkCanvasEditingMode.Ink,true);
        var erase=Btn("\uE75C","Eraser",()=>pad.EditingMode=InkCanvasEditingMode.EraseByStroke);
        Action updateTools=()=>{
            bool drawing=pad.EditingMode==InkCanvasEditingMode.Ink;
            pen.Background=B(drawing?"#D1B9FF":"#9486B4");
            erase.Background=B(drawing?"#272534":"#625186");
        };
        pad.EditingModeChanged+=delegate{updateTools();};
        var history=new Stack<StrokeCollection>();
        var redo=new Stack<StrokeCollection>();
        var last=new StrokeCollection();
        bool restoring=false;
        Action<Stack<StrokeCollection>,Stack<StrokeCollection>> restore=(from,to)=>{
            if(from.Count==0)return;
            to.Push(last.Clone());restoring=true;
            pad.Strokes.Clear();pad.Strokes.Add(from.Pop());restoring=false;last=pad.Strokes.Clone();
        };
        var undo=Tool("\uE7A7",()=>restore(history,redo),"Undo");
        var again=Tool("\uE7A6",()=>restore(redo,history),"Redo");
        bool checkSymbols=false;
        bool forceModel=false;
        Action restart=()=>{
            inkVersion++;inkTimer.Stop();
            previous=null;wholeLabel.Text="Read whole";
            if(pad.Strokes.Count==0)corrections.Clear();
            parts=null;replace=-1;forceModel=false;whole.Visibility=Visibility.Collapsed;
            empty.Visibility=pad.Strokes.Count==0?Visibility.Visible:Visibility.Collapsed;
            display("");
            nextPart.IsEnabled=false;
            choices.Children.Clear();
            if(pad.Strokes.Count>0){
                copy.IsEnabled=find.IsEnabled=false;
                state.Text="Waiting for a pause…";checkSymbols=true;
                inkTimer.Interval=TimeSpan.FromMilliseconds(180);inkTimer.Start();
            }else{state.Text=prefix.Length>0?"Next part":"Quick symbols";suggest(quick);}
        };
        pad.Strokes.StrokesChanged+=delegate{
            if(!restoring){history.Push(last);redo.Clear();last=pad.Strokes.Clone();}
            restart();
        };
        keepPart=()=>{
            prefix=pred.Text.Trim();
            restoring=true;pad.Strokes.Clear();restoring=false;
            history.Clear();redo.Clear();last=pad.Strokes.Clone();
            pad.EditingMode=InkCanvasEditingMode.Ink;restart();browse(false);
        };
        nextPart.Click+=delegate{keepPart();};
        whole.Click+=delegate{
            if(previous!=null){
                parts=previous;previous=null;wholeLabel.Text="Read whole";
                display(InkExpression.Format(parts));showParts();browse(false);return;
            }
            inkVersion++;inkTimer.Stop();checkSymbols=false;forceModel=true;
            inkTimer.Interval=TimeSpan.FromMilliseconds(30);inkTimer.Start();
        };
        var clear=Click(Txt("Clear",14,Dim,true),()=>{prefix="";pad.Strokes.Clear();pad.EditingMode=InkCanvasEditingMode.Ink;restart();});
        Action openBoxes=()=>{
            if(inkTimer.IsEnabled||inkBusy&&String.IsNullOrEmpty(pred.Text)){Toast("Finish reading the drawing first");return;}
            EditBoxes(pred.Text,value=>{
                inkVersion++;inkTimer.Stop();pred.Text=value;
                keepPart();state.Text="Edited equation";
            });
        };
        var boxes=Click(Txt("Edit boxes",13,Violet,true),openBoxes,"#302B40","#49405E",32,10);
        preview.Cursor=Cursors.Hand;preview.ToolTip="Edit equation in boxes";
        preview.MouseLeftButtonUp+=(o,e)=>{e.Handled=true;openBoxes();};
        inkHandler=async (o,e)=>{
            if(!inkOpen||pad.IsMouseCaptured||pad.IsStylusCaptured)return;
            if(checkSymbols){
                checkSymbols=false;
                var ranked=InkSymbols.Rank(pad.Strokes);
                bool separateStrokes=ranked.Length>0&&ranked[0].Error<.07&&
                    new[]{@"\parallel",@"\iint",@"\iiint",@"\therefore",@"\because"}.Contains(ranked[0].Tex);
                var reading=separateStrokes?null:InkExpression.Read(pad.Strokes);
                if(reading!=null&&reading.All(p=>p.Candidates[0].Error<.10)){
                    inkTimer.Stop();
                    foreach(var p in reading){
                        string correction;
                        if(corrections.TryGetValue(p.Bounds,out correction))p.Tex=correction;
                    }
                    parts=reading;display(InkExpression.Format(parts));showParts();
                    whole.Visibility=RapidReader.Ink.Installed?Visibility.Visible:Visibility.Collapsed;
                    return;
                }
                if(ranked.Length>0){
                    var first=ranked[0];
                    var options=InkSymbols.Suggestions(ranked);
                    if(first.Error<.087){
                        inkTimer.Stop();
                        display(first.Tex);
                        state.Text="Suggestions";
                        suggest(options);
                        return;
                    }
                    if(options.Length>0)suggest(options);
                }
                inkTimer.Interval=TimeSpan.FromMilliseconds(540);
                return;
            }
            if(inkBusy)return;
            inkTimer.Stop();
            int version=inkVersion;
            bool requested=forceModel;forceModel=false;
            var image=InkImage(pad.Strokes);
            if(image==null){state.Text="Try a larger expression.";return;}
            if(!RapidReader.Ink.Installed){state.Text="Equation model unavailable. Use Edit LaTeX.";return;}
            inkBusy=true;state.Text="Reading handwriting on this PC…";
            try{
                RapidReader.Ink.Retry();
                string result=await Task.Run(()=>RapidReader.Ink.Read(image));
                if(!inkOpen||inkVersion!=version)return;
                if(String.IsNullOrWhiteSpace(result)){state.Text=requested?"Kept original":"Couldn’t read that. Redraw or use Edit LaTeX.";return;}
                result=Regex.Replace(result,@"\\(?:textsc|mathrm|mathit|mathbf)\{([a-zA-Z0-9+\-= ]+)\}","$1");
                result=Regex.Replace(result,@"\\chi(?![A-Za-z])","x");
                result=Regex.Replace(result,@"^\\(?:overbrace|underbrace|overline|underline)\s*\{\s*(\\(?:i{1,3}nt|oint|sum|prod))\s*\}$","$1");
                if(requested){
                    previous=parts;wholeLabel.Text="Restore parts";choices.Children.Clear();
                }else whole.Visibility=Visibility.Collapsed;
                parts=null;replace=-1;
                display(result);
                state.Text=choices.Children.Count>0?"Other choices":"Recognized equation";
            }finally{inkBusy=false;if(!inkOpen)RapidReader.Ink.Stop();}
        };
        inkTimer.Tick+=inkHandler;
        pen.Click+=delegate{browse(false);};erase.Click+=delegate{browse(false);};clear.Click+=delegate{browse(false);};
        var tools=Columns(Stack(true,pen,At(erase,8),At(browseButton,8),At(nextPart,8)),Stack(true,undo,again,At(clear,7)),0,true);
        var footer=Columns(At(wordBox,0,0,10),Stack(true,copy,At(find,9)),0,true);
        var content=Stack(false,tools,At(Layers(white,library),0,12,0,9),Columns(Columns(At(state,0,0,7),choiceScroll,0),Stack(true,whole,swap,At(boxes,5),edit),0,true),At(preview,0,5),source,At(footer,0,16));
        Modal("Draw math to search  ·  Experimental",content,740);
        if(search.Text.StartsWith("math:",StringComparison.OrdinalIgnoreCase)){
            var query=search.Text.Substring(5);
            int at=query.IndexOf(" words:",StringComparison.OrdinalIgnoreCase);
            if(at>=0){words.Text=query.Substring(at+7);query=query.Substring(0,at);}
            if(!String.IsNullOrWhiteSpace(query)){
                pred.Text=query;state.Text="Current search";
            }
        }
        pad.Focus();
    }
}
