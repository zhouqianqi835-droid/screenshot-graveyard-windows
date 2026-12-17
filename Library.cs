using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Xml.Serialization;
using Windows.Graphics.Imaging; using BitmapFrame=System.Windows.Media.Imaging.BitmapFrame;
using Windows.Media.Ocr;
using Windows.Storage.Streams;

public class Shot {
    public string FileName, Hash, Text, Category, Note, Palette, OcrStatus;
    public string EnhancedText, EnhancedVersion, Formulas;
    public string FoundMath, MathVersion;
    internal string MathRaw, MathCanonical;
    public bool Enhanced {get{return EnhancedVersion==RapidReader.Version;}}
    public bool HasEnhancedText {get{return Enhanced&&!String.IsNullOrWhiteSpace(EnhancedText);}}
    public bool Star, Manual;
    public long Stamp, Size;
    public int W,H;
    public bool Pending {get{return Hash!=null&&Hash.StartsWith("pending:",StringComparison.Ordinal);}}
    public string Title { get {return Path.GetFileNameWithoutExtension(FileName);} }
    public DateTime Date { get {return new DateTime(Stamp,DateTimeKind.Utc).ToLocalTime();} }
    public string Search {get {return Title+" "+Note+" "+Category+" "+Text+" "+EnhancedText+" "+Palette+" "+Formulas+" "+FoundMath;}}
}
public class Library {
    public List<string> Folders=new List<string>();
    public string DirectoryPath="";
    public bool IncludeSubfolders=true;
    public bool WindowsOnly;
    public bool PauseMath;
    public List<string> Hidden=new List<string>();
    public List<Shot> Shots=new List<Shot>();
    public string Language="";
    public static string Root=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Graveyard data");
    static string Index {get{return Path.Combine(Root,"library.xml");}}
    static XmlSerializer serializer=new XmlSerializer(typeof(Library));
    public static Library Load(){
        Directory.CreateDirectory(Root);
        if(!File.Exists(Index))return new Library();
        using(var f=File.OpenRead(Index))return (Library)serializer.Deserialize(f);
    }
    public void Save(){
        using(var f=File.Create(Index+".tmp"))serializer.Serialize(f,this);
        if(File.Exists(Index)) File.Replace(Index+".tmp",Index,null);
        else File.Move(Index+".tmp",Index);
    }
    public static string Thumb(string hash){return Path.Combine(Root,hash+".jpg");}
    public static bool Supported(string path){return Regex.IsMatch(path,@"\.(png|jpe?g|bmp|gif|tiff?)$",RegexOptions.IgnoreCase);}
    public static readonly string[] Albums={"Code","Conversations","Receipts","Products","Memes","Study","Documents","Other"};
    public static string Classify(string value){
        string s=value.ToLowerInvariant();
        string[] patterns={
            @"\b(receipt|subtotal|invoice|payment method|order total|tax amount|order confirmation|total paid|amount due|收据|发票)\b",
            @"\b(function|const|import|return|async|class|public|def|npm|git|console|localhost|exception|python|typescript|terminal)\b|=>|</\w+>|\.js\b|\.py\b|[{}];",
            @"\b(chat|discord|whatsapp|messages?|imessage|messenger|sent|delivered|yesterday at|typing|online now|replied|telegram|dm)\b|微信",
            @"\b(add to (bag|cart|basket)|buy now|in stock|free shipping|reviews|shop now|wishlist|product|checkout|amazon)\b|[$€£]\s?\d+|购物车",
            @"\b(meme|pov|literally nobody|me when|when you|starter pack|be like|meanwhile)\b"};
        int[] order={2,0,1,3,4};
        for(int i=0;i<patterns.Length;i++)if(Regex.IsMatch(s,patterns[i]))return Albums[order[i]];
        if(Regex.IsMatch(s,@"\b(question|chapter|example|assignment|exercise|lecture|solution|equation|figure|calculate|explain|solve|find the|points|problem|evaluate|answer|theorem|derive|formula|diagram|semester|velocity|determine|algebra|integral|derivative)\b"))return "Study";
        return value.Length>=310?"Documents":"Other";
    }

    public static BitmapSource Read(string file,int limit){
        using(var stream=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
            var frame=BitmapFrame.Create(stream,BitmapCreateOptions.DelayCreation,BitmapCacheOption.None);
            int w=frame.PixelWidth,h=frame.PixelHeight;
            if(w<1||h<1||(long)w*h>120000000)throw new InvalidDataException("Image too large");
            stream.Position=0;
            var image=new BitmapImage();
            image.BeginInit();
            image.CacheOption=BitmapCacheOption.OnLoad;
            image.StreamSource=stream;
            if(Math.Max(w,h)>limit){
                if(w>h)image.DecodePixelWidth=limit;
                else image.DecodePixelHeight=limit;
            }
            image.EndInit();
            image.Freeze();
            return image;
        }
    }
    static string Recognize(BitmapSource src,string lang){
        var engine=String.IsNullOrEmpty(lang)?OcrEngine.TryCreateFromUserProfileLanguages():OcrEngine.TryCreateFromLanguage(new Windows.Globalization.Language(lang));
        if(engine==null)throw new InvalidOperationException();
        var pixels=new FormatConvertedBitmap(src,PixelFormats.Bgra32,null,0);
        int w=pixels.PixelWidth,h=pixels.PixelHeight;
        byte[] data=new byte[w*h*4];
        pixels.CopyPixels(data,w*4,0);
        using(var writer=new DataWriter()){
            writer.WriteBytes(data);
            using(var image=SoftwareBitmap.CreateCopyFromBuffer(writer.DetachBuffer(),BitmapPixelFormat.Bgra8,w,h,BitmapAlphaMode.Ignore)){
                var op=engine.RecognizeAsync(image);
                for(int i=0;op.Status==Windows.Foundation.AsyncStatus.Started;i++){
                    if(i>1500){op.Cancel();throw new TimeoutException();}
                    System.Threading.Thread.Sleep(20);
                }
                var result=op.GetResults();
                return String.Join(Environment.NewLine,result.Lines.Select(l=>l.Text));
            }
        }
    }
    public static string[] Languages(){
        try{return OcrEngine.AvailableRecognizerLanguages.Select(x=>x.LanguageTag).ToArray();}
        catch{return new string[0];}
    }
    static string ColorsOf(BitmapSource src){
        double scale=Math.Min(1,120.0/Math.Max(src.PixelWidth,src.PixelHeight));
        var small=new FormatConvertedBitmap(new TransformedBitmap(src,new ScaleTransform(scale,scale)),PixelFormats.Bgra32,null,0);
        byte[] p=new byte[small.PixelWidth*small.PixelHeight*4];
        small.CopyPixels(p,small.PixelWidth*4,0);
        var buckets=new Dictionary<int,int[]>();
        for(int i=0;i<p.Length;i+=4){
            if(p[i+3]<100)continue;
            int key=(p[i]>>5)*64+(p[i+1]>>5)*8+(p[i+2]>>5);
            if(!buckets.ContainsKey(key))buckets[key]=new int[4];
            var b=buckets[key];
            b[0]+=p[i+2];b[1]+=p[i+1];b[2]+=p[i];b[3]++;
        }
        var chosen=new List<int[]>();
        foreach(var b in buckets.Values.OrderByDescending(a=>a[3])){
            var c=new[]{b[0]/b[3],b[1]/b[3],b[2]/b[3]};
            if(chosen.Any(t=>Math.Abs(t[0]-c[0])+Math.Abs(t[1]-c[1])+Math.Abs(t[2]-c[2])<60))continue;
            chosen.Add(c);
            if(chosen.Count>=6)break;
        }
        return String.Join(" ",chosen.Select(c=>String.Format("#{0:X2}{1:X2}{2:X2}",c[0],c[1],c[2])));
    }
    public static Shot Scan(string path,string lang){
        var file=new FileInfo(path);
        var s=new Shot{FileName=path,Stamp=file.LastWriteTimeUtc.Ticks,Size=file.Length,Text="",Note=""};
        using(var f=File.OpenRead(path)){
            using(var sha=SHA256.Create())s.Hash=BitConverter.ToString(sha.ComputeHash(f)).Replace("-","");
            f.Position=0;
            var frame=BitmapFrame.Create(f,BitmapCreateOptions.DelayCreation,BitmapCacheOption.None);
            s.W=frame.PixelWidth;s.H=frame.PixelHeight;
        }
        var src=Read(path,3200);
        try{s.Text=Recognize(src,lang);s.OcrStatus=String.IsNullOrWhiteSpace(s.Text)?"No text detected":"Text recognized";}
        catch{s.OcrStatus="Text recognition unavailable";}
        s.Category=Classify(Regex.Replace(s.Title,"[_-]"," ")+" "+s.Text);
        s.Palette=ColorsOf(src);
        if(!File.Exists(Thumb(s.Hash))){
            var encoder=new JpegBitmapEncoder{QualityLevel=86};
            encoder.Frames.Add(BitmapFrame.Create(Read(path,520)));
            using(var fs=File.Create(Thumb(s.Hash)+".tmp"))encoder.Save(fs);
            File.Move(Thumb(s.Hash)+".tmp",Thumb(s.Hash));
        }
        file.Refresh();
        if(file.LastWriteTimeUtc.Ticks!=s.Stamp||file.Length!=s.Size)throw new IOException();
        return s;
    }
}

