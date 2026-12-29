using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Text;
using System.Globalization;

static class Bundle {
    internal const int PartSize=600000;
    internal static readonly string[] Files={
        "Microsoft.Web.WebView2.Core.dll","Microsoft.Web.WebView2.WinForms.dll","WebView2Loader.dll",
        "LICENSE.txt","NOTICE.txt","widget/WindowsAppSDK-NOTICE.txt","widget/WindowsAppSDK-license.txt",
        "widget/install.cmd","widget/remove.cmd","widget/WinW.cmd",
        "widget/package/MessengurWidget.exe","widget/package/MessengurWidget.dll",
        "widget/package/MessengurWidget.deps.json","widget/package/MessengurWidget.runtimeconfig.json",
        "widget/package/Microsoft.Windows.SDK.NET.dll","widget/package/Microsoft.Windows.Widgets.Projection.dll",
        "widget/package/WinRT.Runtime.dll","widget/package/Public/Icon.png","widget/package/Public/Tile.png",
        "widget/package/Public/Store.png","widget/package/Public/Chat.png","widget/package/Public/Preview.png",
        "widget/package/AppxManifest.xml","messengur.exe","update.txt","bundle.version"
    };
    public static string Local(string root,string relative){
        var result=root;
        foreach(var part in relative.Split(new[]{'/'})){
            result=Path.Combine(result,part);
            if((File.Exists(result)||Directory.Exists(result)) && (File.GetAttributes(result)&FileAttributes.ReparsePoint)!=0)
                throw new IOException("Łącze zamiast pliku: "+relative);
        }
        return result;
    }
    internal static bool Complete(string root,Version version){
        var marker=Local(root,"bundle.version");
        if(!File.Exists(marker) || File.ReadAllText(marker).Trim()!=version.ToString())return false;
        return Files.All(p=>File.Exists(Local(root,p)));
    }
    public static void Validate(byte[] data,string folder,Version expected){
        using(var z=new ZipArchive(new MemoryStream(data,false),ZipArchiveMode.Read)){
            if(z.Entries.Count!=Files.Length)throw new InvalidDataException("Niepoprawna liczba plików.");
            long total=0;
            foreach(string item in Files){
                var entry=z.GetEntry(item);
                if(entry==null || entry.Length<1 || entry.Length>48000000 || (total+=entry.Length)>96000000)
                    throw new InvalidDataException("Brak lub błędny rozmiar: "+item);
                var path=Local(folder,item);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                using(var input=entry.Open())
                using(var output=new FileStream(path,FileMode.CreateNew,FileAccess.Write)){
                    byte[] buf=new byte[32768]; int n;
                    while((n=input.Read(buf,0,buf.Length))>0){
                        if(output.Length+n>entry.Length)throw new InvalidDataException();
                        output.Write(buf,0,n);
                    }
                    if(output.Length!=entry.Length)throw new InvalidDataException();
                }
            }
        }
        string sha;
        var app=Local(folder,"messengur.exe");
        if(!Complete(folder,expected) || AssemblyName.GetAssemblyName(app).Version!=expected ||
           Updates.Parse(File.ReadAllText(Local(folder,"update.txt")),out sha)!=expected ||
           Updates.Hash(File.ReadAllBytes(app))!=sha)throw new InvalidDataException("Niespójna wersja pakietu.");
    }
    internal static bool Widget(string root,bool register){
        // No user-controlled path is interpolated into the command.
        string script="$ErrorActionPreference='Stop'; $p=Get-AppxPackage -Name AndreiAlCohole.MessengurWidget; "+
          "if(!$p){exit 10}; $d=[IO.Path]::GetFullPath((Join-Path $pwd.Path 'widget\\package')); "+
          "if($p.InstallLocation.TrimEnd('\\') -ne $d){exit 11}; "+
          (register?
          "Add-AppxPackage -Register (Join-Path $d 'AppxManifest.xml') -ForceApplicationShutdown -ErrorAction Stop; "+
          "$p=Get-AppxPackage -Name AndreiAlCohole.MessengurWidget; if(!$p -or $p.Status -ne 'Ok'){exit 12}; ":"")+
          "exit 0";
        string shell=Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe");
        var info=new ProcessStartInfo(shell,"-NoProfile -NonInteractive -Command \""+script+"\""){
            WorkingDirectory=root,CreateNoWindow=true,UseShellExecute=false};
        using(var ps=Process.Start(info)){
            ps.WaitForExit();
            if(ps.ExitCode==0)return true;
            if(!register && (ps.ExitCode==10||ps.ExitCode==11))return false;
            throw new IOException("Błąd obsługi Win+W ("+ps.ExitCode+"). Sprawdź widget\\WinW.cmd.");
        }
    }
    static void StopWidget(string root){
        string path=Local(root,"widget/package/MessengurWidget.exe");
        foreach(var proc in Process.GetProcessesByName("MessengurWidget"))using(proc){
            try{
                if(proc.SessionId!=Process.GetCurrentProcess().SessionId ||
                   !String.Equals(proc.MainModule.FileName,path,StringComparison.OrdinalIgnoreCase))continue;
                proc.Kill();
                if(!proc.WaitForExit(8000))throw new IOException("Nie udało się zamknąć widżetu.");
            }catch(InvalidOperationException){}
        }
    }
    internal static void Apply(string root,string staging,string backup,Action register){
        var changed=new Stack<string>();
        try{
            foreach(var item in Files){
                string dest=Local(root,item),source=Local(staging,item),old=Local(backup,item);
                Directory.CreateDirectory(Path.GetDirectoryName(dest));
                if(File.Exists(dest)){
                    if(Updates.Hash(File.ReadAllBytes(dest))==Updates.Hash(File.ReadAllBytes(source)))continue;
                    Directory.CreateDirectory(Path.GetDirectoryName(old));
                    File.Replace(source,dest,old);
                }else File.Move(source,dest);
                changed.Push(item);
            }
            if(register!=null)register();
        }catch(Exception error){
            bool failed=false;
            while(changed.Count>0){
                string item=changed.Pop();
                try{
                    string dest=Local(root,item),old=Local(backup,item);
                    if(File.Exists(old))File.Replace(old,dest,null);
                    else File.Delete(dest);
                }catch(Exception){failed=true;}
            }
            throw new IOException(error.Message+(failed?" Sprawdź kopię w "+backup:" Cofnięto zmiany plików."),error);
        }
    }
    public static void Install(string exe,string digest,Version version){
        var root=Path.GetDirectoryName(exe);
        var target=Local(root,"messengur.exe");
        byte[] data=File.ReadAllBytes(exe+".tmp");
        if(Updates.Hash(data)!=digest || version<Updates.Current ||
            Updates.Hash(File.ReadAllBytes(exe))!=Updates.Hash(File.ReadAllBytes(target)))throw new InvalidDataException();
        string staging=exe+".stage",backup=Path.Combine(root,"messengur-backup-"+Guid.NewGuid().ToString("N"));
        try{
            Validate(data,staging,version);
            bool registered=Directory.Exists(Path.Combine(root,"widget","package")) && Widget(root,false);
            var widgetChanged=Files.Any(p=>p.StartsWith("widget/package/",StringComparison.Ordinal) &&
                 (!File.Exists(Local(root,p)) || Updates.Hash(File.ReadAllBytes(Local(root,p)))!=Updates.Hash(File.ReadAllBytes(Local(staging,p)))));
            Action refresh=null;
            if(registered && widgetChanged){
                StopWidget(root);
                refresh=delegate{Widget(root,true);};
            }
            Apply(root,staging,backup,refresh);
        }finally{
            try{if(Directory.Exists(staging))Directory.Delete(staging,true);}catch(IOException){}
            try{File.Delete(exe+".tmp");}catch(IOException){}
        }
    }
}
