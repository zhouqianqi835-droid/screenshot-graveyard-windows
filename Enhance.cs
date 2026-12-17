using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Controls;
using System.Windows.Input;

partial class Graveyard {
    bool enhancing,shuttingDown;
    void ShowProgress(){
        int count=visible.Count(x=>x.Enhanced);
        status.Text="PP-OCRv6   ·   "+count+" of "+visible.Count+" checked   ·   Pause in Settings";
    }
    // This queue is independent of the initial Windows pass and the folder timer.
    // Avoid committing stale results if the user changes folders or replaces an image.
    async void Enhance(){
        if(enhancing||shuttingDown||offline||db.WindowsOnly||!RapidReader.Installed||RapidReader.Unavailable)return;
        enhancing=true;
        int unsaved=0;
        var attempted=new HashSet<Shot>();
        try{
            while(!shuttingDown&&!db.WindowsOnly&&!offline&&!RapidReader.Unavailable){
                Func<Shot,bool> needed=x=>!x.Pending&&!x.Enhanced&&!attempted.Contains(x);
                Shot item=current!=null&&visible.Contains(current)&&needed(current)?current:
                    visible.Where(needed).OrderBy(x=>!String.IsNullOrWhiteSpace(x.Text)).ThenByDescending(x=>x.Stamp).FirstOrDefault();
                if(item==null)break;
                attempted.Add(item);
                if(!busy)ShowProgress();
                string hash=item.Hash,file=item.FileName;
                long stamp=item.Stamp,size=item.Size;
                string result;
                try{
                    result=await Task.Run(()=>{
                        var info=new FileInfo(file);
                        if(!info.Exists||info.Length!=size||info.LastWriteTimeUtc.Ticks!=stamp)return null;
                        var frame=Library.Read(file,3200);
                        string value=RapidReader.Read(frame);
                        info.Refresh();
                        return info.Exists&&info.Length==size&&info.LastWriteTimeUtc.Ticks==stamp?value:null;
                    });
                }catch{continue;}
                if(shuttingDown)return;
                if(result==null||item.Hash!=hash||item.Stamp!=stamp||!visible.Contains(item))continue;
                item.EnhancedText=result;
                item.EnhancedVersion=RapidReader.Version;
                if(!item.Manual&&item.HasEnhancedText){
                    item.Category=Library.Classify(Regex.Replace(item.Title,"[_-]"," ")+" "+result);
                }
                unsaved++;
                if(current==item&&!choosingAlbum&&!mathMode&&!(Keyboard.FocusedElement is TextBox))ShowShot(item);
                if(unsaved>=10||!String.IsNullOrWhiteSpace(search.Text)){
                    db.Save();unsaved=0;
                    if(overlay==null)Rebuild(true);
                }
            }
            if(!shuttingDown&&unsaved>0){db.Save();if(overlay==null)Rebuild(true);}
        }catch(Exception){if(!shuttingDown)Toast("Could not save enhanced OCR. Check available disk space.");}
        finally{
            enhancing=false;
            if(!shuttingDown){
                RapidReader.Stop();
                if(!busy)IdleStatus();
                if(RapidReader.Unavailable)Toast("Using Windows OCR. Retry PP-OCRv6 in Settings.");
            }
        }
    }
}
