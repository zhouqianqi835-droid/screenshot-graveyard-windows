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
    const string DetectorVersion="MFD-1.5-v1";
    string MathProgress(){
        if(!RapidReader.Detector.Installed)return "Math indexing not installed";
        return "Equations checked in "+visible.Count(x=>x.MathVersion==DetectorVersion)+" of "+visible.Count+
            (db.PauseMath?"  ·  paused":RapidReader.Detector.Unavailable?"  ·  unavailable":"");
    }
    void ShowProgress(){
        int count=visible.Count(x=>x.Enhanced);
        status.Text="Text "+count+" / "+visible.Count+"   ·   "+MathProgress()+"   ·   Pause in Settings";
    }
    // This queue is independent of the initial Windows pass and the folder timer.
    // Avoid committing stale results if the user changes folders or replaces an image.
    async void Enhance(){
        if(enhancing||shuttingDown||offline)return;
        enhancing=true;
        int unsaved=0;
        var attempted=new HashSet<Shot>();
        try{
            while(!shuttingDown&&!offline){
                bool textOn=!db.WindowsOnly&&RapidReader.Installed&&!RapidReader.Unavailable;
                bool mathOn=!db.PauseMath&&RapidReader.Detector.Installed&&!RapidReader.Detector.Unavailable;
                if(!textOn&&!mathOn)break;
                if(inkOpen){await Task.Delay(350);continue;}
                Func<Shot,bool> needed=x=>!x.Pending&&!attempted.Contains(x)&&
                    ((textOn&&!x.Enhanced)||(mathOn&&x.MathVersion!=DetectorVersion));
                Shot item=current!=null&&visible.Contains(current)&&needed(current)?current:
                    visible.Where(needed).OrderByDescending(x=>x.Category=="Study").ThenByDescending(x=>x.Stamp).FirstOrDefault();
                if(item==null)break;
                attempted.Add(item);
                if(!busy)ShowProgress();
                string hash=item.Hash,file=item.FileName;
                long stamp=item.Stamp,size=item.Size;
                string result=null,detected=null;
                bool doText=textOn&&!item.Enhanced,doMath=mathOn&&item.MathVersion!=DetectorVersion;
                try{
                    bool valid=await Task.Run(()=>{
                        var info=new FileInfo(file);
                        if(!info.Exists||info.Length!=size||info.LastWriteTimeUtc.Ticks!=stamp)return false;
                        var frame=Library.Read(file,3200);
                        if(doMath)detected=RapidReader.Detector.Read(frame);
                        if(doText&&!shuttingDown)result=RapidReader.Read(frame);
                        info.Refresh();
                        return info.Exists&&info.Length==size&&info.LastWriteTimeUtc.Ticks==stamp;
                    });
                    if(!valid)continue;
                }catch{continue;}
                if(shuttingDown)return;
                if((result==null&&detected==null)||item.Hash!=hash||item.Stamp!=stamp||!visible.Contains(item))continue;
                if(detected!=null){item.FoundMath=detected;item.MathVersion=DetectorVersion;}
                if(result!=null){item.EnhancedText=result;item.EnhancedVersion=RapidReader.Version;}
                if(result!=null&&!item.Manual&&item.HasEnhancedText){
                    item.Category=Library.Classify(Regex.Replace(item.Title,"[_-]"," ")+" "+result);
                }
                if(!item.Manual&&item.Category=="Other"&&!String.IsNullOrWhiteSpace(item.FoundMath))item.Category="Study";
                unsaved++;
                if(current==item&&!choosingAlbum&&!mathMode&&boxLayer==null&&!(Keyboard.FocusedElement is TextBox))ShowShot(item);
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
                RapidReader.Detector.Stop();
                if(!busy)IdleStatus();
                if(RapidReader.Unavailable)Toast("Using Windows OCR. Retry PP-OCRv6 in Settings.");
                else if(RapidReader.Detector.Unavailable)Toast("Math detection paused. Retry in Settings.");
            }
        }
    }
}
