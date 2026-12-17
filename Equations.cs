using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Threading.Tasks;

partial class Graveyard {
    bool mathMode,mathRunning;
    int mathSession;
    void LeaveMath(){
        if(!mathMode)return;
        mathMode=false;mathSession++;
        if(!mathRunning)RapidReader.Formulas.Stop();
    }
    static Int32Rect Region(Point start,Point end,int width,int height){
        int x=Math.Max(0,(int)Math.Floor(Math.Min(start.X,end.X)));
        int y=Math.Max(0,(int)Math.Floor(Math.Min(start.Y,end.Y)));
        int x2=Math.Min(width,(int)Math.Ceiling(Math.Max(start.X,end.X)));
        int y2=Math.Min(height,(int)Math.Ceiling(Math.Max(start.Y,end.Y)));
        if(x2<=x||y2<=y)return Int32Rect.Empty;
        return new Int32Rect(x,y,x2-x,y2-y);
    }
    static BitmapSource Crop(BitmapSource src,Int32Rect region){
        BitmapSource selected=new CroppedBitmap(src,region);
        double factor=3199.0/Math.Max(region.Width,region.Height);
        if(factor<1)selected=new TransformedBitmap(selected,new ScaleTransform(factor,factor));
        selected.Freeze();return selected;
    }
    async void OpenMath(Shot shot){
        if(mathMode||shot==null)return;
        if(!RapidReader.Formulas.Installed){Toast("Install the formula model with setup-math.ps1 first");return;}
        if(mathRunning){Toast("Finishing the previous equation…");return;}
        int session=++mathSession;
        mathMode=true;
        var title=Stack(true,At(Tool("\uE72B",()=>ShowShot(shot),"Back to screenshot (Esc)"),0,0,10),Txt("Read equation",20,White,true));
        var header=At(Columns(title,Tool("\uE8BB",Dismiss,"Close viewer"),0,true),14,12,14,12);
        var preview=new Image{Stretch=Stretch.Uniform,MaxHeight=112};
        var info=Paragraph("Loading image…");
        var output=Input("",15);
        output.FontFamily=new FontFamily("Consolas");output.TextWrapping=TextWrapping.Wrap;
        output.AcceptsReturn=true;output.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;
        output.Height=104;output.VerticalContentAlignment=VerticalAlignment.Top;
        var saved=Input(shot.Formulas,14);
        saved.TextWrapping=TextWrapping.Wrap;saved.FontFamily=new FontFamily("Consolas");
        saved.AcceptsReturn=true;saved.VerticalContentAlignment=VerticalAlignment.Top;
        saved.MinHeight=60;saved.MaxHeight=160;saved.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;
        saved.TextChanged+=delegate{shot.Formulas=saved.Text;};
        saved.LostKeyboardFocus+=delegate{Guard(db.Save);};
        var copy=Btn("\uE8C8","Copy LaTeX",()=>Copy(output.Text.Trim()),true);
        var save=Btn("\uE710","Save",()=>{
            string value=output.Text.Trim();
            if(String.IsNullOrEmpty(value))return;
            if(!saved.Text.Split('\n').Any(l=>l.Trim()==value)){
                saved.Text=String.IsNullOrWhiteSpace(saved.Text)?value:saved.Text.TrimEnd()+Environment.NewLine+value;
                db.Save();saved.ScrollToEnd();Toast("Saved with this screenshot");
            }else Toast("Already saved");
        });
        copy.IsEnabled=save.IsEnabled=false;
        var boxes=Click(Txt("Edit boxes",13,Violet,true),()=>EditBoxes(output.Text,value=>output.Text=value),"#302A43","#493A62",32,10);
        boxes.IsEnabled=false;
        output.TextChanged+=delegate{boxes.IsEnabled=!String.IsNullOrWhiteSpace(output.Text);};
        output.TextChanged+=delegate{save.IsEnabled=copy.IsEnabled=!String.IsNullOrWhiteSpace(output.Text);};
        var right=Stack(false,Txt("Pix2Text   ·   offline",13,Violet,true),
            At(Paragraph("Drag a box around one equation. Include all exponents, limits and fraction bars."),0,7,0,15),
            Box(preview,"#100F18",8),At(info,0,9,0,12),Columns(Txt("LaTeX",15,White,true),boxes,0,true),At(Field(output),0,8),
            At(Stack(true,copy,At(save,9)),0,11),At(Paragraph("Check symbols before copying. You can edit the result above."),0,9,0,17),
            Columns(Txt("Saved equations",15,White,true),Tool("\uE8C8",()=>Copy(saved.Text),"Copy all saved equations"),0,true),
            At(Field(saved),0,5),EditLineButton(saved,value=>{saved.Text=value;db.Save();}),At(Paragraph("Edits here are saved and searchable."),0,6));
        var paper=new Grid{Background=Brushes.White,Cursor=Cursors.Cross,ClipToBounds=true};
        var image=new Image{Stretch=Stretch.Fill};
        var selection=new Canvas{IsHitTestVisible=false};
        paper.Children.Add(image);paper.Children.Add(selection);
        var box=new Border{BorderBrush=B("#8565FD"),Background=B("#334C36FF"),Visibility=Visibility.Collapsed};
        selection.Children.Add(box);
        var view=new Viewbox{Child=paper,Stretch=Stretch.Uniform};
        var scroller=Scroll(view);scroller.VerticalScrollBarVisibility=ScrollBarVisibility.Disabled;
        Action<bool> zoom=actual=>{
            view.Stretch=actual?Stretch.None:Stretch.Uniform;
            scroller.VerticalScrollBarVisibility=scroller.HorizontalScrollBarVisibility=actual?ScrollBarVisibility.Auto:ScrollBarVisibility.Disabled;
        };
        BitmapSource source=null;
        Action<Int32Rect> mark=rect=>{
            if(rect.IsEmpty){box.Visibility=Visibility.Collapsed;return;}
            box.Visibility=Visibility.Visible;Canvas.SetLeft(box,rect.X);Canvas.SetTop(box,rect.Y);
            box.Width=rect.Width;box.Height=rect.Height;
            box.BorderThickness=new Thickness(2*paper.Width/Math.Max(1,view.ActualWidth));
        };
        Action<Int32Rect> read=async rect=>{
            if(source==null||mathRunning||mathSession!=session)return;
            if(rect.Width<10||rect.Height<8){info.Text="Draw a larger box around the equation.";return;}
            mathRunning=true;
            try{
                mark(rect);
                var crop=Crop(source,rect);preview.Source=crop;
                info.Text="Reading equation locally…";paper.Cursor=Cursors.Wait;
                output.Clear();output.IsReadOnly=true;RapidReader.Formulas.Retry();
                var tex=await Task.Run(()=>RapidReader.Formulas.Read(crop));
                if(mathSession!=session||shuttingDown)return;
                if(tex==null){info.Text="Could not run the model. Check the OCR Engine folder.";return;}
                output.Text=tex;
                info.Text=tex.Length>0?"Ready. Drag again to read another.":"No equation found. Try a closer crop.";
            }catch{info.Text="Could not read this selection. Try a smaller area.";}
            finally{
                output.IsReadOnly=false;paper.Cursor=Cursors.Cross;mathRunning=false;
                if(!mathMode)RapidReader.Formulas.Stop();
            }
        };
        var full=Btn("\uE91B","Read whole image",()=>{if(source!=null)read(new Int32Rect(0,0,source.PixelWidth,source.PixelHeight));});
        var buttons=Align(Stack(true,Tool("\uE9A6",()=>zoom(false),"Fit to window"),At(Click(Txt("100%",13,Dim),()=>zoom(true)),2,0,15),full),CenterX);
        var left=Box(Dock(null,At(buttons,0,12,0,14),At(scroller,12,12,12)),"#0D0C13",10);
        var layout=Columns(left,Scroll(At(right,17,3,10,15)),334,true);
        var panel=At(Box(Dock(header,null,At(layout,14,0,7,14)),PanelBg,14,BorderColor),24,14,24,24);
        Cover(panel);
        try{
            source=await Task.Run(()=>Library.Read(shot.FileName,6000));
            if(session!=mathSession)return;
            paper.Width=source.PixelWidth;paper.Height=source.PixelHeight;image.Source=source;
            info.Text="Select an equation to begin.";
            Point start=new Point();
            paper.MouseLeftButtonDown+=(o,e)=>{
                if(mathRunning)return;
                start=e.GetPosition(paper);paper.CaptureMouse();box.Visibility=Visibility.Collapsed;e.Handled=true;
            };
            paper.MouseMove+=(o,e)=>{
                if(paper.IsMouseCaptured)mark(Region(start,e.GetPosition(paper),source.PixelWidth,source.PixelHeight));
            };
            paper.MouseLeftButtonUp+=(o,e)=>{
                if(!paper.IsMouseCaptured)return;
                var rect=Region(start,e.GetPosition(paper),source.PixelWidth,source.PixelHeight);
                paper.ReleaseMouseCapture();read(rect);e.Handled=true;
            };
        }catch{info.Text="Original unavailable. Reconnect its folder to try again.";full.IsEnabled=false;}
    }
}
