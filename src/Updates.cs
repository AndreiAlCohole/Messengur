using System;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Reflection;
using System.Diagnostics;
using System.Threading.Tasks;
using CancellationToken=System.Threading.CancellationToken;
using CancellationTokenSource=System.Threading.CancellationTokenSource;
using System.Windows.Forms;

[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]
[assembly: AssemblyVersion("1.2.2.0")]
[assembly: AssemblyFileVersion("1.2.2.0")]

static class Updates {
    const string Root="https://raw.githubusercontent.com/AndreiAlCohole/Messengur/main/";
    internal static readonly Version Current=typeof(Updates).Assembly.GetName().Version;
    internal static string Hash(byte[] bytes){
        using(var alg=SHA256.Create())return BitConverter.ToString(alg.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();
    }
    static byte[] Fetch(string name,int max,CancellationToken cancel){
        // SystemDefault is zero even when compiling against older reference assemblies.
        ServicePointManager.SecurityProtocol=(SecurityProtocolType)0;
        try{return Request(name,max,cancel);}
        catch(WebException ex){
            if(ex.Status!=WebExceptionStatus.SecureChannelFailure || cancel.IsCancellationRequested)throw;
            ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
            try{return Request(name,max,cancel);}
            finally{ServicePointManager.SecurityProtocol=(SecurityProtocolType)0;}
        }
    }
    static byte[] Request(string name,int max,CancellationToken cancel){
        var req=(HttpWebRequest)WebRequest.Create(Root+name);
        req.AllowAutoRedirect=false;
        req.Timeout=req.ReadWriteTimeout=15000;
        req.UserAgent="messengur/"+Current;
        cancel.ThrowIfCancellationRequested();
        using(cancel.Register(req.Abort))
        using(var res=(HttpWebResponse)req.GetResponse()){
            if(res.StatusCode!=HttpStatusCode.OK || res.ContentLength>max)throw new InvalidDataException("Błąd pobierania.");
            using(var src=res.GetResponseStream())
            using(var buf=new MemoryStream()){
                byte[] chunk=new byte[16384];
                int n;
                while((n=src.Read(chunk,0,chunk.Length))>0){
                    if(buf.Length+n>max)throw new InvalidDataException("Za duży plik.");
                    buf.Write(chunk,0,n);
                }
                return buf.ToArray();
            }
        }
    }
    internal static Version Parse(string manifest,out string digest){
        var fields=manifest.Trim().Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        Version v;
        if(fields.Length!=2 || !Version.TryParse(fields[0],out v) || v.Revision<0 ||
           !System.Text.RegularExpressions.Regex.IsMatch(fields[1],"^[a-f0-9]{64}$"))
            throw new InvalidDataException("Niepoprawny plik update.txt.");
        digest=fields[1]; return v;
    }
    internal static byte[] Download(CancellationToken cancel){
        string digest;
        Version v=Parse(System.Text.Encoding.ASCII.GetString(Fetch("update.txt",256,cancel)),out digest);
        if(v<=Current)return null;
        byte[] binary=Fetch("messengur.exe",16777216,cancel);
        if(Hash(binary)!=digest)throw new InvalidDataException("Niezgodna suma SHA-256. Spróbuj później.");
        return binary;
    }
    internal static void Schedule(byte[] data){
        string exe=Application.ExecutablePath;
        if(!Path.GetFileName(exe).Equals("messengur.exe",StringComparison.OrdinalIgnoreCase))throw new IOException("Przywróć nazwę messengur.exe.");
        string id=Guid.NewGuid().ToString("N");
        string helper=Path.Combine(Path.GetDirectoryName(exe),"messengur-update-"+id+".exe");
        File.Copy(exe,helper);
        using(var file=new FileStream(helper+".tmp",FileMode.CreateNew,FileAccess.Write))file.Write(data,0,data.Length);
        if(AssemblyName.GetAssemblyName(helper+".tmp").Version<=Current)throw new InvalidDataException("Wersja pliku nie jest nowsza.");
        Process.Start(new ProcessStartInfo(helper,"--finish "+Process.GetCurrentProcess().Id+" "+Hash(data)){UseShellExecute=false});
    }
    internal static void Clean(){
        string marker=Application.ExecutablePath+".cleanup";
        try{
            if(!File.Exists(marker))return;
            string name=File.ReadAllText(marker);
            if(!System.Text.RegularExpressions.Regex.IsMatch(name,@"^messengur-update-[a-f0-9]{32}\.exe$"))return;
            File.Delete(Path.Combine(Path.GetDirectoryName(marker),name));File.Delete(marker);
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    internal static bool Finish(){
        string exe=Application.ExecutablePath;
        if(!System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileName(exe),@"^messengur-update-[a-f0-9]{32}\.exe$"))return false;
        string[] args=Environment.GetCommandLineArgs();
        if(args.Length!=4||args[1]!="--finish")return true;
        try{
            try{using(var parent=Process.GetProcessById(int.Parse(args[2])))if(!parent.WaitForExit(30000))throw new TimeoutException();}
            catch(ArgumentException){}
            string target=Path.Combine(Path.GetDirectoryName(exe),"messengur.exe");
            using(var mutex=new System.Threading.Mutex(false,@"Local\DeskChat_1")){
                try{if(!mutex.WaitOne(5000))throw new IOException("Aplikacja jest nadal otwarta.");}
                catch(System.Threading.AbandonedMutexException){}
                try{
                    if(Hash(File.ReadAllBytes(exe+".tmp"))!=args[3] ||
                       Hash(File.ReadAllBytes(exe))!=Hash(File.ReadAllBytes(target)) ||
                       AssemblyName.GetAssemblyName(exe+".tmp").Version<=Current)throw new InvalidDataException();
                    File.Replace(exe+".tmp",target,target+".previous");
                    File.WriteAllText(target+".cleanup",Path.GetFileName(exe));
                }finally{mutex.ReleaseMutex();}
            }
        }catch(Exception e){MessageBox.Show("Nie udało się zainstalować aktualizacji. "+e.Message,"messengur");}
        return true;
    }
}
partial class Messengur {
    readonly Timer updateTimer=new Timer{Interval=6*60*60*1000};
    bool automatic=true,checking;
    byte[] pending;
    CancellationTokenSource background;
    void ConfigureUpdates(bool enabled){
        bool start=!automatic && enabled;
        if(automatic && !enabled){
            if(background!=null)background.Cancel();
            pending=null;
        }
        automatic=enabled;
        updateTimer.Enabled=enabled;
        if(start)CheckUpdates(false);
    }
    async void CheckUpdates(bool manual){
        if(checking || pending!=null){
            if(manual)MessageBox.Show(dialog??this,checking?"Trwa sprawdzanie.":"Aktualizacja czeka na zakończenie aplikacji.");
            return;
        }
        checking=true;
        var source=new CancellationTokenSource();
        if(!manual)background=source;
        try{
            var data=await Task.Run(()=>Updates.Download(source.Token));
            if(source.IsCancellationRequested || IsDisposed || (!automatic && !manual))return;
            pending=data;
            if(data!=null)tray.ShowBalloonTip(5000,"messengur","Aktualizacja zostanie zainstalowana po wybraniu Zakończ.",ToolTipIcon.Info);
            if(manual)MessageBox.Show(dialog??this,data==null?"Wersja jest aktualna.":"Pobrano aktualizację. Wybierz Zakończ w menu ikony obok zegara i uruchom aplikację ponownie.","messengur");
        }catch(Exception ex){
            if(manual && !IsDisposed){
                var err=ex as WebException;
                string detail=ex.Message;
                if(err!=null && (err.Status==WebExceptionStatus.SecureChannelFailure || err.Status==WebExceptionStatus.TrustFailure))
                    detail="Nie udało się nawiązać bezpiecznego połączenia z raw.githubusercontent.com. Sprawdź datę i godzinę systemu oraz dostęp do tej domeny w sieci.\n\n"+err.Status;
                MessageBox.Show(dialog??this,"Nie udało się sprawdzić aktualizacji.\n"+detail,"messengur");
            }
        }finally{checking=false;if(!manual)background=null;source.Dispose();}
    }
    void InitUpdates(){
        Updates.Clean();
        updateTimer.Tick+=(s,e)=>CheckUpdates(false);
        updateTimer.Enabled=automatic;
        if(automatic)CheckUpdates(false);
    }
    void EndUpdates(){
        if(background!=null)background.Cancel();
        updateTimer.Dispose();
        if(pending!=null)try{Updates.Schedule(pending);}catch(Exception e){MessageBox.Show("Błąd aktualizacji. "+e.Message);}
    }
}
