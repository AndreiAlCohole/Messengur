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
    string sessionKey, sessionToken, sessionTitle;
    static readonly string chatScript=new StreamReader(typeof(Messengur).Assembly.GetManifestResourceStream("widget.js")).ReadToEnd();
    [DllImport("kernel32.dll")] static extern bool GetNamedPipeClientProcessId(SafePipeHandle pipe,out uint id);
    public class Snapshot {
        public string title,status,key;
        public string[] messages;
        public bool inserted,clicked,pending;
    }
    public class Query {public string token,text; public bool compose;}
    async Task<Snapshot> ReadPage(object action){
        var json=new JavaScriptSerializer();
        var result=await web.CoreWebView2.ExecuteScriptAsync(chatScript+"("+json.Serialize(action)+")");
        return json.Deserialize<Snapshot>(result);
    }
    async Task<string> HandleChat(string raw){
        var json=new JavaScriptSerializer();
        if(!shareChat)return json.Serialize(new {status="Włącz „Rozmowa w Win+W” w ustawieniach messengur."});
        if(web.CoreWebView2==null)return "{}";
        var req=json.Deserialize<Query>(raw);
        if(req.compose && req.token!=null && req.token==sessionToken){
            string name=sessionTitle;
            BeginInvoke(new Action(()=>QuickReply(req.token,name)));
            return json.Serialize(new {status="Otwieram pole odpowiedzi. Po wysłaniu odśwież kartę."});
        }
        string note=null;
        if(!String.IsNullOrEmpty(req.token)){
            if(req.token!=sessionToken || String.IsNullOrWhiteSpace(req.text) || req.text.Length>500)
                return json.Serialize(new {status="Odśwież rozmowę i sprawdź adresata przed wysłaniem."});
            string target=sessionKey;
            sessionToken=null;
            var draft=await ReadPage(new {action="insert",key=target,text=req.text});
            if(draft==null || !draft.inserted)return json.Serialize(new {status=draft==null?"Sprawdź czat.":draft.status});
            Snapshot result=null;
            // Retry only when the page explicitly reports no click and an unready editor.
            for(int attempt=0;attempt<5;attempt++){
                await Task.Delay(280);
                if(!shareChat || sessionKey!=target)return "{}";
                result=await ReadPage(new {action="send",key=target,text=req.text});
                if(result==null || result.clicked || !result.pending)break;
            }
            if(result==null || !result.clicked)return json.Serialize(new {status=result==null?"Sprawdź szkic w aplikacji.":result.status});
            note="Przekazano do Messengera. Odśwież, aby sprawdzić.";
            await Task.Delay(350);
        }
        var snap=await ReadPage(new {action="read"});
        if(!shareChat || snap==null)return "{}";
        if(snap.key==null){
            sessionToken=sessionKey=sessionTitle=null;
            return json.Serialize(new {title=snap.title,lines=snap.messages,status=snap.status});
        }
        if(sessionKey!=snap.key || sessionToken==null)sessionToken=Guid.NewGuid().ToString("N");
        sessionKey=snap.key;sessionTitle=snap.title;
        return json.Serialize(new {title=snap.title,lines=snap.messages,token=sessionToken,status=note});
    }
    bool writing;
    void QuickReply(string token,string name){
        if(writing || !shareChat || token!=sessionToken || String.IsNullOrEmpty(name))return;
        writing=true;
        try{
            using(var f=new System.Windows.Forms.Form()){
                f.Text="Odpowiedz • "+name;f.TopMost=true;
                f.MinimizeBox=f.MaximizeBox=false;
                f.StartPosition=System.Windows.Forms.FormStartPosition.Manual;
                f.FormBorderStyle=System.Windows.Forms.FormBorderStyle.FixedDialog;
                f.Font=Font;f.BackColor=bar.BackColor;f.ForeColor=ForeColor;
                f.ClientSize=new System.Drawing.Size(D(388),D(162));
                var area=System.Windows.Forms.Screen.FromPoint(System.Windows.Forms.Cursor.Position).WorkingArea;
                f.Location=new System.Drawing.Point(area.Left+D(18),area.Bottom-f.Height-D(18));
                var field=new System.Windows.Forms.TextBox{Multiline=true,MaxLength=500,BackColor=f.BackColor,ForeColor=ForeColor};
                field.SetBounds(D(12),D(12),D(364),D(88));
                var send=new System.Windows.Forms.Button{Text="Wyślij",BackColor=Blue,ForeColor=System.Drawing.Color.White,FlatStyle=System.Windows.Forms.FlatStyle.Flat,Enabled=false};
                send.SetBounds(D(256),D(111),D(120),D(38));Round(send,D(8));
                var cancel=new System.Windows.Forms.Button{Text="Anuluj",DialogResult=System.Windows.Forms.DialogResult.Cancel,FlatStyle=System.Windows.Forms.FlatStyle.Flat};
                cancel.SetBounds(D(128),D(111),D(116),D(38));Round(cancel,D(8));
                field.TextChanged+=(s,e)=>send.Enabled=!String.IsNullOrWhiteSpace(field.Text);
                f.Controls.Add(field);f.Controls.Add(send);f.Controls.Add(cancel);f.CancelButton=cancel;
                send.Click+=async(s,e)=>{
                    if(token!=sessionToken || !shareChat){
                        System.Windows.Forms.MessageBox.Show(f,"Zmieniono rozmowę. Odśwież widżet.");return;
                    }
                    field.ReadOnly=true;send.Enabled=cancel.Enabled=false;
                    string result="Sprawdź wiadomość w aplikacji.";
                    try{
                        var json=new JavaScriptSerializer();
                        var answer=await HandleChat(json.Serialize(new {token=token,text=field.Text}));
                        var snap=json.Deserialize<Snapshot>(answer);
                        if(snap!=null && snap.status!=null)result=snap.status;
                    }catch(Exception err){Debug.WriteLine(err);}
                    if(!f.IsDisposed){System.Windows.Forms.MessageBox.Show(f,result,"messengur");f.Close();}
                };
                f.ShowDialog();
            }
        }finally{writing=false;}
    }
    static void BridgeLog(string step,Exception error){
        try{
            string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DeskChat");
            string file=Path.Combine(dir,"bridge.log");
            if(File.Exists(file) && new FileInfo(file).Length>65536)File.WriteAllText(file,"");
            File.AppendAllText(file,DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")+" 1.4.4 "+step+" "+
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
                            response=await HandleChat(line);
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
