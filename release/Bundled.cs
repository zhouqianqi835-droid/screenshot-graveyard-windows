using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

partial class Graveyard {
    internal static int StartPackaged(string[] args){
        Library.Root=Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"..","Graveyard data"));
        if(args.Length!=1||args[0]!="--verify"){Main();return 0;}
        try{
            Library.Root=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Check data");
            new Application();
            var window=new Graveyard();
            window.refresh.Stop();window.Rebuild();
            var page=(FrameworkElement)window.Content;
            var size=new Size(1280,830);
            page.Measure(size);page.Arrange(new Rect(size));page.UpdateLayout();
            var image=new DrawingVisual();
            using(var dc=image.RenderOpen()){
                dc.DrawRectangle(Brushes.White,null,new Rect(0,0,760,150));
                dc.DrawText(new FormattedText("Screenshot search test",System.Globalization.CultureInfo.InvariantCulture,
                    FlowDirection.LeftToRight,new Typeface("Arial"),48,Brushes.Black,1.0),new Point(50,40));
            }
            var sample=new RenderTargetBitmap(760,150,96,96,PixelFormats.Pbgra32);
            sample.Render(image);sample.Freeze();
            string text=RapidReader.Read(sample);
            if(text==null||text.IndexOf("search",StringComparison.OrdinalIgnoreCase)<0)throw new Exception("Text OCR failed: "+text);
            RapidReader.Stop();
            var formula=Typeset(@"x^2+y^2=z^2");
            var drawing=new DrawingVisual();
            using(var dc=drawing.RenderOpen()){
                dc.DrawRectangle(Brushes.White,null,new Rect(0,0,560,160));
                dc.PushTransform(new MatrixTransform(4,0,0,4,44,36));
                dc.DrawGeometry(Brushes.Black,null,formula);dc.Pop();
            }
            var equation=new RenderTargetBitmap(560,160,96,96,PixelFormats.Pbgra32);
            equation.Render(drawing);equation.Freeze();
            var result=RapidReader.Formulas.Read(equation);
            RapidReader.Formulas.Stop();
            if(String.IsNullOrWhiteSpace(result)||!result.Contains("2"))throw new Exception("Equation OCR failed: "+result);
            if(RapidReader.Detector.Read(equation)==null)throw new Exception("Equation detection failed.");
            File.WriteAllText("check-result.txt","Window and model checks passed.\r\n"+text+"\r\n"+result);
            return 0;
        }catch(Exception ex){File.WriteAllText("check-result.txt",ex.ToString());return 1;}
        finally{RapidReader.Stop();RapidReader.Formulas.Stop();RapidReader.Detector.Stop();}
    }
}

class BundledApp {
    [STAThread] static int Main(string[] args){return Graveyard.StartPackaged(args);}
}
