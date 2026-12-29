using System.Diagnostics;
using System.Runtime.InteropServices;
using System.IO.Pipes;
using System.Security.Principal;
using System.Text.Json;
using Microsoft.Win32.SafeHandles;
using Microsoft.Windows.Widgets.Providers;
using WinRT;

public sealed partial class ChatTile : IWidgetProvider
{
    static readonly string AppPath=Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,"..","..","messengur.exe"));
    static readonly object Gate=new();
    [DllImport("kernel32.dll")] static extern bool GetNamedPipeServerProcessId(SafePipeHandle pipe,out uint id);
    public static void Open(){
        if(File.Exists(AppPath))Process.Start(new ProcessStartInfo(AppPath){WorkingDirectory=Path.GetDirectoryName(AppPath),UseShellExecute=false});
    }
    public record View(string title,string[] lines,string token,string status);
    static string Transfer(Stream pipe,string payload){
        byte[] bytes=System.Text.Encoding.UTF8.GetBytes(payload+"\n");
        pipe.WriteAsync(bytes,0,bytes.Length).WaitAsync(TimeSpan.FromSeconds(3)).GetAwaiter().GetResult();
        using var reader=new StreamReader(pipe,System.Text.Encoding.UTF8,true,4096,true);
        return reader.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(8)).GetAwaiter().GetResult()
               ?? throw new EndOfStreamException();
    }
    static View Exchange(string token,string text){
        string step="connect";
        try{
            using var pipe=new NamedPipeClientStream(".","Messengur13."+WindowsIdentity.GetCurrent().User.Value,PipeDirection.InOut,PipeOptions.Asynchronous,TokenImpersonationLevel.Identification);
            pipe.Connect(2500);
            step="identity";
            if(!GetNamedPipeServerProcessId(pipe.SafePipeHandle,out uint pid))throw new IOException();
            using var app=Process.GetProcessById((int)pid);
            if(!string.Equals(app.MainModule.FileName,AppPath,StringComparison.OrdinalIgnoreCase)){
                TraceLog.Write("folder-mismatch");
                return new View(null,null,null,"Działa inna kopia messengur. Wybierz Zakończ obok zegara, potem kliknij Czaty tutaj.");
            }
            step="transfer";
            var raw=Transfer(pipe,JsonSerializer.Serialize(new{token,text,compose=token!=null && text==null}));
            step="parse";
            return JsonSerializer.Deserialize<View>(raw) ?? throw new InvalidDataException();
        }catch(Exception e){
            TraceLog.Write(step,e);
            string hint=step switch {
                "connect"=>"Brak połączenia. Uruchom messengur przyciskiem Czaty i kliknij Odśwież.",
                "identity"=>"Nie udało się potwierdzić aplikacji. Uruchom messengur bez uprawnień administratora.",
                "transfer"=>"Aplikacja nie zwróciła odpowiedzi. Otwórz czat i sprawdź raport WinW.cmd.",
                _=>"Nie udało się odczytać odpowiedzi aplikacji. Sprawdź wersje programu i widżetu."
            };
            if(token!=null && step=="transfer")hint="Sprawdź w aplikacji, czy wiadomość dotarła, zanim ponowisz wysyłanie.";
            return new View(null,null,null,hint+" ["+step+" "+e.HResult.ToString("X8")+"]");
        }
    }
    static string Plain(string s){
        foreach(char c in "*_[]<>$`")s=s.Replace(c.ToString(),@"\"+c);
        return s;
    }
    public static string Build(View v,bool inline=false){
        var body=new List<object>();
        var actions=new List<object>();
        bool ready=!string.IsNullOrEmpty(v?.token);
        body.Add(new{type="TextBlock",text=Plain(v?.title??"messengur"),weight="Bolder",size="Medium",maxLines=1,wrap=true});
        if(ready || v?.lines?.Length>0){
            foreach(var line in (v.lines??Array.Empty<string>()).Where(s=>!string.IsNullOrWhiteSpace(s)).TakeLast(4))
                body.Add(new{type="TextBlock",text=Plain(line),wrap=true,maxLines=2,spacing="Small",separator=true});
            if(v.lines==null || v.lines.Length==0)body.Add(new{type="TextBlock",text="Brak widocznych wiadomości tekstowych.",wrap=true});
        }
        if(!string.IsNullOrWhiteSpace(v?.status) || !ready)
            body.Add(new{type="TextBlock",text=v?.status??"Wybierz rozmowę w aplikacji i odśwież.",wrap=true,isSubtle=true,maxLines=4});
        if(ready && inline){
            body.Add(new{type="Input.Text",id="reply",placeholder="Napisz wiadomość…",maxLength=500,isMultiline=true,fallback="drop"});
            actions.Add(new{type="Action.Execute",verb="send",title="Wyślij",data=new{token=v.token}});
        }else if(ready){
            actions.Add(new{type="Action.Execute",verb="compose",title="Odpowiedz",data=new{token=v.token}});
            actions.Add(new{type="Action.Execute",verb="inline",title="Pisz tutaj",data=new{token=v.token}});
        }
        actions.Add(new{type="Action.Execute",verb="refresh",title="Odśwież"});
        if(!ready || inline)actions.Add(new{type="Action.Execute",verb="open",title="Czaty"});
        return JsonSerializer.Serialize(new{type="AdaptiveCard",version="1.5",body,actions});
    }
    const string Loading="""
    {"type":"AdaptiveCard","version":"1.5","body":[{"type":"TextBlock","text":"messengur","weight":"Bolder"},{"type":"TextBlock","text":"Pobieram rozmowę…","wrap":true}],"actions":[{"type":"Action.Execute","verb":"refresh","title":"Odśwież"}]}
    """;
    const string Minimal="""
    {"type":"AdaptiveCard","version":"1.5","body":[{"type":"TextBlock","text":"Nie udało się wyświetlić rozmowy. Sprawdź dziennik w widget/WinW.cmd.","wrap":true}],"actions":[{"type":"Action.Execute","verb":"refresh","title":"Odśwież"}]}
    """;
    static bool Publish(string id,string template,string step){
        try{
            WidgetManager.GetDefault().UpdateWidget(new WidgetUpdateRequestOptions(id){Template=template,Data="{}"});
            TraceLog.Write(step);
            return true;
        }catch(Exception e){TraceLog.Write(step,e);return false;}
    }
    static readonly System.Collections.Concurrent.ConcurrentDictionary<string,long> jobs=new();
    static long sequence;
    static void Queue(string id,string verb="read",string token=null,string text=null){
        long job=Interlocked.Increment(ref sequence);
        jobs[id]=job;
        Task.Run(()=>{
            lock(Gate){
                try{
                    bool sending=verb=="send" || verb=="compose";
                    if(!sending && (!jobs.TryGetValue(id,out var first) || first!=job))return;
                    if(verb=="read" || verb=="refresh")Publish(id,Loading,"loading");
                    var v=Exchange(sending?token:null,text);
                    TraceLog.Write(v?.token==null?"status":"preview");
                    if(!jobs.TryGetValue(id,out var latest)||latest!=job)return;
                    bool inline=verb=="inline" && token!=null && token==v?.token;
                    if(!Publish(id,Build(v,inline),inline?"inline":"card")){
                        if(!inline || !Publish(id,Build(v),"basic"))Publish(id,Minimal,"minimal");
                    }
                }catch(Exception e){TraceLog.Write("render",e);Publish(id,Minimal,"minimal");}
            }
        });
    }
    public static void Restore(){
        try{
            foreach(var info in WidgetManager.GetDefault().GetWidgetInfos()){
                var id=info.WidgetContext.Id;
                if(!jobs.ContainsKey(id))Queue(id);
            }
            TraceLog.Write("restore");
        }catch(Exception e){TraceLog.Write("restore",e);}
    }
    public void Activate(WidgetContext context)=>Queue(context.Id);
    public void CreateWidget(WidgetContext context)=>Queue(context.Id);
    public void OnWidgetContextChanged(WidgetContextChangedArgs args)=>Queue(args.WidgetContext.Id);
    public void OnActionInvoked(WidgetActionInvokedArgs args){
        var id=args.WidgetContext.Id;
        try{
            string verb=args.Verb;
            if(verb=="open"){Open();return;}
            if(verb=="refresh"){Queue(id,"refresh");return;}
            if(verb!="send" && verb!="inline" && verb!="compose")return;
            using var json=JsonDocument.Parse(args.Data);
            var fields=json.RootElement;
            if(fields.TryGetProperty("token",out var key) && Guid.TryParseExact(key.GetString(),"N",out _)){
                var reply=verb=="send" && fields.TryGetProperty("reply",out var input)?input.GetString():null;
                if(verb=="send" && string.IsNullOrWhiteSpace(reply)){verb="compose";reply=null;}
                Queue(id,verb,key.GetString(),reply);
                return;
            }
        }catch(Exception e){TraceLog.Write("action",e);}
        Publish(id,Minimal,"invalid-action");
    }
    public void DeleteWidget(string id,string state)=>jobs.TryRemove(id,out _);
    public void Deactivate(string id){}
}
static class TraceLog {
    static readonly object Sync=new();
    public static void Write(string stage,Exception e=null){
        try{
            lock(Sync){
                var path=Path.Combine(Windows.Storage.ApplicationData.Current.LocalFolder.Path,"widget.log");
                var record=DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")+" 1.4.3 "+stage+
                    (e==null?" OK":" "+e.GetType().Name+" 0x"+e.HResult.ToString("X8"))+Environment.NewLine;
                if(File.Exists(path) && new FileInfo(path).Length>65536)File.WriteAllText(path,record);
                else File.AppendAllText(path,record);
            }
        }catch{}
    }
}
[ComVisible(true), Guid("00000001-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IFactory {
    [PreserveSig] int CreateInstance(IntPtr outer,ref Guid iid,out IntPtr result);
    [PreserveSig] int LockServer([MarshalAs(UnmanagedType.Bool)] bool hold);
}
[ComVisible(true),ClassInterface(ClassInterfaceType.None)]
public sealed class Factory : IFactory {
    public int LockServer(bool hold)=>0;
    public int CreateInstance(IntPtr outer,ref Guid iid,out IntPtr result){
        result=IntPtr.Zero;
        if(outer!=IntPtr.Zero)return unchecked((int)0x80040110);
        IntPtr ptr=IntPtr.Zero;
        try{
            ptr=MarshalInspectable<IWidgetProvider>.FromManaged(new ChatTile());
            TraceLog.Write("provider");
        }catch(Exception e){TraceLog.Write("provider",e);return e.HResult;}
        try{return Marshal.QueryInterface(ptr,ref iid,out result);}
        finally{Marshal.Release(ptr);}
    }
}
static class Program {
    [DllImport("ole32.dll")] static extern int CoRegisterClassObject(ref Guid id,[MarshalAs(UnmanagedType.Interface)] IFactory factory,uint context,uint flags,out uint cookie);
    [MTAThread] static void Main(string[] args){
        TraceLog.Write("start");
        try{
        if(!args.Any(a=>a=="--server" || a.Equals("-Embedding",StringComparison.OrdinalIgnoreCase) || a.Equals("/Embedding",StringComparison.OrdinalIgnoreCase))){ChatTile.Open();return;}
        ComWrappersSupport.InitializeComWrappers();
        Guid id=new("CD19832D-7F44-4E62-B74F-9708FB65B792");
        var factory=new Factory();
        Marshal.ThrowExceptionForHR(CoRegisterClassObject(ref id,factory,4,1,out _));
        TraceLog.Write("registered");
        Task.Run(ChatTile.Restore);
        Thread.Sleep(Timeout.Infinite);
        GC.KeepAlive(factory);
        }catch(Exception e){TraceLog.Write("startup",e);}
    }
}
