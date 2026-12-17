using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Shell;
using System.Windows.Threading;
using System.IO;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
using System.Diagnostics;

partial class Graveyard : Window {
    const string Bg="#100F18",PanelBg="#171621",BorderColor="#2D2B3C",Dim="#A6A3BA",White="#F4F2FD",Violet="#C4AEFF",Purple="#B69AFB",Dark="#211735";
    static Brush B(string color){var b=(SolidColorBrush)new BrushConverter().ConvertFromString(color);b.Freeze();return b;}
    static Thickness Pad(double h,double v){return new Thickness(h,v,h,v);}
    static T At<T>(T element,double l=0,double t=0,double r=0,double b=0) where T:FrameworkElement{
        element.Margin=new Thickness(l,t,r,b);return element;
    }
    static TextBlock Txt(string text,double size=14,string color=White,bool bold=false){
        return new TextBlock{Text=text,Foreground=B(color),FontSize=size,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,
            VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis};
    }
    static new TextBlock Icon(string glyph,string color=White,double size=16){
        var t=Txt(glyph,size,color);t.FontFamily=new FontFamily("Segoe MDL2 Assets");return t;
    }
    static StackPanel Stack(bool row,params UIElement[] items){
        var p=new StackPanel{Orientation=row?Orientation.Horizontal:Orientation.Vertical};
        foreach(var x in items)p.Children.Add(x);return p;
    }
    static Grid Layers(params UIElement[] items){
        var g=new Grid();foreach(var x in items)g.Children.Add(x);return g;
    }
    static Border Box(UIElement e,string fill=PanelBg,double radius=10,string stroke=null){
        return new Border{Child=e,Background=B(fill),CornerRadius=new CornerRadius(radius),
            BorderBrush=stroke==null?null:B(stroke),BorderThickness=new Thickness(stroke==null?0:1)};
    }
    static T Align<T>(T e,HorizontalAlignment h,VerticalAlignment v=VerticalAlignment.Center) where T:FrameworkElement{
        e.HorizontalAlignment=h;e.VerticalAlignment=v;return e;
    }
    static Grid Columns(UIElement first,UIElement second,double width,bool right=false){
        var grid=Layers(first,second);
        var star=new GridLength(1,GridUnitType.Star);
        var fixedSize=width==0?GridLength.Auto:new GridLength(width);
        grid.ColumnDefinitions.Add(new ColumnDefinition{Width=right?star:fixedSize});
        grid.ColumnDefinitions.Add(new ColumnDefinition{Width=right?fixedSize:star});
        Grid.SetColumn(second,1);
        return grid;
    }
    static DockPanel Dock(UIElement top,UIElement bottom,UIElement body){
        var p=new DockPanel();
        if(top!=null){DockPanel.SetDock(top,System.Windows.Controls.Dock.Top);p.Children.Add(top);}
        if(bottom!=null){DockPanel.SetDock(bottom,System.Windows.Controls.Dock.Bottom);p.Children.Add(bottom);}
        p.Children.Add(body);return p;
    }
    static ScrollViewer Scroll(UIElement body){
        return new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
    }
    static Style scrollStyle=(Style)XamlReader.Parse(
        @"<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='ScrollBar'>
        <Style.Triggers><Trigger Property='Orientation' Value='Vertical'>
        <Setter Property='Width' Value='10'/><Setter Property='MinWidth' Value='0'/>
        <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'>
          <Grid Background='Transparent'><Track Name='PART_Track' IsDirectionReversed='True' Orientation='Vertical'>
            <Track.DecreaseRepeatButton><RepeatButton Command='ScrollBar.PageUpCommand' Opacity='0'/></Track.DecreaseRepeatButton>
            <Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'>
                <Border Background='#49445E' CornerRadius='3' Margin='2,1'/>
            </ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
            <Track.IncreaseRepeatButton><RepeatButton Command='ScrollBar.PageDownCommand' Opacity='0'/></Track.IncreaseRepeatButton>
          </Track></Grid>
        </ControlTemplate></Setter.Value></Setter>
        </Trigger></Style.Triggers></Style>");
    static ControlTemplate buttonStyle=(ControlTemplate)XamlReader.Parse(
        @"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'>
        <Border Name='frame' CornerRadius='8' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}' Background='{TemplateBinding Background}' Padding='{TemplateBinding Padding}'>
        <ContentPresenter HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}' VerticalAlignment='Center' /></Border>
        <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='frame' Property='Background' Value='{Binding Tag, RelativeSource={RelativeSource TemplatedParent}}'/></Trigger>
        <Trigger Property='IsPressed' Value='True'><Setter TargetName='frame' Property='Opacity' Value='0.7'/></Trigger>
        <Trigger Property='IsEnabled' Value='False'><Setter TargetName='frame' Property='Opacity' Value='0.48'/></Trigger>
        </ControlTemplate.Triggers></ControlTemplate>");
    static Button Click(UIElement content,Action fn,string fill="Transparent",string hover="#292737",double h=38,double pad=12,string tip=null){
        var btn=new Button{Template=buttonStyle,Content=content,Background=B(fill),Tag=B(hover),Cursor=Cursors.Hand,
            Height=h,Padding=Pad(pad,0),HorizontalContentAlignment=HorizontalAlignment.Center,ToolTip=tip,
            BorderThickness=new Thickness(0),Focusable=true};
        btn.Click+=delegate{Guard(fn);};return btn;
    }
    static void Guard(Action fn){
        try{fn();}catch(Exception ex){MessageBox.Show(ex.Message,"Screenshot Graveyard",MessageBoxButton.OK,MessageBoxImage.Warning);}
    }
    static Button Btn(string glyph,string label,Action fn,bool accent=false){
        string color=accent?Dark:White;
        return Click(Stack(true,At(Icon(glyph,color,15),0,0,9),Txt(label,14,color,true)),fn,
            accent?Purple:"#272534",accent?"#CDB8FF":"#353243",39,16);
    }
    static Button Tool(string glyph,Action fn,string hint,string color=Dim){
        var btn=Click(Icon(glyph,color,16),fn,"Transparent","#322E44",34,0,hint);btn.Width=34;return btn;
    }
    static TextBox Input(string text="",double size=14){
        return new TextBox{Text=text??"",FontSize=size,Foreground=B(White),Background=Brushes.Transparent,
            BorderThickness=new Thickness(0),CaretBrush=B(Violet),SelectionBrush=B("#7856C1"),Padding=new Thickness(0),VerticalContentAlignment=VerticalAlignment.Center};
    }
    static Border Field(UIElement item){
        var box=Box(item,"#1D1C29",9,BorderColor);box.Padding=Pad(12,9);return box;
    }
    static readonly HorizontalAlignment LeftSide=HorizontalAlignment.Left,RightSide=HorizontalAlignment.Right,CenterX=HorizontalAlignment.Center;
    Library db;
    Grid root,body=new Grid();
    StackPanel nav=new StackPanel();
    TextBox search=Input();
    TextBlock status=Txt("Local library",12,Dim);
    Border overlay,toast;
    DispatcherTimer toastTimer=new DispatcherTimer(),refresh=new DispatcherTimer(),resize=new DispatcherTimer();
    ImageSource landscape=Night.Scene(),logo=Night.Mark();
    string filter="All screenshots";
    const string All="All screenshots",Fav="Favorites",Dup="Duplicates";
    string[] albumIcons={"\uE943","\uE8BD","\uE8A5","\uE7BF","\uE76E","\uE736","\uE8A5","\uE8B7"};
    string[] albumColors={"#81C5FF","#7ADCC1","#F1BE81","#FFA5CD","#C6ABFF","#F8DE88","#88CCD9","#A8A6BB"};
    List<Shot> results=new List<Shot>();
    Dictionary<string,int> copies=new Dictionary<string,int>();
    bool compact,busy;
    int sort,page,columns;
    const int PageSize=48;
    ScrollViewer gallery;
    Random rng=new Random();
    Shot current;
    int totalDuplicates;
    public Graveyard(){
        db=Library.Load();
        if(String.IsNullOrEmpty(db.DirectoryPath))db.DirectoryPath=db.Folders.FirstOrDefault()??"";
        Resources.Add(typeof(ScrollBar),scrollStyle);
        Title="Screenshot Graveyard";base.Icon=logo;
        Width=Math.Min(1340,SystemParameters.WorkArea.Width*.91);Height=Math.Min(905,SystemParameters.WorkArea.Height*.91);
        MinHeight=590;MinWidth=860;WindowStartupLocation=WindowStartupLocation.CenterScreen;
        FontFamily=new FontFamily("Segoe UI");Background=B(Bg);Foreground=B(White);
        UseLayoutRounding=true;TextOptions.SetTextFormattingMode(this,TextFormattingMode.Display);
        WindowChrome.SetWindowChrome(this,new WindowChrome{CaptionHeight=40,ResizeBorderThickness=new Thickness(6),
            GlassFrameThickness=new Thickness(0),CornerRadius=new CornerRadius(0),UseAeroCaptionButtons=false});
        var caps=Stack(true,Tool("\uE921",()=>WindowState=WindowState.Minimized,"Minimize"),
            Tool("\uE922",()=>WindowState=WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized,"Maximize or restore"),
            Tool("\uE8BB",Close,"Close"));
        foreach(Button b in caps.Children)b.Width=46;
        WindowChrome.SetIsHitTestVisibleInChrome(caps,true);
        var titlebar=Columns(At(Txt("Screenshot Graveyard",12,Dim),18),caps,0,true);titlebar.Height=40;
        var mark=new Image{Source=logo,Height=36,Width=36};
        RenderOptions.SetBitmapScalingMode(mark,BitmapScalingMode.NearestNeighbor);
        var brand=At(Stack(true,mark,At(Txt("Graveyard",22,White,true),11)),20,15,0,28);
        var settings=At(Click(Stack(true,At(Icon("\uE713",Dim),0,0,12),Txt("Settings",14,Dim,true)),Settings),14,0,14,12);
        settings.HorizontalContentAlignment=HorizontalAlignment.Left;
        var side=Box(Dock(brand,settings,Scroll(nav)),PanelBg,0);
        side.BorderBrush=B(BorderColor);side.BorderThickness=new Thickness(0,0,1,0);
        var key=Box(Txt("Ctrl K",11,Dim),"#282634",5,"#383548");key.Padding=Pad(6,2);
        var hint=Txt("Search screenshots, text and equations…",14,Dim);hint.IsHitTestVisible=false;
        var clear=Tool("\uE711",()=>search.Clear(),"Clear search");clear.Visibility=Visibility.Collapsed;
        var input=Columns(At(Icon("\uE721",Dim),0,0,11),Columns(Layers(hint,search),Layers(key,clear),0,true),0);
        var field=Field(input);field.Height=42;field.Padding=Pad(13,0);
        field.MouseLeftButtonDown+=delegate{search.Focus();};
        var draw=Btn("\uEDFB","Draw math",OpenInk);
        draw.ToolTip="Search by handwriting (Ctrl+M)";
        var controls=Stack(true,At(draw,10),At(Tool("\uE72C",()=>Sync(true),"Refresh folder"),6,0,6),Btn("\uE8B7","Choose folder",Folder,true));
        var pathButton=Click(Columns(At(Icon("\uE81C",Dim,14),0,0,10),Columns(location,At(Icon("\uE70D",Dim,10),9),0,true),0),FolderMenu,"Transparent","#211F30",32,6,"Recent folders");
        pathButton.HorizontalContentAlignment=HorizontalAlignment.Stretch;
        var toggle=Click(recursive,ToggleSubfolders,"#262137","#352D4D",30,12,"Toggle subfolders");
        var tools=At(Stack(false,Columns(field,controls,0,true),At(Columns(pathButton,At(toggle,14),0,true),0,9)),28,12,28,13);
        var foot=At(Stack(true,At(Icon("\uE72E","#83DABC",12),0,0,8),status),30,8,30,13);
        var main=Dock(tools,foot,body);
        root=Layers(Dock(titlebar,null,Columns(side,main,213)));
        Content=root;root.Background=B(Bg);AllowDrop=true;
        DragOver+=(o,e)=>{e.Effects=e.Data.GetDataPresent(DataFormats.FileDrop)?DragDropEffects.Copy:DragDropEffects.None;e.Handled=true;};
        Drop+=(o,e)=>{
            if(overlay!=null||!e.Data.GetDataPresent(DataFormats.FileDrop))return;
            var paths=(string[])e.Data.GetData(DataFormats.FileDrop);
            if(paths.Length==1&&Directory.Exists(paths[0]))Guard(()=>OpenFolder(paths[0]));
            else Toast("Drop one picture folder here");
        };
        search.TextChanged+=delegate{
            bool empty=search.Text.Length==0;
            hint.Visibility=key.Visibility=empty?Visibility.Visible:Visibility.Collapsed;
            clear.Visibility=empty?Visibility.Collapsed:Visibility.Visible;page=0;Rebuild();
        };
        Loaded+=delegate{Rebuild();Sync(false);};
        refresh.Interval=TimeSpan.FromSeconds(25);refresh.Tick+=delegate{Sync(false);};refresh.Start();
        resize.Interval=TimeSpan.FromMilliseconds(180);
        resize.Tick+=delegate{resize.Stop();if(ColumnCount()!=columns)Rebuild();};
        SizeChanged+=delegate{resize.Stop();resize.Start();};
        toastTimer.Interval=TimeSpan.FromSeconds(3);toastTimer.Tick+=delegate{toastTimer.Stop();root.Children.Remove(toast);};
        PreviewKeyDown+=Keys;
        Closing+=delegate{shuttingDown=true;generation++;refresh.Stop();db.Save();RapidReader.Stop();RapidReader.Formulas.Stop();RapidReader.Detector.Stop();RapidReader.Ink.Stop();};
    }
    void Toast(string message){
        if(toast!=null)root.Children.Remove(toast);
        toast=Align(At(Box(Txt(message,14,Dark,true),"#D9CEFF",9),15,0,15,40),CenterX,VerticalAlignment.Bottom);
        toast.Padding=Pad(19,12);toast.IsHitTestVisible=false;
        root.Children.Add(toast);toastTimer.Stop();toastTimer.Start();
    }
    void Keys(object sender,KeyEventArgs e){
        if(boxLayer!=null){
            if(e.Key==Key.Escape){cancelBoxes();e.Handled=true;}
            return;
        }
        if(mathMode){
            if(e.Key==Key.Escape){ShowShot(current);e.Handled=true;}
            return;
        }
        if(e.Key==Key.Escape){if(overlay!=null)Dismiss();else search.Clear();e.Handled=true;return;}
        if(overlay!=null){
            if(current!=null&&!(Keyboard.FocusedElement is TextBox)){
                if(e.Key==Key.M&&!choosingAlbum){OpenMath(current);e.Handled=true;return;}
                if(e.Key==Key.Right)Move(1);
                if(e.Key==Key.Left)Move(-1);
                if(e.Key==Key.F)Star(current);
            }
            return;
        }
        if(Keyboard.Modifiers==ModifierKeys.Control&&e.Key==Key.K){search.Focus();search.SelectAll();e.Handled=true;}
        if(Keyboard.Modifiers==ModifierKeys.Control&&e.Key==Key.O){Folder();e.Handled=true;}
        if(Keyboard.Modifiers==ModifierKeys.Control&&e.Key==Key.M){OpenInk();e.Handled=true;}
    }
    void Heading(string name){nav.Children.Add(At(Txt(name,11,"#8E89A4",true),26,17,0,8));}
    void Nav(string symbol,string name,int count,string color){
        bool active=filter==name;
        var row=Columns(Stack(true,At(Icon(symbol,active?Violet:color,16),0,0,12),Txt(name,14,active?Violet:"#DBD8E9",active)),Txt(count.ToString(),12,active?Violet:Dim),0,true);
        var b=Click(row,()=>{filter=name;page=0;search.Clear();Rebuild();},active?"#33294D":"Transparent","#2C283D",40);
        b.HorizontalContentAlignment=HorizontalAlignment.Stretch;
        nav.Children.Add(At(b,14,1,14,1));
    }
    void Sidebar(){
        nav.Children.Clear();Heading("LIBRARY");
        Nav("\uEB9F",All,visible.Count,Dim);
        Nav("\uEB51",Fav,visible.Count(s=>s.Star),Dim);
        Nav("\uE8C8",Dup,totalDuplicates,Dim);
        var random=Click(Stack(true,At(Icon("\uE8B1",Dim),0,0,12),Txt("Rediscover",14,"#DBD8E9")),()=>{
            if(visible.Count==0){Toast("Choose a folder with pictures first");return;}
            filter=All;search.Clear();Rebuild();ShowShot(results[rng.Next(results.Count)]);
        },"Transparent","#2C283D",40);
        random.HorizontalContentAlignment=HorizontalAlignment.Left;
        nav.Children.Add(At(random,14,1,14,4));
        Heading("SMART ALBUMS");
        for(int i=0;i<Library.Albums.Length;i++){
            string album=Library.Albums[i];Nav(albumIcons[i],album,visible.Count(s=>s.Category==album),albumColors[i]);
        }
    }
    double GalleryWidth(){return Math.Max(560,body.ActualWidth>0?body.ActualWidth-58:Width-271);}
    int ColumnCount(){return Math.Max(2,Math.Min(9,(int)(GalleryWidth()/(compact?175:245))));}
    UIElement Banner(string title,string sub){
        var image=new ImageBrush(landscape){Stretch=Stretch.UniformToFill,AlignmentY=AlignmentY.Center};
        var g=new Grid{Background=image};
        RenderOptions.SetBitmapScalingMode(g,BitmapScalingMode.NearestNeighbor);
        var fade=new LinearGradientBrush();
        fade.StartPoint=new Point(0,0);fade.EndPoint=new Point(.52,0);
        fade.GradientStops.Add(new GradientStop(Color.FromArgb(252,30,24,54),0));
        fade.GradientStops.Add(new GradientStop(Color.FromArgb(202,36,26,63),.53));
        fade.GradientStops.Add(new GradientStop(Color.FromArgb(0,32,22,61),1));
        var text=Align(At(Stack(false,Txt(title,29,White,true),At(Txt(sub,14,"#D5CDEB"),0,6)),27),LeftSide);
        g.Children.Add(Box(text,"Transparent",0));((Border)g.Children[0]).Background=fade;
        double height=Math.Max(136,Math.Min(236,GalleryWidth()*.187));
        g.Height=height;
        g.SizeChanged+=delegate{g.Clip=new RectangleGeometry(new Rect(0,0,g.ActualWidth,g.ActualHeight),14,14);};
        return g;
    }
    void Rebuild(bool keep=false){
        location.Text=String.IsNullOrEmpty(db.DirectoryPath)?"Recent folders":db.DirectoryPath;
        location.ToolTip=location.Text;
        recursive.Text=db.IncludeSubfolders?"✓  Include subfolders":"This folder only";
        double offset=(keep&&gallery!=null)?gallery.VerticalOffset:0;
        copies=visible.GroupBy(x=>x.Hash).ToDictionary(x=>x.Key,x=>x.Count());
        totalDuplicates=copies.Values.Where(cnt=>cnt>1).Sum();
        Sidebar();
        if(!busy)IdleStatus();
        var terms=Regex.Split(search.Text.Trim(),@"\s+").Where(x=>x.Length>0).ToArray();
        IEnumerable<Shot> q=visible.Where(x=>filter==All||(filter==Fav&&x.Star)||(filter==Dup&&copies[x.Hash]>1)||filter==x.Category);
        bool byMath=search.Text.StartsWith("math:",StringComparison.OrdinalIgnoreCase);
        string mathText=byMath?search.Text.Substring(5):"";
        int wordsAt=mathText.IndexOf(" words:",StringComparison.OrdinalIgnoreCase);
        string query=MathKey(wordsAt<0?mathText:mathText.Substring(0,wordsAt));
        if(wordsAt>=0){
            var words=Regex.Split(mathText.Substring(wordsAt+7),@"\s+").Where(w=>w.Length>0).ToArray();
            q=q.Where(s=>{var value=s.Search;return words.All(w=>value.IndexOf(w,StringComparison.OrdinalIgnoreCase)>=0);});
        }
        if(!byMath&&terms.Length>0)q=q.Where(s=>{var value=s.Search;return terms.All(t=>value.IndexOf(t,StringComparison.OrdinalIgnoreCase)>=0);});
        if(sort==0)q=q.OrderByDescending(x=>x.Stamp);else if(sort==1)q=q.OrderBy(x=>x.Stamp);else q=q.OrderByDescending(x=>x.Size);
        if(byMath)q=q.Select(s=>new{shot=s,score=MathScore(s,query)}).Where(m=>m.score>0).OrderByDescending(m=>m.score).Select(m=>m.shot);
        if(filter==Dup)q=q.GroupBy(x=>x.Hash).SelectMany(g=>g);
        results=q.ToList();
        page=Math.Max(0,Math.Min(page,(results.Count-1)/PageSize));columns=ColumnCount();
        body.Children.Clear();
        var contents=new StackPanel();
        gallery=Scroll(At(contents,28,0,22,5));body.Children.Add(gallery);
        int n=results.Count;
        if(visible.Count==0&&filter==All&&terms.Length==0){
            var art=new Image{Source=landscape,Stretch=Stretch.Uniform};
            RenderOptions.SetBitmapScalingMode(art,BitmapScalingMode.NearestNeighbor);
            var welcome=Stack(false,art,Align(At(Txt(offline?"Folder unavailable":String.IsNullOrEmpty(db.DirectoryPath)?"Your graveyard is quiet":busy?"Opening folder…":"No pictures found",29,White,true),0,20),CenterX),
                Align(At(Txt("Choose a picture folder or drop one here to browse it in place.",15,Dim),0,9),CenterX),
                Align(At(Btn("\uE8B7","Choose folder",Folder,true),0,25,0,30),CenterX));
            var box=Box(welcome,"#141320",15,BorderColor);
            box.SizeChanged+=delegate{box.Clip=new RectangleGeometry(new Rect(0,0,box.ActualWidth,box.ActualHeight),15,15);};
            contents.Children.Add(box);return;
        }
        long bytes=results.Sum(x=>x.Size);
        string sub=String.Format("{0:N0} screenshot{1}   ·   ",n,n==1?"":"s")+(bytes<1048576?String.Format("{0:N0} KB",bytes/1024.0):String.Format("{0:0.#} MB",bytes/1048576.0));
        if(filter==Dup)sub=copies.Values.Count(x=>x>1)+" exact groups   ·   "+n+" files in view";
        if(byMath)sub=n+(n==1?" match":" matches")+"   ·   "+MathProgress();
        contents.Children.Add(Banner(filter,sub));
        var sortButton=Click(Stack(true,At(Icon("\uE8CB",Dim,14),0,0,9),Txt(new[]{"Newest first","Oldest first","Largest first"}[sort],13,White,true),At(Icon("\uE70D",Dim,11),10)),SortMenu);
        var layout=Tool(compact?"\uECA5":"\uE80A",()=>{compact=!compact;Rebuild();},compact?"Larger thumbnails":"Smaller thumbnails");
        string desc=byMath?"Math matches":terms.Length>0?"Search results":filter==Dup?"Identical files":filter==Fav?"Saved shots":"Gallery";
        var title=Stack(true,Txt(desc,18,White,true),At(Txt(n==0?"":String.Format("{0}–{1} of {2:N0}",page*PageSize+1,Math.Min(n,(page+1)*PageSize),n),13,Dim),13,3));
        var pager=Stack(true,sortButton,layout);
        if(n>PageSize){
            var prev=Tool("\uE76B",()=>{page--;Rebuild();},"Previous page");prev.IsEnabled=page>0;
            var next=Tool("\uE76C",()=>{page++;Rebuild();},"Next page");next.IsEnabled=page<(n-1)/PageSize;
            pager.Children.Add(prev);pager.Children.Add(next);
        }
        contents.Children.Add(At(Columns(title,pager,0,true),0,16,0,11));
        if(n==0){
            string empty=byMath?"No matches in the text and equations read so far.":terms.Length>0?"No matches. Try a shorter search.":filter==Fav?"Click the heart on a screenshot to save it here.":filter==Dup?"No byte-for-byte duplicates found.":"No screenshots in this album yet.";
            contents.Children.Add(Align(At(Txt(empty,16,Dim),0,45),CenterX));
        }
        var tiles=new UniformGrid{Columns=columns};
        foreach(var s in results.Skip(page*PageSize).Take(PageSize))tiles.Children.Add(Card(s));
        contents.Children.Add(At(tiles,-7,0,-7));
        if(n>PageSize){
            var prev=Btn("\uE76B","Previous",()=>{page--;Rebuild();});prev.IsEnabled=page>0;
            var next=Btn("\uE76C","Next",()=>{page++;Rebuild();});next.IsEnabled=page<(n-1)/PageSize;
            contents.Children.Add(Align(At(Stack(true,prev,At(Txt((page+1)+" / "+((n-1)/PageSize+1),14,Dim),20,0,20),next),0,14,0,16),CenterX));
        }
        gallery.ScrollToVerticalOffset(offset);
    }
    UIElement Card(Shot s){
        var picture=new Image{Stretch=Stretch.UniformToFill,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
        RenderOptions.SetBitmapScalingMode(picture,BitmapScalingMode.LowQuality);
        var area=Layers(picture);area.ClipToBounds=true;area.Background=B("#242232");
        area.Height=Math.Min(240,(GalleryWidth()/columns-20)*.63);
        area.SizeChanged+=delegate{area.Clip=new RectangleGeometry(new Rect(0,0,area.ActualWidth,area.ActualHeight),8,8);};
        LoadThumbnail(s,picture);
        if(copies[s.Hash]>1){
            var badge=Box(Txt("×"+copies[s.Hash]+(filter==Dup?"   "+s.Hash.Substring(0,5):""),12,White,true),"#DC201935",5);
            badge.Padding=Pad(8,4);area.Children.Add(Align(At(badge,8,8),LeftSide,VerticalAlignment.Top));
        }
        var heart=Tool(s.Star?"\uEB52":"\uEB51",()=>Star(s),"Toggle favorite",s.Star?"#FF90BA":White);
        heart.Background=B("#C61A1628");heart.Width=31;heart.Height=31;
        area.Children.Add(Align(At(heart,0,8,8),RightSide,VerticalAlignment.Top));
        var info=Txt(s.Title,13,White,true);info.ToolTip=s.FileName;
        int index=Math.Max(0,Array.IndexOf(Library.Albums,s.Category));
        var meta=Columns(At(Txt(s.Pending?"Reading…":s.Category,12,albumColors[index]),0,0,4),Txt(s.Date.ToString("MMM d, yyyy"),12,Dim),0,true);
        var inner=Dock(area,null,At(Stack(false,info,At(meta,0,4)),9,8,9,8));
        var btn=Click(inner,()=>ShowShot(s),"#1D1B29","#302C40",double.NaN,4);
        btn.HorizontalContentAlignment=HorizontalAlignment.Stretch;
        return At(btn,7,0,7,16);
    }
    async void LoadThumbnail(Shot s,Image img){
        try{
            string file=s.Pending?s.FileName:Library.Thumb(s.Hash);
            img.Source=await Task.Run(()=>File.Exists(file)?Library.Read(file,520):Library.Read(s.FileName,520));
        }catch{}
    }
    void Star(Shot s){
        s.Star=!s.Star;db.Save();Rebuild(true);
        if(current==s)ShowShot(s);
    }
    void SortMenu(){
        var list=new StackPanel();
        foreach(var label in new[]{"Newest first","Oldest first","Largest first"}){
            int i=list.Children.Count;
            list.Children.Add(At(Btn(i==sort?"\uE73E":"\uE8CB",label,()=>{sort=i;page=0;Dismiss();Rebuild();}),0,0,0,9));
        }
        Modal("Sort screenshots",list,330);
    }
}

