using System;
using System.IO;
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using Microsoft.Win32.SafeHandles;

partial class Messengur {
    bool shareChat;
    static readonly string chatScript=new StreamReader(typeof(Messengur).Assembly.GetManifestResourceStream("widget.js")).ReadToEnd();
    [DllImport("kernel32.dll")] static extern bool GetNamedPipeClientProcessId(SafePipeHandle pipe,out uint id);
    public class Snapshot {
        public string title,status;
        public string[] messages;
        public bool[] mine;
    }
    async Task<string> Preview(){
        var json=new JavaScriptSerializer();
        if(!shareChat)return json.Serialize(new {status="Włącz „Rozmowa w Win+W” w ustawieniach messengur."});
        if(web.CoreWebView2==null)return "{}";
        var raw=await web.CoreWebView2.ExecuteScriptAsync(chatScript+"()");
        var snap=json.Deserialize<Snapshot>(raw);
        if(!shareChat || snap==null)return "{}";
        return json.Serialize(new {title=snap.title,lines=snap.messages,mine=snap.mine,status=snap.status});
    }
    static void BridgeLog(string step,Exception error){
        try{
            string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DeskChat");
            string file=Path.Combine(dir,"bridge.log");
            if(File.Exists(file) && new FileInfo(file).Length>65536)File.WriteAllText(file,"");
            File.AppendAllText(file,DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")+" 1.4.8 "+step+" "+
                (error==null?"OK":error.GetType().Name+" 0x"+error.HResult.ToString("X8"))+Environment.NewLine);
        }catch(Exception){}
    }
    static async Task Reply(Stream pipe,string payload){
        var bytes=System.Text.Encoding.UTF8.GetBytes(payload+"\n");
        await pipe.WriteAsync(bytes,0,bytes.Length);
    }
    async void ListenWidget(){
        var sid=WindowsIdentity.GetCurrent().User;
        var security=new PipeSecurity();
        security.SetAccessRuleProtection(true,false);
        security.AddAccessRule(new PipeAccessRule(sid,PipeAccessRights.FullControl,AccessControlType.Allow));
        string expected=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,@"widget\package\MessengurWidget.exe");
        BridgeLog("start",null);
        while(!IsDisposed && !exiting){
            string step="listen";
            try{
                using(var pipe=new NamedPipeServerStream("Messengur13."+sid.Value,PipeDirection.InOut,1,PipeTransmissionMode.Byte,PipeOptions.Asynchronous,8192,8192,security)){
                    await Task.Factory.FromAsync(pipe.BeginWaitForConnection,pipe.EndWaitForConnection,null);
                    step="client";
                    uint pid;
                    if(!GetNamedPipeClientProcessId(pipe.SafePipeHandle,out pid))throw new IOException();
                    using(var proc=Process.GetProcessById((int)pid)){
                        if(!String.Equals(proc.MainModule.FileName,expected,StringComparison.OrdinalIgnoreCase)){
                            BridgeLog("folder-mismatch",null);
                            continue;
                        }
                    }
                    step="read";
                    using(var input=new StreamReader(pipe,System.Text.Encoding.UTF8,true,4096,true)){
                        var read=input.ReadLineAsync();
                        if(await Task.WhenAny(read,Task.Delay(3000))!=read)throw new TimeoutException();
                        var line=await read;
                        if(line==null || line.Length>8192)throw new InvalidDataException();
                        string response;
                        try{
                            response=await Preview();
                        }catch(Exception e){
                            BridgeLog("page",e);
                            response=new JavaScriptSerializer().Serialize(new {status="Błąd odczytu czatu. Sprawdź rozmowę w aplikacji. [page "+e.HResult.ToString("X8")+"]"});
                        }
                        step="reply";
                        await Reply(pipe,response);
                        BridgeLog("reply",null);
                    }
                }
            }catch(Exception e){BridgeLog(step,e);step="retry";}
            if(step=="retry")await Task.Delay(500);
        }
    }
}
