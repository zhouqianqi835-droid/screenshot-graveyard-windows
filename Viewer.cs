using System;
using System.Linq;
using System.IO;
using System.Text.RegularExpressions;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Input;
using System.Threading.Tasks;

partial class Graveyard {
    void Copy(string value){if(!String.IsNullOrEmpty(value)){Clipboard.SetText(value);Toast("Copied to clipboard");}}
    void Move(int delta){
        if(results.Count==0)return;
        int i=results.IndexOf(current);
        ShowShot(results[(i+delta+results.Count)%results.Count]);
    }
    bool choosingAlbum;
    void Remove(Shot s){
        if(busy){Toast("Wait until scanning finishes");return;}
        if(MessageBox.Show(this,"Hide this picture from the gallery? You can show it again in Settings.","Hide picture",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
        visible.Remove(s);db.Hidden.Add(s.FileName);db.Save();Dismiss();Toast("Picture hidden");
    }
    void ShowShot(Shot s,bool showWindows=false){
        LeaveMath();
        if(current!=null)db.Save();
        current=s;choosingAlbum=false;
        int n=results.IndexOf(s);
        var back=Tool("\uE76B",()=>Move(-1),"Previous (Left arrow)");
        var next=Tool("\uE76C",()=>Move(1),"Next (Right arrow)");
        var pos=Stack(true,back,At(Txt(n<0?"—":(n+1)+" / "+results.Count,13,Dim),7,0,7),next);
        var tools=Stack(true,Tool(s.Star?"\uEB52":"\uEB51",()=>Star(s),"Favorite (F)",s.Star?"#FF90B3":Dim),
            Tool("\uE8B7",()=>Process.Start("explorer.exe","/select,\""+s.FileName+"\""),"Show in File Explorer"),
            Tool("\uED1A",()=>Remove(s),"Hide picture"),At(Tool("\uE8BB",Dismiss,"Close (Esc)"),16));
        var head=At(Columns(pos,Columns(At(Txt(s.Title,15,White,true),16,0,12),tools,0,true),0),14,10,15,12);
        var picture=new Image{Stretch=Stretch.Uniform};
        var scroll=Scroll(picture);scroll.VerticalScrollBarVisibility=ScrollBarVisibility.Disabled;
        var label=Txt("Fit",13,Dim);double zoom=0;
        Action<double> setZoom=z=>{
            if(s.Pending)return;
            zoom=z;bool fit=z==0;
            scroll.HorizontalScrollBarVisibility=scroll.VerticalScrollBarVisibility=fit?ScrollBarVisibility.Disabled:ScrollBarVisibility.Auto;
            picture.Width=fit?Double.NaN:s.W*z;picture.Height=fit?Double.NaN:s.H*z;
            label.Text=fit?"Fit":(100*z).ToString("0")+"%";
        };
        var zoomBar=Align(Stack(true,Tool("\uE71F",()=>setZoom(zoom<=.5?0:zoom/2),"Zoom out"),At(label,9,0,9),
            Tool("\uE8A3",()=>setZoom(zoom==0?1:Math.Min(4,zoom*2)),"Zoom in"),
            Tool("\uE9A6",()=>setZoom(0),"Fit image"),
            At(Txt((s.Pending?"":s.W+" × "+s.H+"    ·    ")+(s.Size/1024.0).ToString("N0")+" KB",13,Dim),13)),CenterX);
        var canvas=Box(Dock(null,At(zoomBar,0,8,0,10),At(scroll,14,14,14)),"#0D0C13",10);
        var list=Stack(false,Txt(s.Date.ToString("MMMM d, yyyy   •   h:mm tt"),13,Dim));
        var math=Btn("\uE7F1","Read equation   ·   M",()=>OpenMath(s),true);
        math.ToolTip="Draw a box around one equation to convert it to LaTeX";
        list.Children.Add(At(math,0,12));
        if(!String.IsNullOrWhiteSpace(s.FoundMath)){
            list.Children.Add(At(Columns(Txt("Detected equations",14,Violet,true),Tool("\uE8C8",()=>Copy(s.FoundMath),"Copy detected LaTeX"),0,true),0,8));
            var detected=Input(s.FoundMath,13);
            detected.IsReadOnly=true;detected.TextWrapping=TextWrapping.Wrap;
            detected.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;detected.MaxHeight=120;
            list.Children.Add(Field(detected));
            list.Children.Add(EditLineButton(detected,value=>{
                if(!(s.Formulas??"").Split('\n').Any(f=>f.Trim()==value.Trim())){
                    s.Formulas=String.IsNullOrWhiteSpace(s.Formulas)?value:s.Formulas.TrimEnd()+Environment.NewLine+value;
                    db.Save();ShowShot(s,showWindows);
                }
            },true));
        }
        if(!String.IsNullOrWhiteSpace(s.Formulas)){
            list.Children.Add(At(Columns(Txt("Saved LaTeX",14,Violet,true),Tool("\uE8C8",()=>Copy(s.Formulas),"Copy saved equations"),0,true),0,8));
            var equations=Input(s.Formulas,13);
            equations.IsReadOnly=true;equations.TextWrapping=TextWrapping.Wrap;
            equations.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;equations.MaxHeight=96;
            list.Children.Add(Field(equations));
            list.Children.Add(EditLineButton(equations,value=>{s.Formulas=value;equations.Text=value;db.Save();}));
        }
        var album=Btn("\uE8EC",s.Category+"   ⌄",()=>{
            choosingAlbum=true;
            var options=new UniformGrid{Columns=2};
            foreach(string name in Library.Albums){
                options.Children.Add(At(Btn(name==s.Category?"\uE73E":"\uE8B7",name,()=>{
                    s.Category=name;s.Manual=true;db.Save();Rebuild(true);ShowShot(s);
                }),3,3,3,3));
            }
            Modal("Move to album",options);
        });
        list.Children.Add(At(album,0,10,0,18));
        var note=Input(s.Note);note.TextWrapping=TextWrapping.Wrap;note.MinHeight=38;note.MaxHeight=96;note.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;
        note.TextChanged+=delegate{s.Note=note.Text;};
        note.LostKeyboardFocus+=delegate{Guard(db.Save);};
        list.Children.Add(Txt("Notes",14,White,true));
        list.Children.Add(At(Field(note),0,7,0,14));
        bool useEnhanced=s.HasEnhancedText&&!showWindows;
        string recognized=useEnhanced?s.EnhancedText:s.Text;
        var copy=Tool("\uE8C8",()=>Copy(recognized),"Copy all text");copy.IsEnabled=!String.IsNullOrWhiteSpace(recognized);
        list.Children.Add(Columns(Txt("Recognized text",14,White,true),copy,0,true));
        var source=Txt(useEnhanced?"PP-OCRv6":"Windows OCR",12,Violet,true);
        if(s.HasEnhancedText&&!String.IsNullOrWhiteSpace(s.Text)){
            var swap=Click(Txt(useEnhanced?"View Windows text":"View PP-OCRv6",12,White),()=>ShowShot(s,useEnhanced),"#302A45","#493A62",28,9);
            list.Children.Add(At(Columns(source,swap,0,true),0,3,0,6));
        }else list.Children.Add(At(source,0,2,0,5));
        if(!s.Enhanced&&!db.WindowsOnly&&RapidReader.Installed&&!RapidReader.Unavailable){
            list.Children.Add(At(Txt("PP-OCRv6 queued  ·  offline",12,Dim),0,0,0,6));
        }
        if(String.IsNullOrWhiteSpace(recognized))list.Children.Add(At(Paragraph(s.OcrStatus),0,4,0,8));
        else{
            var text=Input(recognized);text.IsReadOnly=true;text.TextWrapping=TextWrapping.Wrap;text.MaxHeight=215;text.MinHeight=56;
            text.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;text.Foreground=B("#DCD9EC");text.VerticalContentAlignment=VerticalAlignment.Top;
            list.Children.Add(At(Field(text),0,5,0,12));
            var links=Regex.Matches(recognized,@"(?:https?://|www\.)[^\s<>""\]]+",RegexOptions.IgnoreCase).Cast<Match>().Select(m=>m.Value.TrimEnd('.',',',')')).Distinct().ToList();
            if(links.Count>0){
                list.Children.Add(At(Txt("Links  ·  click to copy",14,White,true),0,6,0,7));
                foreach(string link in links)list.Children.Add(Click(Txt(link,13,Violet),()=>Copy(link),"#242034","#322D46",34,10,link));
            }
        }
        var swatches=Stack(true);
        foreach(string color in s.Palette.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries)){
            var b=Click(null,()=>Copy(color),color,color,33,0,"Copy "+color);b.Width=36;b.BorderBrush=B("#524F63");b.BorderThickness=new Thickness(1);
            swatches.Children.Add(At(b,0,0,7));
        }
        list.Children.Add(At(Txt("Palette  ·  click to copy",14,White,true),0,10,0,11));list.Children.Add(swatches);
        list.Children.Add(At(Paragraph(s.FileName),0,23,0,10));
        var split=Columns(canvas,Scroll(At(list,21,2,13,12)),326,true);
        var panel=At(Box(Dock(head,null,At(split,14,0,5,14)),PanelBg,14,BorderColor),24,14,24,24);
        Cover(panel);LoadFull(s,picture);
    }
    async void LoadFull(Shot s,Image image){
        try{image.Source=await Task.Run(()=>Library.Read(s.FileName,6000));}
        catch{LoadThumbnail(s,image);if(current==s)Toast("Original unavailable. Showing the cached preview.");}
    }
}
