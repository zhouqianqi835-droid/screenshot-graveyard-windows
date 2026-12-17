using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

[assembly: AssemblyTitle("Screenshot Graveyard")]
[assembly: AssemblyProduct("Screenshot Graveyard")]
[assembly: AssemblyVersion("1.0.0.0")]

static class Launcher {
    const string Title="Screenshot Graveyard";
    const string Entry="Screenshot Graveyard.exe";
    const string Version="1.0.0";
    const string RuntimeUrl="https://files.pythonhosted.org/packages/98/33/be9ef68901200813fc174a06758b4ae48ca4eb58fa783280dd879d5fd048/msvc_runtime-14.51.36231-cp312-cp312-win_amd64.whl";
    const string RuntimeHash="89F70D1A37BB64164CDB09D02DD82D6B1400E1310BE2995B4ED5A9F23EFE2222";

    // Only for Windows installations missing the native C++ runtime.
    // Use an app-local copy. Never change system files or require elevation.
    static void GetRuntime(string folder){
        byte[] bytes;
        ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
        using(var client=new WebClient())bytes=client.DownloadData(RuntimeUrl);
        using(var sha=SHA256.Create()){
            if(BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","")!=RuntimeHash)
                throw new InvalidDataException("The runtime download failed its integrity check.");
        }
        using(var zip=new ZipArchive(new MemoryStream(bytes),ZipArchiveMode.Read)){
            const string prefix="msvc_runtime-14.51.36231";
            foreach(var file in new[]{"msvcp140.dll","msvcp140_1.dll","msvcp140_2.dll","msvcp140_atomic_wait.dll","msvcp140_codecvt_ids.dll"}){
                zip.GetEntry(prefix+".data/data/"+file).ExtractToFile(Path.Combine(folder,file),true);
            }
            zip.GetEntry(prefix+".dist-info/licenses/LICENSE").ExtractToFile(Path.Combine(folder,"MSVC-LICENSE.txt"),true);
        }
    }
    static void Unpack(string folder,Action<int> report){
        string root=Path.GetFullPath(folder)+Path.DirectorySeparatorChar;
        Directory.CreateDirectory(root);
        using(var data=Assembly.GetExecutingAssembly().GetManifestResourceStream("payload.zip"))
        using(var zip=new ZipArchive(data,ZipArchiveMode.Read)){
            int done=0,last=-1;
            foreach(var item in zip.Entries){
                string path=Path.GetFullPath(Path.Combine(root,item.FullName));
                if(!path.StartsWith(root,StringComparison.OrdinalIgnoreCase)||item.FullName.Contains(":"))
                    throw new InvalidDataException("Unexpected file name.");
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                item.ExtractToFile(path);
                int percent=++done*100/zip.Entries.Count;
                if(percent!=last){report(percent);last=percent;}
            }
        }
        if(!Ready(folder))throw new InvalidDataException("The app did not finish unpacking.");
    }
    static bool Ready(string folder){
        foreach(var name in new[]{Entry,"WpfMath.dll","XamlMath.Shared.dll",@"OCR Engine\python.exe",
            @"OCR Engine\reader.py",@"OCR Engine\math\encoder_model.onnx",@"OCR Engine\math\decoder_model.onnx"}){
            if(!File.Exists(Path.Combine(folder,name)))return false;
        }
        return true;
    }
    static void Prepare(string target,bool verify){
        string staging=target+".partial-"+Guid.NewGuid().ToString("N").Substring(0,8);
        if(verify){Unpack(staging,p=>{});Directory.Move(staging,target);return;}
        using(var form=new Form()){
            form.Text=Title;
            form.Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            form.StartPosition=FormStartPosition.CenterScreen;
            form.FormBorderStyle=FormBorderStyle.FixedDialog;
            form.ControlBox=false;
            form.ClientSize=new Size(475,125);
            form.BackColor=Color.FromArgb(23,22,33);
            form.ForeColor=Color.White;
            form.Font=new Font("Segoe UI",10);
            var status=new Label{Left=24,Top=20,Width=430,Height=50,Text="Preparing the gallery and offline models for first use…"};
            var progress=new ProgressBar{Left=24,Top=80,Width=427,Height=15};
            form.Controls.AddRange(new Control[]{status,progress});
            Exception error=null;
            form.Shown+=async delegate{
                try{
                    await Task.Run(()=>Unpack(staging,p=>form.BeginInvoke(new Action(()=>progress.Value=p))));
                    Directory.Move(staging,target);
                }catch(Exception ex){error=ex;}
                finally{form.Close();}
            };
            Application.Run(form);
            if(error!=null)throw error;
        }
    }
    [STAThread] static int Main(string[] args){
        bool verify=args.Length==1&&args[0]=="--verify";
        try{
            if(!Environment.Is64BitOperatingSystem)throw new InvalidOperationException("64-bit Windows is required.");
            Application.EnableVisualStyles();
            string baseDir=verify?Path.Combine(Environment.CurrentDirectory,"check-"+Guid.NewGuid().ToString("N").Substring(0,8)):
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),Title);
            string target=Path.Combine(baseDir,"app-"+Version);
            using(var mutex=new Mutex(false,@"Local\ScreenshotGraveyardLaunch-"+Version)){
                try{if(!mutex.WaitOne(0))return 2;}catch(AbandonedMutexException){}
                try{
                    if(!Ready(target)){
                        if(Directory.Exists(target))Directory.Move(target,target+".incomplete-"+Guid.NewGuid().ToString("N"));
                        Prepare(target,verify);
                    }
                    string engine=Path.Combine(target,"OCR Engine");
                    if(!verify&&(!File.Exists(Path.Combine(Environment.SystemDirectory,"msvcp140_1.dll"))||
                        !File.Exists(Path.Combine(Environment.SystemDirectory,"msvcp140.dll")))&&
                        !File.Exists(Path.Combine(engine,"MSVC-LICENSE.txt"))){
                        if(MessageBox.Show("This PC needs an extra Microsoft C++ runtime for enhanced OCR and equation recognition. Download 2 MB from PyPI into the app folder? Choose No to continue with Windows OCR.",Title,MessageBoxButtons.YesNo)==DialogResult.Yes){
                            try{GetRuntime(engine);}
                            catch(Exception){MessageBox.Show("Could not download the runtime. The gallery will open with Windows OCR. You can retry next time.",Title);}
                        }
                    }
                }finally{mutex.ReleaseMutex();}
            }
            var start=new ProcessStartInfo(Path.Combine(target,Entry),verify?"--verify":""){UseShellExecute=false,WorkingDirectory=target};
            using(var child=Process.Start(start)){
                if(verify){child.WaitForExit();return child.ExitCode;}
            }
            return 0;
        }catch(Exception ex){
            if(verify)File.WriteAllText("verify-error.txt",ex.ToString());
            else MessageBox.Show(ex.Message,Title,MessageBoxButtons.OK,MessageBoxIcon.Error);
            return 1;
        }
    }
}
