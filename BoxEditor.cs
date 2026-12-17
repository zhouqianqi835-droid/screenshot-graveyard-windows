using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

partial class Graveyard {
    Border boxLayer;
    Action cancelBoxes;
    // Retain only structural roles during this window's lifetime, never
    // expressions, values, file names, or drawing samples.
    readonly Dictionary<string,string> lastBoxRole=new Dictionary<string,string>();
    static string BoxStructure(TexBoxes.Node n){
        for(;n!=null;n=n.Parent){
            if(n.Kind=="large"||n.Kind=="root"||n.Kind=="fraction")return n.Kind=="large"?n.Name:n.Kind;
            if(n.Name=="Integration variable"||n.Name=="Integrand")return "Integral";
        }
        return null;
    }
    TexBoxes.Node FirstBox(TexBoxes tree){
        var fields=tree.Nodes.Where(n=>n.Leaf&&n.Kind!="space"&&n.Kind!="differential").ToList();
        var blank=fields.FirstOrDefault(n=>n.Start==n.End&&n.Insert==null);
        if(blank!=null)return blank;
        foreach(var n in fields){
            string kind=BoxStructure(n),role;
            if(kind!=null&&lastBoxRole.TryGetValue(kind,out role)&&role==BoxName(n))return n;
        }
        return fields.FirstOrDefault(n=>BoxName(n)=="Lower limit")??fields.FirstOrDefault()??tree.Root;
    }

    static string BoxLabel(string tex){
        var symbol=DisplaySymbol(tex);
        if(symbol!=tex||!tex.StartsWith("\\"))return symbol;
        string alias;
        return Aliases.TryGetValue(tex.Substring(1),out alias)?alias:tex.Substring(1);
    }
    // Draw editable hit targets separately from the exact, typeset preview.
    sealed class BoxDiagram {
        internal TexBoxes Tree;
        internal TexBoxes.Node Active;
        internal TextBox Field;
        internal Action<TexBoxes.Node> Pick;
        internal FrameworkElement Selected;
        internal FrameworkElement Draw(TexBoxes.Node node,int level=0){
            double size=Math.Max(16,25-level*3);
            var items=node.Items;
            if(node.Kind=="space")return new Border{Width=2};
            if(node.Kind=="differential"){
                var d=Txt("d",size,White);
                d.FontFamily=new FontFamily("Cambria Math");d.FontStyle=FontStyles.Italic;
                return At(d,9,0,3);
            }
            bool selected=node==Active;
            if(selected){
                Field.FontSize=Math.Max(18,size);
                Field.MinWidth=36;
                Field.MaxWidth=560;
                Field.Height=double.NaN;
                Field.FontFamily=new FontFamily("Cambria Math");
                Field.TextAlignment=TextAlignment.Center;
                Field.Foreground=B("#152643");
                Field.CaretBrush=B("#20233A");
                Field.SelectionBrush=B("#659CD9");
                var active=Box(Field,"#C5EBFF",5,"#64B9F1");
                active.VerticalAlignment=VerticalAlignment.Center;
                active.Padding=Pad(4,4);active.Margin=Pad(3,2);
                Selected=active;return active;
            }
            if(node.Kind=="large"){
                var sign=Draw(items[0],level);
                if(items.Count==2)return Align(Stack(false,sign,Align(Draw(items[1],level+1),CenterX)),CenterX);
                var limits=Stack(false,Align(Draw(items[2],level+1),CenterX),new Border{Height=18},Align(Draw(items[1],level+1),CenterX));
                return Align(At(Stack(true,sign,limits),0,0,8),CenterX);
            }
            if(node.Kind=="power"||node.Kind=="sub"){
                var child=Draw(items[0],level+1);
                var gap=new Border{Height=size*1.15};
                return Align(node.Kind=="power"?Stack(false,child,gap):Stack(false,gap,child),CenterX);
            }
            FrameworkElement visual;
            if(node.Leaf){
                string value=node.Value(Tree.Source);
                bool big=node.Parent!=null&&node.Parent.Kind=="large"&&node==node.Parent.Items[0];
                var label=Txt(value.Length==0?" ":BoxLabel(value),big&&value!=@"\lim"?size*2.25:size,White);
                label.FontFamily=new FontFamily("Cambria Math");
                label.TextAlignment=TextAlignment.Center;
                if(value.Length==1&&Char.IsLetter(value[0]))label.FontStyle=FontStyles.Italic;
                visual=label;
            }else if(node.Kind=="fraction"){
                var bar=At(Box(null,"#DFD4FF",1),2,3,2,3);bar.Height=2;
                visual=Stack(false,Align(Draw(items[0],level+1),CenterX),bar,Align(Draw(items[1],level+1),CenterX));
            }else if(node.Kind=="root"){
                var radical=Txt("√",size*1.6,White);
                radical.FontFamily=new FontFamily("Cambria Math");
                var body=Box(Draw(items.Last(),level+1),"Transparent",0,"#DFD4FF");
                body.BorderThickness=new Thickness(0,2,0,0);
                var row=Stack(true,radical,body);
                if(items.Count==2)row.Children.Insert(0,Align(Draw(items[0],level+2),CenterX,VerticalAlignment.Top));
                visual=row;
            }else{
                var row=Stack(true);
                foreach(var child in items)row.Children.Add(Draw(child,level));
                if(node==Tree.Root||items.Count==1)return row;
                visual=row;
            }
            bool blank=node.Start==node.End;
            string normal=blank?"#FFF0AC":node.Leaf?"#302B43":"#1D1A2C";
            string edge=blank?"#ECD16C":node.Leaf?"#655A80":"#39324F";
            var frame=Box(visual,normal,5,edge);
            frame.Padding=node.Leaf?Pad(7,3):Pad(4,4);
            frame.Margin=Pad(2,1);
            frame.MinWidth=node.Leaf?size+7:0;
            frame.Cursor=Cursors.Hand;
            frame.VerticalAlignment=VerticalAlignment.Center;
            frame.ToolTip=BoxName(node);
            frame.MouseEnter+=delegate{frame.BorderBrush=B("#BDABFF");};
            frame.MouseLeave+=delegate{frame.BorderBrush=B(edge);};
            frame.MouseLeftButtonDown+=(o,e)=>{
                if(e.Handled)return;
                e.Handled=true;Pick(node);
            };
            return frame;
        }
    }
    static TexBoxes.Node Enclosing(TexBoxes.Node node){
        var parent=node.Parent;
        while(parent!=null&&(parent.Kind=="power"||parent.Kind=="sub"||
            (parent.Start==node.Start&&parent.End==node.End)))parent=parent.Parent;
        return parent;
    }
    static string BoxName(TexBoxes.Node node){
        if(node.Parent!=null&&node.Parent.Items.Count==1&&node.Parent.Name!="Script"&&node.Parent.Name!="Expression"&&node.Parent.Kind!="root")
            return node.Parent.Name;
        return node.Name;
    }
    static FrameworkElement BoxPreview(string value){
        var geo=Typeset(value);
        if(geo==null)return Align(Txt(value.Length==0?"Your equation will appear here":"Preview unavailable for this expression",14,Dim),CenterX);
        var drawing=new DrawingGroup{Transform=new ScaleTransform(1.35,1.35)};
        drawing.Children.Add(new GeometryDrawing(B("#F2EBFF"),null,geo));
        return new Image{Source=new DrawingImage(drawing),Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly};
    }
    void EditBoxes(string original,Action<string> save,string applyLabel="Apply changes"){
        if(boxLayer!=null||overlay==null)return;
        var underlying=overlay;
        var oldFocus=Keyboard.FocusedElement;
        string draft=original??"";
        if(draft==@"\int"||draft=="∫")draft=@"\int_{}^{}{}\,d{}";
        if(draft==@"\sum"||draft=="∑")draft=@"\sum_{}^{}{}";
        if(draft==@"\prod"||draft=="∏")draft=@"\prod_{}^{}{}";
        if(draft==@"\sqrt"||draft=="√")draft=@"\sqrt{}";
        var tree=new TexBoxes(draft);
        var baseline=tree;
        var selected=tree.Root;
        var undo=new Stack<string>();var redo=new Stack<string>();
        bool loading=false,started=false;
        string lastKind=null,lastRole=null;
        var name=Txt("Expression",14,Violet,true);
        var field=Input("",18);field.FontFamily=new FontFamily("Consolas");field.Height=30;
        field.MaxLength=1200;field.IsUndoEnabled=false;
        var board=new ScrollViewer{HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility=ScrollBarVisibility.Auto,MinHeight=118,MaxHeight=205,Padding=Pad(12,14)};
        var preview=Box(null,"#211C32",10,"#39304F");preview.Height=94;preview.Padding=Pad(12,8);
        var message=Txt("",13,Dim);
        Action close=()=>{
            root.Children.Remove(boxLayer);boxLayer=null;cancelBoxes=null;
            underlying.IsEnabled=true;
            if(oldFocus!=null)Keyboard.Focus(oldFocus);
        };
        cancelBoxes=close;
        var apply=Btn("\uE73E",applyLabel,()=>{
            if(draft!=original)save(draft);
            if(lastKind!=null)lastBoxRole[lastKind]=lastRole;
            close();
        },true);
        Action<TexBoxes.Node> pick=null;
        Action draw=null;
        Func<TexBoxes.Node,TexBoxes.Node> resolve=node=>{
            if(tree==baseline)return node;
            int start=node.Start;
            if(node.Parent!=null&&node.Parent.Kind=="large"&&node!=node.Parent.Items[0]){
                int pos=node.Parent.Start;
                if(pos>=selected.End&&node!=selected)pos+=draft.Length-baseline.Source.Length;
                var owner=tree.Nodes.FirstOrDefault(n=>n.Kind=="large"&&n.Start==pos);
                if(owner!=null){
                    var slot=owner.Items.FirstOrDefault(n=>n.Name==node.Name);
                    if(slot!=null)return slot.Walk().FirstOrDefault(n=>n.Leaf&&n.Kind!="space")??slot;
                }
            }
            if(node.Start>=selected.End&&node!=selected)start+=draft.Length-baseline.Source.Length;
            return tree.Nodes.FirstOrDefault(n=>n.Start==start&&n.Name==node.Name&&n.Kind==node.Kind)
                ??tree.Nodes.LastOrDefault(n=>n.Start==start&&n.Kind!="space")??tree.Root;
        };
        Action<int> step=direction=>{
            var leaves=tree.Nodes.Where(n=>n.Leaf&&n.Kind!="space"&&n.Kind!="differential").ToList();
            if(leaves.Count==0)return;
            int current=leaves.IndexOf(resolve(selected));
            if(current>=0){pick(leaves[(current+direction+leaves.Count)%leaves.Count]);return;}
            var target=direction>0?leaves.FirstOrDefault(n=>n.Start>=selected.End+draft.Length-baseline.Source.Length)
                :leaves.LastOrDefault(n=>n.End<=selected.Start);
            pick(target??(direction>0?leaves.First():leaves.Last()));
        };
        var parent=Click(Txt("Select parent",13,Violet,true),()=>{
            pick(Enclosing(resolve(selected))??tree.Root);
        },"#302A43","#453761",32,11);
        var back=Tool("\uE7A7",()=>{},"Undo edit (Ctrl+Z)");
        var forward=Tool("\uE7A6",()=>{},"Redo edit (Ctrl+Y)");
        draw=()=>{
            name.Text=BoxName(selected);
            parent.IsEnabled=selected.Parent!=null;
            preview.Child=BoxPreview(draft);
            back.IsEnabled=undo.Count>0;forward.IsEnabled=redo.Count>0;
            bool missing=tree.Nodes.Any(n=>n.Leaf&&n.Insert==null&&n!=tree.Root&&n.Start==n.End);
            apply.IsEnabled=tree.Valid&&!missing&&!String.IsNullOrWhiteSpace(draft)&&draft!=original;
            message.Text=!tree.Valid?"Check the braces and missing arguments.":draft.Length==0?"Type or paste an expression.":missing?"Fill the empty boxes. Tab moves between them.":"Tab moves between boxes.";
        };
        pick=node=>{
            selected=node;baseline=tree;started=false;
            loading=true;field.Text=node.Value(draft);loading=false;
            var container=field.Parent as Border;
            if(container!=null)container.Child=null;
            var diagram=new BoxDiagram{Tree=tree,Pick=n=>pick(resolve(n)),Active=node,Field=field};
            board.Content=Align(diagram.Draw(tree.Root),CenterX);
            draw();board.UpdateLayout();field.Focus();field.SelectAll();field.BringIntoView();
            if(!field.IsKeyboardFocused)Dispatcher.BeginInvoke(new Action(()=>{
                if(boxLayer!=null&&field.IsVisible){field.Focus();field.SelectAll();field.BringIntoView();}
            }),System.Windows.Threading.DispatcherPriority.Input);
        };
        Action<string> change=text=>{
            if(text==draft)return;
            if(!started)undo.Push(draft);
            string role=BoxName(selected);
            if(new[]{"Upper limit","Lower limit","Integration variable","Integrand","Numerator","Denominator","Radicand","Root index"}.Contains(role)){
                lastKind=BoxStructure(selected);lastRole=role;
            }
            redo.Clear();started=true;
            draft=text;tree=new TexBoxes(draft);draw();
        };
        field.TextChanged+=delegate{
            if(!loading)change(selected.Replace(baseline.Source,field.Text));
        };
        Action<Stack<string>,Stack<string>> restore=(from,to)=>{
            if(from.Count==0)return;
            to.Push(draft);draft=from.Pop();tree=new TexBoxes(draft);lastKind=null;pick(FirstBox(tree));
        };
        back.Click+=delegate{restore(undo,redo);};
        forward.Click+=delegate{restore(redo,undo);};
        field.PreviewKeyDown+=(o,e)=>{
            if(e.Key==Key.Tab){step(Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)?-1:1);e.Handled=true;}
            else if(e.Key==Key.Enter){step(1);e.Handled=true;}
            else if(Keyboard.Modifiers==ModifierKeys.Control&&(e.Key==Key.Z||e.Key==Key.Y)){
                if(e.Key==Key.Z)restore(undo,redo);else restore(redo,undo);
                e.Handled=true;
            }
        };
        var tools=Stack(true);
        Action<string,string,string> template=(label,pattern,hint)=>{
            var glyph=Txt(label,20,White);
            glyph.FontFamily=new FontFamily("Cambria Math");
            var button=Click(glyph,()=>{
                string value=field.Text;
                string replacement=pattern.Replace("#",value);
                started=false;
                change(selected.Replace(baseline.Source,replacement));
                int at=selected.Start;
                var slots=tree.Nodes.Where(n=>n.Start>=at&&n.End<=at+replacement.Length+2&&n.Leaf&&n.Kind!="space").ToList();
                pick(slots.FirstOrDefault(n=>n.Start==n.End)??slots.LastOrDefault()??tree.Root);
            },"#2C273D","#44395C",36,12,hint);
            tools.Children.Add(At(button,0,0,6));
        };
        template("a ⁄ b",@"\frac{#}{}","Put selection over a denominator");
        template("√x",@"\sqrt{#}","Square root");
        template("xⁿ","{#}^{}","Add an exponent");
        template("xₙ","{#}_{}","Add a subscript");
        template("(x)","(#)","Add parentheses");
        template("∫",@"\int_{}^{}{#}\,d{}","Integral with limits, integrand and variable");
        template("∑",@"\sum_{}^{}{#}","Add a sum with limits");
        template("∏",@"\prod_{}^{}{#}","Add a product with limits");
        template("lim",@"\lim_{}{#}","Add a limit");
        foreach(string symbol in new[]{"π","θ","∞","±"}){
            var text=Txt(symbol,20,White);text.FontFamily=new FontFamily("Cambria Math");
            string command="\\"+Symbols.First(s=>s.Value==symbol).Key;
            tools.Children.Add(At(Click(text,()=>{
                int start=field.SelectionStart;
                string left=InkExpression.Join(field.Text.Substring(0,start),command);
                field.Text=InkExpression.Join(left,field.Text.Substring(start+field.SelectionLength));
                field.Focus();field.CaretIndex=left.Length;
            },"#2C273D","#44395C",36,12,command),0,0,6));
        }
        var paste=Click(Stack(true,At(Icon("\uE77F",Violet,14),0,0,7),Txt("Paste LaTeX",13,Violet,true)),()=>{
            if(!Clipboard.ContainsText()){message.Text="Copy an equation first.";return;}
            string pasted=Clipboard.GetText().Trim().Replace("\r"," ").Replace("\n"," ");
            if(pasted.Length==0||pasted.Length>1200){message.Text="Paste one equation of up to 1,200 characters.";return;}
            started=false;change(pasted);pick(FirstBox(tree));
        },"Transparent","#302A43",32,10,"Replace the entire draft with a copied equation");
        var title=Columns(Txt("Edit equation",22,White,true),Stack(true,At(paste,0,0,10),back,forward,At(Tool("\uE8BB",close,"Cancel (Esc)"),12)),0,true);
        var all=Click(Txt("Whole equation",13,Violet,true),()=>pick(tree.Root),"Transparent","#302A43",32,10);
        var chooser=Columns(name,Stack(true,parent,At(all,4),Tool("\uE76B",()=>step(-1),"Previous box"),Tool("\uE76C",()=>step(1),"Next box")),0,true);
        var body=Stack(false,At(Txt("Click a box to type in it. Use the toolbar to wrap your selection.",14,Dim),0,6,0,16),
            tools,At(Box(board,"#100F1B",10,"#39304F"),0,12,0,10),At(chooser,0,0,0,14),
            At(Txt("Preview",13,Dim,true),0,0,0,6),preview);
        var footer=Columns(message,Stack(true,Click(Txt("Cancel",14,White),close),At(apply,8)),0,true);
        var panel=Box(Dock(title,At(footer,0,17),Scroll(body)),PanelBg,16,"#48405F");
        panel.Width=774;panel.MaxHeight=Math.Max(390,(ActualHeight>0?ActualHeight:Height)-78);panel.Padding=Pad(24,20);
        boxLayer=At(Box(Align(panel,CenterX),"#D50A0812",0),0,40);
        KeyboardNavigation.SetTabNavigation(boxLayer,KeyboardNavigationMode.Cycle);
        underlying.IsEnabled=false;root.Children.Add(boxLayer);
        pick(FirstBox(tree));
    }
    // Edit the line under the caret without changing its neighbours or line endings.
    void EditEquationLine(TextBox source,Action<string> save,string action="Apply changes",bool copy=false){
        string value=source.Text;
        int at=Math.Min(source.SelectionStart,value.Length);
        int start=at==0?0:value.LastIndexOf('\n',at-1)+1;
        int end=value.IndexOf('\n',at);
        if(end<0)end=value.Length;
        if(end>start&&value[end-1]=='\r')end--;
        string line=value.Substring(start,end-start);
        if(String.IsNullOrWhiteSpace(line)){Toast("Choose a line with an equation first");return;}
        EditBoxes(line,result=>save(copy?result:value.Substring(0,start)+result+value.Substring(end)),action);
    }
    Button EditLineButton(TextBox source,Action<string> save,bool copy=false){
        return Click(Stack(true,At(Icon("\uE70F",Violet,13),0,0,7),Txt(copy?"Edit a copy in boxes":"Edit line in boxes",13,Violet,true)),
            ()=>EditEquationLine(source,save,copy?"Save a copy":"Apply changes",copy),
            "Transparent","#302A43",32,8,"Click a line in the field, then edit that equation");
    }
}
