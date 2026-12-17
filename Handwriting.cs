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
        string s=Regex.Replace(value??"",@"\\(?:left|right|displaystyle|textstyle|quad|qquad)\b|\\[!,;: ]","");
        s=Regex.Replace(s,@"\\(?:intop|smallint|varint|intopnolimits)(?![a-zA-Z])","∫");
        s=Regex.Replace(s,@"\\(?:limits|nolimits)(?![a-zA-Z])","");
        s=Regex.Replace(s,@"\\(?:textsc|mathrm|mathit|mathbf|text|operatorname\*?)\s*\{([^{}]*)\}","$1");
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
        key=Regex.Replace(key,@"\\[dt]?frac\s*\{((?:[^{}]|\{[^{}]*\})+)\}\s*\{((?:[^{}]|\{[^{}]*\})+)\}","($1)/($2)");
        key=Regex.Replace(key,@"[\s{}$]","");
        if(key=="×"||key=="·"||key=="*")return "×";
        key=Regex.Replace(key,@"[×·*]","");
        return Regex.Replace(key,@"\(([A-Za-z0-9]+)\)","$1");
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
        Action<bool> browse=open=>{
            library.Visibility=open?Visibility.Visible:Visibility.Collapsed;
            toggleLabel.Text=open?"Back to pen":"Symbols";
            if(!open)pad.Focus();
        };
        var browseButton=Click(Stack(true,At(Txt("Ω",17,Violet),0,0,7),toggleLabel),
            ()=>browse(library.Visibility!=Visibility.Visible),"#302B40","#49405E",39,13);
        var state=Txt("Quick symbols",13,Dim);
        var choices=Stack(true);
        var pred=Input("",16);pred.FontFamily=new FontFamily("Consolas");pred.Height=24;
        var source=At(Field(pred),0,9);source.Visibility=Visibility.Collapsed;
        var editLabel=Txt("Edit LaTeX",13,Violet,true);
        var edit=Click(Stack(true,At(Icon("\uE70F",Violet,13),0,0,7),editLabel),()=>{
            bool open=source.Visibility!=Visibility.Visible;
            source.Visibility=open?Visibility.Visible:Visibility.Collapsed;
            editLabel.Text=open?"Hide LaTeX":"Edit LaTeX";
            if(open){pred.Focus();pred.SelectAll();pred.BringIntoView();}else pad.Focus();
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
        string[] quick={@"\int",@"\sum",@"\sqrt",@"\infty",@"\pi",@"\partial"};
        Action<string[]> suggest=null;
        Action<string,string[]> select=(tex,options)=>{
            inkVersion++;inkTimer.Stop();
            setting=true;pred.Text=tex;setting=false;
            state.Text="Selected";
            suggest(options);
            browse(false);
        };
        suggest=options=>{
            choices.Children.Clear();
            foreach(var tex in options){
                string symbol=DisplaySymbol(tex);
                bool active=pred.Text==tex;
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
            if(search.Text==next)Rebuild();else search.Text=next;
        };
        var find=Btn("\uE721","Search gallery",submit,true);
        var copy=Btn("\uE8C8","Copy LaTeX",()=>Copy(pred.Text.Trim()));
        find.IsEnabled=copy.IsEnabled=false;
        pred.TextChanged+=delegate{
            if(!setting){inkVersion++;inkTimer.Stop();choices.Children.Clear();state.Text="Edited expression";}
            render();
            copy.IsEnabled=find.IsEnabled=!String.IsNullOrWhiteSpace(pred.Text);
            swap.Visibility=pred.Text.Contains(@"\chi")||Regex.IsMatch(pred.Text,@"(?<![a-zA-Z\\])x(?![a-zA-Z])")?Visibility.Visible:Visibility.Collapsed;
        };
        pred.KeyDown+=(o,e)=>{if(e.Key==Key.Return){e.Handled=true;submit();}};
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
        Action restart=()=>{
            inkVersion++;inkTimer.Stop();
            empty.Visibility=pad.Strokes.Count==0?Visibility.Visible:Visibility.Collapsed;
            setting=true;pred.Clear();setting=false;
            choices.Children.Clear();
            if(pad.Strokes.Count>0){
                state.Text="Waiting for a pause…";checkSymbols=true;
                inkTimer.Interval=TimeSpan.FromMilliseconds(180);inkTimer.Start();
            }else{state.Text="Quick symbols";suggest(quick);}
        };
        pad.Strokes.StrokesChanged+=delegate{
            if(!restoring){history.Push(last);redo.Clear();last=pad.Strokes.Clone();}
            restart();
        };
        var clear=Click(Txt("Clear",14,Dim,true),()=>{pad.Strokes.Clear();pad.EditingMode=InkCanvasEditingMode.Ink;restart();});
        inkHandler=async (o,e)=>{
            if(!inkOpen||pad.IsMouseCaptured||pad.IsStylusCaptured)return;
            if(checkSymbols){
                checkSymbols=false;
                var ranked=InkSymbols.Rank(pad.Strokes);
                if(ranked.Length>0){
                    var first=ranked[0];
                    var options=InkSymbols.Suggestions(ranked);
                    if(first.Error<.087){
                        inkTimer.Stop();
                        setting=true;pred.Text=first.Tex;setting=false;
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
            var image=InkImage(pad.Strokes);
            if(image==null){state.Text="Try a larger expression.";return;}
            if(!RapidReader.Ink.Installed){state.Text="Equation model unavailable. Use Edit LaTeX.";return;}
            inkBusy=true;state.Text="Reading handwriting on this PC…";
            try{
                RapidReader.Ink.Retry();
                string result=await Task.Run(()=>RapidReader.Ink.Read(image));
                if(!inkOpen||inkVersion!=version)return;
                if(String.IsNullOrWhiteSpace(result)){state.Text="Couldn’t read that. Redraw or use Edit LaTeX.";return;}
                result=Regex.Replace(result,@"\\(?:textsc|mathrm|mathit|mathbf)\{([a-zA-Z0-9+\-= ]+)\}","$1");
                result=Regex.Replace(result,@"\\chi(?![A-Za-z])","x");
                result=Regex.Replace(result,@"^\\(?:overbrace|underbrace|overline|underline)\s*\{\s*(\\(?:i{1,3}nt|oint|sum|prod))\s*\}$","$1");
                setting=true;pred.Text=result;setting=false;
                state.Text=choices.Children.Count>0?"Other choices":"Recognized equation";
            }finally{inkBusy=false;if(!inkOpen)RapidReader.Ink.Stop();}
        };
        inkTimer.Tick+=inkHandler;
        pen.Click+=delegate{browse(false);};erase.Click+=delegate{browse(false);};clear.Click+=delegate{browse(false);};
        var tools=Columns(Stack(true,pen,At(erase,8),At(browseButton,8)),Stack(true,undo,again,At(clear,7)),0,true);
        var footer=Columns(At(Txt(MathProgress(),12,Dim),0,0,8),Stack(true,copy,At(find,9)),0,true);
        var content=Stack(false,tools,At(Layers(white,library),0,12,0,9),Columns(Columns(At(state,0,0,7),choices,0),Stack(true,swap,edit),0,true),At(preview,0,5),source,At(footer,0,16));
        Modal("Draw math to search",content,740);
        pad.Focus();
    }
}
