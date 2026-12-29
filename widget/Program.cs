using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Windows.Widgets.Providers;
using WinRT;

public sealed partial class ChatTile : IWidgetProvider
{
    const string Card = """
    {
      "type":"AdaptiveCard",
      "version":"1.5",
      "body":[
        {"type":"TextBlock","text":"messengur","weight":"Bolder","size":"Medium"},
        {"type":"TextBlock","text":"Czaty i grupy","isSubtle":true,"spacing":"Small"}
      ],
      "actions":[{"type":"Action.Execute","title":"Otwórz rozmowy","verb":"open"}]
    }
    """;
    const string Conversations = """
    {
      "type":"AdaptiveCard",
      "version":"1.6",
      "metadata":{"webUrl":"https://www.facebook.com/messages/"},
      "body":[
        {"type":"TextBlock","text":"Rozmowy","weight":"Bolder","size":"Medium"},
        {"type":"TextBlock","text":"Podgląd internetowy jest niedostępny w tym panelu. Otwórz messengur, aby przeczytać wiadomości i odpowiedzieć.","wrap":true}
      ],
      "actions":[{"type":"Action.Execute","title":"Otwórz messengur","verb":"open"}]
    }
    """;
    public static void Open(){
        var path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "messengur.exe"));
        if(File.Exists(path)) Process.Start(new ProcessStartInfo(path){WorkingDirectory=Path.GetDirectoryName(path),UseShellExecute=false});
    }
    static void Render(WidgetContext context){
        WidgetManager.GetDefault().UpdateWidget(new WidgetUpdateRequestOptions(context.Id){Template=context.DefinitionId=="MessengurChat"?Conversations:Card,Data="{}"});
    }
    public void Activate(WidgetContext context)=>Render(context);
    public void CreateWidget(WidgetContext context)=>Render(context);
    public void OnWidgetContextChanged(WidgetContextChangedArgs args)=>Render(args.WidgetContext);
    public void OnActionInvoked(WidgetActionInvokedArgs args){if(args.Verb=="open")Open();}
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
