using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Threading;
using System.Text.RegularExpressions;
using System.Diagnostics;

partial class Graveyard {
    [STAThread] static void Main(){
        bool first;
        using(var mutex=new System.Threading.Mutex(true,@"Local\ScreenshotGraveyard_v1",out first)){
            if(!first){MessageBox.Show("Screenshot Graveyard is already open.");return;}
            Guard(()=>{var app=new Application();app.Run(new Graveyard());});
        }
    }
    static TextBlock Paragraph(string message){
        var t=Txt(message,14,Dim);t.TextWrapping=TextWrapping.Wrap;t.TextTrimming=TextTrimming.None;t.LineHeight=21;return t;
    }
    void Dismiss(){
        if(overlay==null)return;
        CloseInk();
        LeaveMath();
        root.Children.Remove(overlay);overlay=null;
        if(current!=null){current=null;db.Save();Rebuild(true);}
        body.IsEnabled=true;((UIElement)root.Children[0]).IsEnabled=true;
        Keyboard.ClearFocus();
    }
    void Cover(FrameworkElement content){
        if(overlay!=null)root.Children.Remove(overlay);
        overlay=At(Box(content,"#C4090811",0),0,40);
        overlay.MouseLeftButtonDown+=(sender,e)=>{if(e.OriginalSource==overlay)Dismiss();};
        root.Children.Add(overlay);body.IsEnabled=false;
        overlay.Focusable=true;overlay.Focus();
        KeyboardNavigation.SetTabNavigation(overlay,KeyboardNavigationMode.Cycle);
    }
    void Modal(string title,UIElement items,double width=470){
        var cap=At(Columns(Txt(title,22,White,true),Tool("\uE8BB",Dismiss,"Close"),0,true),0,0,0,20);
        var panel=Box(Dock(cap,null,Scroll(items)),PanelBg,16,"#3B364F");
        panel.Padding=new Thickness(24);panel.Width=width;
        panel.MaxHeight=Math.Max(400,(ActualHeight>0?ActualHeight:Height)-(inkOpen?65:125));
        Cover(Align(panel,CenterX));
    }
    static readonly StringComparer Paths=StringComparer.OrdinalIgnoreCase;
    readonly List<Shot> visible=new List<Shot>();
    readonly TextBlock location=Txt("",13,Dim);
    readonly TextBlock recursive=Txt("",13,Violet,true);
    volatile int generation;
    int skipped;
    bool offline;
    static bool Inside(string file,string folder){return file.StartsWith(folder.TrimEnd('\\')+"\\",StringComparison.OrdinalIgnoreCase);}
    bool InView(string file){
        return !String.IsNullOrEmpty(db.DirectoryPath)&&(db.IncludeSubfolders?Inside(file,db.DirectoryPath):Paths.Equals(Path.GetDirectoryName(file),db.DirectoryPath));
    }
    void Folder(){
        var dir=FolderPicker.Choose(this,db.DirectoryPath);
        if(dir!=null)OpenFolder(dir);
    }
    void OpenFolder(string path){
        if(Inside(path,Library.Root)||Paths.Equals(path,Library.Root)){Toast("Choose a folder outside the preview cache");return;}
        if(!Directory.Exists(path)){Toast("That folder is unavailable");return;}
        Dismiss();
        generation++;busy=false;offline=false;skipped=0;
        db.DirectoryPath=path;
        db.Folders.RemoveAll(d=>Paths.Equals(d,path));
        db.Folders.Insert(0,path);
        db.Save();
        page=0;filter=All;search.Clear();visible.Clear();
        Sync(false);Rebuild();
    }
    void ToggleSubfolders(){
        if(String.IsNullOrEmpty(db.DirectoryPath)){Folder();return;}
        db.IncludeSubfolders=!db.IncludeSubfolders;
        OpenFolder(db.DirectoryPath);
    }
    void FolderMenu(){
        var list=Stack(false,At(Btn("\uE8B7","Choose folder",Folder,true),0,0,0,14));
        foreach(var path in db.Folders.Take(12)){
            var row=Click(Columns(At(Icon(Paths.Equals(path,db.DirectoryPath)?"\uE73E":"\uE8B7",Violet),0,0,10),Txt(path),0),()=>OpenFolder(path));
            row.ToolTip=path;row.HorizontalContentAlignment=HorizontalAlignment.Stretch;list.Children.Add(row);
        }
        Modal("Recent folders",list,560);
    }
    class Plan {
        public List<Shot> files=new List<Shot>();
        public int skipped;
        public bool offline;
    }
    void FindFiles(string dir,bool recurse,Plan plan,HashSet<string> hidden,int token,bool rootFolder){
        if(Paths.Equals(dir,Library.Root)||Paths.Equals(dir,RapidReader.Folder)||token!=generation)return;
        try{
            var folder=new DirectoryInfo(dir);
            foreach(var f in folder.EnumerateFiles()){
                if(token!=generation)return;
                if(!Library.Supported(f.Name)||hidden.Contains(f.FullName))continue;
                if(f.Length==0){plan.skipped++;continue;}
                plan.files.Add(new Shot{FileName=f.FullName,Size=f.Length,Stamp=f.LastWriteTimeUtc.Ticks,
                    Hash="pending:"+f.FullName,Category="Other",Note="",Palette="",Text="",OcrStatus="Reading text…"});
            }
            if(recurse)foreach(var sub in folder.EnumerateDirectories()){
                if(token!=generation)return;
                if((sub.Attributes&FileAttributes.ReparsePoint)==0)FindFiles(sub.FullName,true,plan,hidden,token,false);
            }
        }catch{plan.skipped++;if(rootFolder)plan.offline=true;}
    }
    void IdleStatus(){
        if(enhancing&&!offline){ShowProgress();return;}
        status.Text=String.IsNullOrEmpty(db.DirectoryPath)?"Choose a folder to begin":offline?"Folder unavailable. Reconnect it or choose another folder.":
            "Browsing originals   ·   Auto-refresh every 25 seconds"+
            (skipped==0?"":"   ·   "+skipped+" empty or unreadable item"+(skipped==1?"":"s")+" skipped");
    }
    static readonly object scanLock=new object();
    async void Sync(bool announce,bool rescan=false){
        if(busy||(!announce&&overlay!=null))return;
        string folder=db.DirectoryPath;
        if(String.IsNullOrEmpty(folder)){IdleStatus();if(announce)Folder();return;}
        int token=++generation;
        busy=true;
        try{
            bool recurse=db.IncludeSubfolders;
            var hidden=new HashSet<string>(db.Hidden,Paths);
            if(visible.Count==0)status.Text="Opening folder…";
            var plan=await Task.Run(()=>{
                var result=new Plan();FindFiles(folder,recurse,result,hidden,token,true);return result;
            });
            if(token!=generation)return;
            offline=plan.offline;skipped=plan.skipped;
            var old=db.Shots.ToDictionary(s=>s.FileName,Paths);
            var queue=new List<Shot>();
            var nextView=new List<Shot>();
            foreach(var entry in plan.files){
                Shot item;
                if(!old.TryGetValue(entry.FileName,out item)){
                    item=entry;db.Shots.Add(item);
                }else if(item.Stamp!=entry.Stamp||item.Size!=entry.Size){
                    item.Hash=entry.Hash;item.Stamp=entry.Stamp;item.Size=entry.Size;
                    item.Text="";item.Palette="";item.OcrStatus=entry.OcrStatus;
                    item.EnhancedVersion=null;item.EnhancedText=null;
                    item.MathVersion=null;item.FoundMath=null;
                    item.W=item.H=0;
                    if(!item.Manual)item.Category="Other";
                }
                nextView.Add(item);
                if(item.Pending||rescan||!File.Exists(Library.Thumb(item.Hash)))queue.Add(item);
            }
            bool changed=visible.Count!=nextView.Count||!visible.SequenceEqual(nextView);
            visible.Clear();visible.AddRange(nextView);
            if(changed||queue.Count>0||announce||offline)Rebuild(true);
            // Photos are browsable now. Only recognition and cache creation remain.
            int done=0;
            string lang=db.Language;
            foreach(var item in queue.OrderByDescending(x=>x.Stamp)){
                if(token!=generation)return;
                status.Text="Reading text in the background   ·   "+(++done)+" of "+queue.Count;
                string file=item.FileName;
                Shot next;
                try{next=await Task.Run(()=>{lock(scanLock){return token==generation?Library.Scan(file,lang):null;}});}
                catch{
                    if(token!=generation)return;
                    skipped++;if(item.Pending)visible.Remove(item);continue;
                }
                if(token!=generation||next==null)return;
                if(rescan||item.Hash!=next.Hash){item.EnhancedVersion=null;item.EnhancedText=null;item.MathVersion=null;item.FoundMath=null;}
                item.Hash=next.Hash;item.Text=next.Text;item.Palette=next.Palette;item.OcrStatus=next.OcrStatus;
                item.W=next.W;item.H=next.H;item.Size=next.Size;item.Stamp=next.Stamp;
                if(!item.Manual)item.Category=next.Category;
                if(current==item&&!(Keyboard.FocusedElement is TextBox)&&!choosingAlbum&&!mathMode)ShowShot(item);
                if(done%50==0){db.Save();if(overlay==null)Rebuild(true);}
            }
            if(queue.Count>0){db.Save();Prune();Rebuild(true);}
            if(announce)Toast(offline?"Folder unavailable":"Folder refreshed");
        }catch(Exception ex){if(token==generation)Toast(ex.Message);}
        finally{if(token==generation){busy=false;IdleStatus();if(visible.Count==0)Rebuild();Enhance();}}
    }
    void Prune(){
        var active=new HashSet<string>(db.Shots.Select(s=>s.Hash));
        foreach(var path in Directory.GetFiles(Library.Root,"*.jpg")){
            string name=Path.GetFileNameWithoutExtension(path);
            if(Regex.IsMatch(name,"^[A-F0-9]{64}$")&&!active.Contains(name)){
                try{File.Delete(path);}catch{}
            }
        }
    }
    void Settings(){
        var list=Stack(false,Txt("Picture folder",16,White,true),At(Paragraph("Browse images in place. The app remembers your last folder and checks it for changes every 25 seconds."),0,6,0,10));
        list.Children.Add(At(Field(Paragraph(String.IsNullOrEmpty(db.DirectoryPath)?"No folder selected":db.DirectoryPath)),0,0,0,8));
        list.Children.Add(Stack(true,Btn("\uE8B7","Choose folder",Folder),At(Btn("\uE81C","Recent folders",FolderMenu),10)));
        if(db.Hidden.Any(InView))list.Children.Add(At(Btn("\uE7B3","Show hidden pictures",()=>{
            db.Hidden.RemoveAll(InView);OpenFolder(db.DirectoryPath);
        }),0,10));
        list.Children.Add(At(Txt("Text recognition",16,White,true),0,23,0,6));
        var indexMath=Btn("\uE9D9",RapidReader.Detector.Unavailable?"Retry math detection":db.PauseMath?"Start math indexing":"Pause math indexing",()=>{
            if(RapidReader.Detector.Unavailable){RapidReader.Detector.Retry();db.PauseMath=false;}
            else db.PauseMath=!db.PauseMath;
            db.Save();IdleStatus();Settings();Enhance();
        });
        indexMath.IsEnabled=RapidReader.Detector.Installed;
        list.Children.Add(At(Paragraph(MathProgress()+"  ·  Ctrl+M opens handwriting search. The detector checks up to six equations per screenshot."),0,6));
        list.Children.Add(At(indexMath,0,8,0,8));
        string mode=!RapidReader.Installed?"Windows OCR  ·  model pack missing":RapidReader.Unavailable?"Retry PP-OCRv6":db.WindowsOnly?"Windows OCR  ·  enable PP-OCRv6":"PP-OCRv6 enabled  ·  pause";
        var toggle=Btn("\uE9D9",mode,()=>{
            if(RapidReader.Unavailable){RapidReader.Retry();db.WindowsOnly=false;}
            else db.WindowsOnly=!db.WindowsOnly;
            db.Save();IdleStatus();Settings();Enhance();
        },!db.WindowsOnly);
        toggle.IsEnabled=RapidReader.Installed;
        list.Children.Add(At(toggle,0,6,0,8));
        list.Children.Add(Paragraph("Windows reads new pictures first. PP-OCRv6 improves them locally in the background, starting with the open picture. Both results stay searchable. You can pause and resume at any time."));
        list.Children.Add(At(Paragraph("Set the Windows fallback language below. Rescan to start both passes again."),0,10));
        var langs=new[]{""}.Concat(Library.Languages()).ToArray();
        var lang=Btn("\uE774",db.Language==""?"Windows default":db.Language,()=>{
            if(busy){Toast("A scan is running");return;}
            db.Language=langs[(Array.IndexOf(langs,db.Language)+1)%langs.Length];db.Save();Settings();
        });
        lang.ToolTip="Click to cycle through installed languages";
        list.Children.Add(At(Stack(true,lang,At(Btn("\uE72C","Rescan folder",()=>{if(!busy){Dismiss();Sync(true,true);}else Toast("A scan is running");}),10)),0,12));
        list.Children.Add(At(Txt("Privacy & storage",16,White,true),0,24,0,6));
        list.Children.Add(Paragraph("Text, notes, paths and previews are stored unencrypted in the local “Graveyard data” folder. Use Open data folder below to find it. Keep this folder private. Previously opened folders keep their search cache."));
        list.Children.Add(At(Btn("\uE8B7","Open data folder",()=>Process.Start("explorer.exe","\""+Library.Root+"\"")),0,12));
        list.Children.Add(At(Paragraph("Ctrl K   Search     ·     Ctrl O   Choose folder\n←  →   Browse     ·     F   Favorite     ·     Esc   Close"),0,22));
        Modal("Settings",list,530);
    }
}
