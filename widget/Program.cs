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
    static View Exchange(string token,string text){
        using var pipe=new NamedPipeClientStream(".","Messengur13."+WindowsIdentity.GetCurrent().User.Value,PipeDirection.InOut,PipeOptions.Asynchronous,TokenImpersonationLevel.Identification);
        pipe.Connect(900);
        if(!GetNamedPipeServerProcessId(pipe.SafePipeHandle,out uint pid))throw new IOException();
        using var app=Process.GetProcessById((int)pid);
        if(!string.Equals(app.MainModule.FileName,AppPath,StringComparison.OrdinalIgnoreCase))throw new IOException();
        using var writer=new StreamWriter(pipe,new System.Text.UTF8Encoding(false)){AutoFlush=true};
        using var reader=new StreamReader(pipe);
        writer.WriteLine(JsonSerializer.Serialize(new{token,text,compose=token!=null && text==null}));
        var raw=reader.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(5)).GetAwaiter().GetResult();
        return JsonSerializer.Deserialize<View>(raw);
    }
    static string Plain(string s){
        foreach(char c in "*_[]<>$`")s=s.Replace(c.ToString(),@"\"+c);
        return s;
    }
    public static string Build(View v){
        var body=new List<object>();
        var actions=new List<object>();
        bool ready=!string.IsNullOrEmpty(v?.token);
        body.Add(new{type="TextBlock",text=Plain(v?.title??"messengur"),weight="Bolder",size="Medium",maxLines=1,wrap=true});
        if(ready){
            foreach(var line in (v.lines??Array.Empty<string>()).TakeLast(4))
                body.Add(new{type="TextBlock",text=Plain(line),wrap=true,maxLines=2,spacing="Small",separator=true});
            if(v.lines==null || v.lines.Length==0)body.Add(new{type="TextBlock",text="Brak widocznych wiadomości tekstowych.",wrap=true});
        }
        if(!string.IsNullOrWhiteSpace(v?.status) || !ready)
            body.Add(new{type="TextBlock",text=v?.status??"Uruchom messengur 1.3, wybierz czat i odśwież.",wrap=true,isSubtle=true,maxLines=4});
        if(ready){
            body.Add(new{type="Input.Text",id="reply",placeholder="Napisz wiadomość…",maxLength=500,isMultiline=true,isRequired=true,errorMessage="Wpisz wiadomość",fallback="drop"});
            actions.Add(new{type="Action.Execute",verb="send",title="Wyślij",data=new{token=v.token},style="positive",associatedInputs="auto"});
        }
        actions.Add(new{type="Action.Execute",verb="refresh",title="Odśwież",associatedInputs="none"});
        actions.Add(new{type="Action.Execute",verb="open",title="Czaty",associatedInputs="none"});
        return JsonSerializer.Serialize(new{type="AdaptiveCard",version="1.5",body,actions});
    }
    static void Render(WidgetContext context,string token=null,string text=null){
        lock(Gate){
            View v;
            try{v=Exchange(token,text);}
            catch{v=new View(null,null,null,token==null?"Uruchom messengur 1.3 z tego samego folderu i wybierz czat.":"Sprawdź w aplikacji, czy wiadomość dotarła. Nie ponawiaj w ciemno.");}
            try{WidgetManager.GetDefault().UpdateWidget(new WidgetUpdateRequestOptions(context.Id){Template=Build(v),Data="{}"});}
            catch(Exception e){Debug.WriteLine(e);}
        }
    }
    public void Activate(WidgetContext context)=>Render(context);
    public void CreateWidget(WidgetContext context)=>Render(context);
    public void OnWidgetContextChanged(WidgetContextChangedArgs args)=>Render(args.WidgetContext);
    public void OnActionInvoked(WidgetActionInvokedArgs args){
        if(args.Verb=="open"){Open();return;}
        if(args.Verb=="refresh"){Render(args.WidgetContext);return;}
        if(args.Verb!="send")return;
        try{
            using var json=JsonDocument.Parse(args.Data);
            var fields=json.RootElement;
            if(fields.TryGetProperty("reply",out var reply) && fields.TryGetProperty("token",out var id)
                && Guid.TryParseExact(id.GetString(),"N",out _) && !string.IsNullOrWhiteSpace(reply.GetString())){
                Render(args.WidgetContext,id.GetString(),reply.GetString());return;
            }
            if(fields.TryGetProperty("token",out var picked) && Guid.TryParseExact(picked.GetString(),"N",out _)){
                Render(args.WidgetContext,picked.GetString(),null);return;
            }
        }catch(Exception e){Debug.WriteLine(e);}
        try{WidgetManager.GetDefault().UpdateWidget(new WidgetUpdateRequestOptions(args.WidgetContext.Id){
            Template=Build(new View(null,null,null,"Panel nie przekazał odpowiedzi. Nic nie wysłano. Wybierz Czaty.")),Data="{}"});}
        catch(Exception e){Debug.WriteLine(e);}
    }
    public void DeleteWidget(string id,string state){}
    public void Deactivate(string id){}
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
        IntPtr ptr=MarshalInspectable<IWidgetProvider>.FromManaged(new ChatTile());
        try{return Marshal.QueryInterface(ptr,ref iid,out result);}
        finally{Marshal.Release(ptr);}
    }
}
static class Program {
    [DllImport("ole32.dll")] static extern int CoRegisterClassObject(ref Guid id,[MarshalAs(UnmanagedType.Interface)] IFactory factory,uint context,uint flags,out uint cookie);
    [MTAThread] static void Main(string[] args){
        if(!args.Contains("--server")){ChatTile.Open();return;}
        ComWrappersSupport.InitializeComWrappers();
        Guid id=new("CD19832D-7F44-4E62-B74F-9708FB65B792");
        var factory=new Factory();
        Marshal.ThrowExceptionForHR(CoRegisterClassObject(ref id,factory,4,1,out _));
        Thread.Sleep(Timeout.Infinite);
        GC.KeepAlive(factory);
    }
}
