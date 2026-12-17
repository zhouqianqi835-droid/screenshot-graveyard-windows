using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Media.Imaging;

static class RapidReader {
    internal static string Folder=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"OCR Engine");
    public const string Version="PP-OCRv6 Small";
    static readonly LocalModel reader=new LocalModel("reader.py");
    public static readonly LocalModel Formulas=new LocalModel("formula.py");
    public static readonly LocalModel Detector=new LocalModel("detect_math.py");
    public static readonly LocalModel Ink=new LocalModel("formula.py");
    public static bool Installed {get{return reader.Installed;}}
    public static bool Unavailable {get{return reader.Unavailable;}}
    public static void Retry(){reader.Retry();}
    public static void Stop(){reader.Stop();}
    public static string Read(BitmapSource image){return reader.Read(image);}
}

sealed class LocalModel {
    readonly string script;
    public LocalModel(string filename){script=filename;}
    string Folder {get{return RapidReader.Folder;}}
    public bool Installed {get{return File.Exists(Path.Combine(Folder,"python.exe"))&&File.Exists(Path.Combine(Folder,script));}}
    Process worker;
    int failures;
    public bool Unavailable {get{return failures>=2;}}
    public void Retry(){failures=0;}
    public void Stop(){
        var process=worker;worker=null;
        if(process==null)return;
        try{if(!process.HasExited)process.Kill();}catch{}
        process.Dispose();
    }
    // The scanner serializes calls. Keep the model hot across images.
    public string Read(BitmapSource image){
        if(Unavailable||!Installed)return null;
        try{
            if(worker==null||worker.HasExited){
                Stop();
                var start=new ProcessStartInfo(Path.Combine(Folder,"python.exe"),"-I -B "+script){
                    WorkingDirectory=Folder, UseShellExecute=false, CreateNoWindow=true,
                    RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true};
                worker=Process.Start(start);
                worker.BeginErrorReadLine();
                try{worker.PriorityClass=ProcessPriorityClass.BelowNormal;}catch{}
            }
            var p=worker;
            var pixels=new FormatConvertedBitmap(image,PixelFormats.Bgr24,null,0);
            int w=pixels.PixelWidth,h=pixels.PixelHeight;
            var bytes=new byte[w*h*3];
            pixels.CopyPixels(bytes,w*3,0);
            var answer=Task.Run(()=>{
                var pipe=p.StandardInput.BaseStream;
                var writer=new BinaryWriter(pipe);
                writer.Write(w);writer.Write(h);writer.Write(bytes);writer.Flush();
                return p.StandardOutput.ReadLine();
            });
            if(!answer.Wait(90000))throw new TimeoutException();
            string line=answer.Result;
            if(line==null||!line.StartsWith("OK:",StringComparison.Ordinal))throw new InvalidDataException();
            failures=0;
            var value=Encoding.UTF8.GetString(Convert.FromBase64String(line.Substring(3)));
            return System.Text.RegularExpressions.Regex.Replace(value,@"[\x00-\x08\x0B\x0C\x0E-\x1F\uFFFE\uFFFF]","").Trim();
        }catch{
            failures++;Stop();return null;
        }
    }
}
