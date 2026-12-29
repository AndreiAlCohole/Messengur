using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Web.WebView2.WinForms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Win32;
using System.Drawing.Drawing2D;
using System.Linq;

class Switch : CheckBox {
    public Switch(string label,bool value){
        Text=label; Checked=value; Cursor=Cursors.Hand; BackColor=Color.White;
        SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer,true);
    }
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics; g.Clear(BackColor); g.SmoothingMode=SmoothingMode.AntiAlias;
        int h=Height/2,x=Width-2*h-12,y=(Height-h)/2;
        var ink=Checked?Messengur.Blue:Color.FromArgb(130,139,151);
        using(var b=new SolidBrush(ink)){
            g.FillEllipse(b,x,y,h,h);g.FillRectangle(b,x+h/2,y,h+1,h);g.FillEllipse(b,x+h,y,h,h);
        }
        int p=h/6; g.FillEllipse(Brushes.White,x+(Checked?h:0)+p,y+p,h-2*p,h-2*p);
        TextRenderer.DrawText(g,Text,Font,new Rectangle(10,0,x-12,Height),ForeColor,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
        if(Focused)ControlPaint.DrawFocusRectangle(g,ClientRectangle);
    }
}
class TrayWindow : Form {
    protected override CreateParams CreateParams {
        get {
            var cp=base.CreateParams;
            const int ToolWindow=0x80,AppWindow=0x40000;
            cp.ExStyle=(cp.ExStyle|ToolWindow)&~AppWindow;
            return cp;
        }
    }
    public TrayWindow(){ShowInTaskbar=false;}
}
class Bubble : TrayWindow {
    readonly Timer drift=new Timer{Interval=60000};
    int phase;
    bool hover;
    public bool Unread;
    protected override void Dispose(bool disposing){
        if(disposing && drift!=null)drift.Dispose();
        base.Dispose(disposing);
    }
    protected override void OnPaint(PaintEventArgs e){
        base.OnPaint(e);
        var g=e.Graphics;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        float unit=Math.Min(ClientSize.Width,ClientSize.Height)/50f;
        g.ScaleTransform(unit,unit);
        var color=hover?Color.FromArgb(115,185,255):Color.FromArgb(53,92,134);
        using(var edge=new Pen(hover?Color.FromArgb(45,99,150):Color.FromArgb(22,38,53),1f))
            g.DrawEllipse(edge,1,1,48,48);
        double angle=phase*Math.PI/6;
        if(!hover)g.TranslateTransform((float)Math.Cos(angle)*2.5f,(float)Math.Sin(angle)*2.5f);
        using(var path=new GraphicsPath())
        using(var stroke=new Pen(color,1.9f))
        using(var fill=new SolidBrush(color)){
            stroke.LineJoin=LineJoin.Round;
            path.AddArc(12,13,12,12,180,90);
            path.AddArc(26,13,12,12,270,90);
            path.AddArc(26,21,12,12,0,90);
            path.AddLine(32,33,24,33);
            path.AddLine(24,33,17,38);
            path.AddLine(17,38,17,33);
            path.AddArc(12,21,12,12,90,90);
            path.CloseFigure();
            g.DrawPath(stroke,path);
            for(int i=-1;i<=1;i++)g.FillEllipse(fill,23.5f+6*i,21.5f,3,3);
        }
        if(Unread){
            g.FillEllipse(Brushes.Black,31,6,12,12);
            using(var alert=new SolidBrush(hover?Color.Tomato:Color.FromArgb(188,67,62)))
                g.FillEllipse(alert,33,8,8,8);
        }
    }

    Point origin,start;
    bool moved;
    public Action Open,Done;
    protected override bool ShowWithoutActivation {get{return true;}}
    public Bubble(int size){
        FormBorderStyle=FormBorderStyle.None; ShowInTaskbar=false; TopMost=true;
        AutoScaleMode=AutoScaleMode.None; StartPosition=FormStartPosition.Manual; ClientSize=new Size(size,size);
        BackColor=Color.Black; Cursor=Cursors.Hand; DoubleBuffered=true;
        using(var path=new GraphicsPath()){path.AddEllipse(ClientRectangle); Region=new Region(path);}
        drift.Tick+=(s,e)=>{if(!hover){phase=(phase+1)%12;Invalidate();}};
        VisibleChanged+=(s,e)=>{drift.Enabled=Visible;hover=false;Invalidate();};
        MouseEnter+=(s,e)=>{hover=true;Invalidate();};
        MouseLeave+=(s,e)=>{hover=false;Invalidate();};
        MouseDown+=(s,e)=>{origin=MousePosition;start=Location;moved=false;};
        MouseMove+=(s,e)=>{
            if(e.Button!=MouseButtons.Left)return;
            var d=Point.Subtract(MousePosition,new Size(origin));
            if(!moved && Math.Abs(d.X)+Math.Abs(d.Y)<5)return;
            moved=true; Place(Point.Add(start,new Size(d)));
        };
        MouseUp+=(s,e)=>{if(e.Button==MouseButtons.Left){if(moved)Done();else Open();}};
    }
    public void Place(Point p){
        var r=Screen.FromPoint(p).WorkingArea;
        Location=new Point(Math.Max(r.Left,Math.Min(r.Right-Width,p.X)),Math.Max(r.Top,Math.Min(r.Bottom-Height,p.Y)));
    }
}
partial class Messengur : Form {
    const string Home="https://www.facebook.com/messages/";
    readonly string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DeskChat");
    readonly WebView2 web=new WebView2();
    readonly NotifyIcon tray=new NotifyIcon();
    bool exiting;
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hwnd,int id,uint mod,uint key);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hwnd,int id);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hwnd);
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int RegisterWindowMessage(string name);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h,int id,IntPtr w,IntPtr l);
    static readonly int Wake=RegisterWindowMessage("Messengur.Show.3D03F0A2");
    [STAThread] static void Main(){
        SetProcessDPIAware();
        if(Updates.Finish())return;
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        using(var mutex=new System.Threading.Mutex(false,@"Local\DeskChat_1")){
            bool acquired;
            try{acquired=mutex.WaitOne(0);}catch(System.Threading.AbandonedMutexException){acquired=true;}
            if(!acquired){ if(Wake!=0)PostMessage((IntPtr)0xffff,Wake,IntPtr.Zero,IntPtr.Zero); return; }
            try{Application.Run(new Messengur());}finally{mutex.ReleaseMutex();}
        }
    }
    [DllImport("user32.dll")] static extern bool ReleaseCapture();
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h,int m,IntPtr w,IntPtr l);
    public static Color Blue=Color.FromArgb(0,100,182);
    static Color paper=Color.FromArgb(243,246,250);
    readonly ToolTip tip=new ToolTip();
    readonly Panel bar=new Panel();
    Button pin,max;
    Bubble bubble;
    Form dialog;
    bool collapseOutside,mouseHeld;
    Button collapseButton,bubbleButton;
    readonly Timer outsideTimer=new Timer{Interval=40};
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point point);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr hwnd,uint flags);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr hwnd,System.Text.StringBuilder name,int count);
    void PaintCollapse(){
        collapseButton.BackColor=collapseOutside?(oled?Blue:Color.FromArgb(209,232,255)):bar.BackColor;
        collapseButton.ForeColor=collapseOutside&&!oled?Blue:ForeColor;
        string label="Ukryj czat po kliknięciu poza oknem • "+(collapseOutside?"włączone":"wyłączone");
        tip.SetToolTip(collapseButton,label);
        collapseButton.AccessibleName=label;
    }
    void PaintBubbleButton(){
        bubbleButton.BackColor=floating?(oled?Blue:Color.FromArgb(209,232,255)):bar.BackColor;
        bubbleButton.ForeColor=floating&&!oled?Blue:ForeColor;
        string label="Pływająca ikona • "+(floating?"włączona":"wyłączona");
        bubbleButton.AccessibleName=label;
        tip.SetToolTip(bubbleButton,label);
        bubbleButton.Invalidate();
    }
    bool CanCollapse(){
        return collapseOutside && !exiting && !IsDisposed && Visible && Enabled &&
            WindowState!=FormWindowState.Minimized && dialog==null && !tray.ContextMenuStrip.Visible;
    }
    static bool MousePressed(){
        return GetAsyncKeyState(1)<0 || GetAsyncKeyState(2)<0 || GetAsyncKeyState(4)<0;
    }
    void CheckOutside(){
        bool pressed=MousePressed(),fresh=pressed && !mouseHeld;
        mouseHeld=pressed;
        if(!fresh || !CanCollapse())return;
        var point=MousePosition;
        if(Bounds.Contains(point))return;
        var root=GetAncestor(WindowFromPoint(point),2);
        var name=new System.Text.StringBuilder(128);
        GetClassName(root,name,name.Capacity);
        // Let the tray click handler and taskbar handle their own toggles.
        if(name.ToString()=="Shell_TrayWnd" || name.ToString()=="Shell_SecondaryTrayWnd" ||
            name.ToString()=="NotifyIconOverflowWindow" || name.ToString()=="TopLevelWindowForOverflowXamlIsland")return;
        outsideTimer.Stop();
        BeginInvoke(new Action(()=>{
            if(!CanCollapse() || ActiveForm==this)return;
            HideChat();
        }));
    }
    bool pinned;
    bool compact=true,floating=false,hiddenStart=true;
    int theme;
    bool oled;
    readonly Timer themeTimer=new Timer{Interval=2000};
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int value,int size);
    static bool WindowsDark(){
        try{
            return Convert.ToInt32(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",1))==0;
        }catch(Exception){return false;}
    }
    static void Round(Control c,int radius){
        int w=c.Width,h=c.Height;
        if(w<=1 || h<=1)return;
        int d=Math.Min(Math.Min(w,h),radius*2);
        if(d<=0){c.Region=null;return;}
        using(var path=new GraphicsPath()){
            path.AddArc(0,0,d,d,180,90);
            path.AddArc(w-d,0,d,d,270,90);
            path.AddArc(w-d,h-d,d,d,0,90);
            path.AddArc(0,h-d,d,d,90,90);
            path.CloseFigure();
            c.Region=new Region(path);
        }
    }
    void WindowCorners(){
        if(WindowState==FormWindowState.Minimized)return;
        Round(this,WindowState==FormWindowState.Maximized?0:D(13));
    }
    void PaintOptions(){
        if(dialog==null || dialog.IsDisposed)return;
        dialog.BackColor=oled?Color.Black:paper;
        dialog.ForeColor=ForeColor;
        int dark=oled?1:0;
        if(DwmSetWindowAttribute(dialog.Handle,20,ref dark,4)!=0)DwmSetWindowAttribute(dialog.Handle,19,ref dark,4);
        int corners=2;
        DwmSetWindowAttribute(dialog.Handle,33,ref corners,4);
        int caption=oled?0:-1;
        DwmSetWindowAttribute(dialog.Handle,35,ref caption,4);
        foreach(Control item in dialog.Controls){
            if(item is Button || item is Switch || item is ComboBox)Round(item,D(8));
            if(item==dialog.AcceptButton)continue;
            item.ForeColor=ForeColor;
            item.BackColor=oled?(item is Label?Color.Black:Color.FromArgb(21,21,23)):(item is Label?paper:Color.White);
            var btn=item as Button;
            if(btn!=null)btn.FlatAppearance.MouseOverBackColor=oled?Color.FromArgb(32,32,32):Color.AliceBlue;
            var combo=item as ComboBox;
            if(combo!=null){combo.FlatStyle=FlatStyle.Flat;Round(combo,D(7));}
        }
    }
    void BrowserTheme(){
        try{
            web.DefaultBackgroundColor=oled?Color.Black:Color.White;
            if(web.CoreWebView2!=null)
                web.CoreWebView2.Profile.PreferredColorScheme=oled?CoreWebView2PreferredColorScheme.Dark:CoreWebView2PreferredColorScheme.Light;
        }catch(Exception ex){Debug.WriteLine(ex);}
    }
    void SetTheme(){
        oled=theme==2 || (theme==0 && WindowsDark());
        ForeColor=oled?Color.FromArgb(240,240,240):Color.FromArgb(28,38,53);
        BackColor=oled?Color.Black:Color.FromArgb(209,217,227);
        bar.BackColor=oled?Color.Black:paper;
        foreach(Button b in bar.Controls){
            b.ForeColor=ForeColor;b.BackColor=bar.BackColor;
            b.FlatAppearance.MouseOverBackColor=oled?Color.FromArgb(32,32,32):Color.FromArgb(221,232,245);
            b.FlatAppearance.MouseDownBackColor=oled?Color.FromArgb(48,48,48):Color.LightBlue;
        }
        var menu=tray.ContextMenuStrip;
        menu.ShowImageMargin=false;menu.BackColor=bar.BackColor;menu.ForeColor=ForeColor;
        menu.Renderer=oled?(ToolStripRenderer)new DarkMenu():new ToolStripProfessionalRenderer();
        PaintPin();PaintCollapse();PaintBubbleButton();PaintOptions();BrowserTheme();ApplyView();
        themeTimer.Enabled=theme==0;
    }
    class DarkMenu : ToolStripProfessionalRenderer {
        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e){e.Graphics.Clear(Color.Black);}
        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e){
            e.Graphics.FillRectangle(e.Item.Selected?Brushes.DarkSlateGray:Brushes.Black,new Rectangle(Point.Empty,e.Item.Size));
        }
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e){
            e.TextColor=Color.White;base.OnRenderItemText(e);
        }
    }
    int mod=3,key=77,hot,zoom=90;
    float scale;
    int D(int n){return (int)Math.Round(n*scale);}
    string Config{get{return Path.Combine(folder,"preferences2.txt");}}
    const string RunPath=@"Software\Microsoft\Windows\CurrentVersion\Run";
    string Command{get{return "\""+Application.ExecutablePath+"\" --startup";}}
    static readonly string[] combos={"Ctrl + Alt","Ctrl + Shift","Alt + Shift","Ctrl + Alt + Shift"};
    static readonly int[] flags={3,6,5,7};
    static readonly int[] codes=Enumerable.Range(65,26).Concat(Enumerable.Range(48,10)).Concat(Enumerable.Range(112,11)).ToArray();
    static string KeyName(int k){return k<112?((char)k).ToString():"F"+(k-111);}
    string Shortcut{get{return combos[Array.IndexOf(flags,mod)]+" + "+KeyName(key);}}
    Messengur(){
        using(var g=CreateGraphics())scale=g.DpiX/96f;
        Text="messengur"; Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Font=new Font("Segoe UI",10); ForeColor=Color.FromArgb(28,38,53);
        FormBorderStyle=FormBorderStyle.None; BackColor=Color.FromArgb(209,217,227);
        Padding=new Padding(D(4)); StartPosition=FormStartPosition.CenterScreen;
        MinimumSize=new Size(D(344),D(320)); Size=new Size(D(740),D(610));
        Directory.CreateDirectory(folder);
        bubble=new Bubble(D(50)){Open=Toggle,Done=Save};
        var a=Screen.PrimaryScreen.WorkingArea;
        bubble.Place(new Point(a.Right-D(68),a.Bottom-D(128)));
        try{
            bool old=!File.Exists(Config);
            var v=File.ReadAllLines(old?Path.Combine(folder,"preferences.txt"):Config).Select(int.Parse).ToArray();
            TopMost=pinned=v[0]==1; compact=v[1]==1;
            var r=new Rectangle(v[3],v[4],v[5],v[6]);
            if(Screen.FromRectangle(r).WorkingArea.Contains(r)){StartPosition=FormStartPosition.Manual; Bounds=r;}
            if(old){if(v[2]==1)mod=6;if(v[2]==2)key=74;}
            else if(v.Length>=13){
                if(flags.Contains(v[2]) && codes.Contains(v[7])){mod=v[2];key=v[7];}
                floating=v[8]==1;hiddenStart=v[9]==1;
                if(v.Length>13 && v[13]>=0 && v[13]<=2)theme=v[13];
                if(v.Length>14)automatic=v[14]==1;
                if(v.Length>15)shareChat=v[15]==1;
                if(v.Length>16)collapseOutside=v[16]==1;
                bubble.Place(new Point(v[10],v[11])); zoom=Math.Min(125,Math.Max(70,v[12]));
            }
        }catch(Exception){}
        bar.BackColor=paper; bar.Dock=DockStyle.Top; bar.Height=D(35);
        bar.MouseDown+=(s,e)=>{
            if(e.Button!=MouseButtons.Left)return;
            if(e.Clicks==2){MaximizeChat();return;}
            if(WindowState==FormWindowState.Normal){ReleaseCapture(); SendMessage(Handle,0xA1,(IntPtr)2,IntPtr.Zero);}
        };
        Tool(0,"\uE8BD","Rozmowy",()=>{if(web.CoreWebView2!=null)web.CoreWebView2.Navigate(Home);});
        pin=Tool(1,"\uE718","Zawsze na wierzchu",()=>{TopMost=pinned=!pinned;PaintPin();Save();});
        PaintPin();
        Tool(2,"\uE713","Ustawienia",Options);
        collapseButton=Tool(3,"","Zwiń do dymku",()=>{
            collapseOutside=!collapseOutside;
            if(!collapseOutside)outsideTimer.Stop();
            PaintCollapse();Save();
        });
        collapseButton.Paint+=(s,e)=>{
            var g=e.Graphics;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.TranslateTransform(collapseButton.ClientSize.Width/2f,collapseButton.ClientSize.Height/2f);
            g.ScaleTransform(scale,scale);
            using(var line=new Pen(collapseButton.ForeColor,1.5f))
            using(var dot=new SolidBrush(collapseButton.ForeColor)){
                g.DrawLines(line,new[]{new Point(7,-2),new Point(7,-7),new Point(-8,-7),new Point(-8,6),new Point(-2,6)});
                g.DrawLine(line,-4,-3,1,2);
                g.DrawLines(line,new[]{new Point(-3,2),new Point(1,2),new Point(1,-2)});
                g.FillEllipse(dot,3,3,6,6);
            }
        };
        bubbleButton=Tool(4,"","Pływająca ikona",()=>{
            floating=!floating;
            PaintBubbleButton();UpdateBubble();Save();
        });
        bubbleButton.Paint+=(s,e)=>{
            var g=e.Graphics;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.TranslateTransform(bubbleButton.ClientSize.Width/2f,bubbleButton.ClientSize.Height/2f);
            g.ScaleTransform(scale,scale);
            using(var line=new Pen(bubbleButton.ForeColor,1.5f))
            using(var dot=new SolidBrush(bubbleButton.ForeColor)){
                g.DrawEllipse(line,-8,-8,16,16);
                if(floating){
                    for(int i=-1;i<=1;i++)g.FillEllipse(dot,4*i-1,-1,2,2);
                }else g.DrawLine(line,-7,7,7,-7);
            }
        };
        Tool(-3,"\uE921","Minimalizuj",()=>WindowState=FormWindowState.Minimized);
        max=Tool(-2,"\uE922","Maksymalizuj lub przywróć",MaximizeChat);
        Tool(-1,"\uE8BB","Ukryj",HideChat);
        web.Dock=DockStyle.Fill; Controls.Add(web); Controls.Add(bar);
        var menu=new ContextMenuStrip();
        menu.Items.Add("Pokaż / ukryj",null,(s,e)=>Toggle());
        menu.Items.Add("Ustawienia",null,(s,e)=>Options());
        menu.Items.Add("Zakończ",null,(s,e)=>{exiting=true;Close();});
        tray.Icon=Icon;tray.ContextMenuStrip=bubble.ContextMenuStrip=menu;
        tray.MouseClick+=(s,e)=>{if(e.Button==MouseButtons.Left)Toggle();};
        tray.Visible=true;
        outsideTimer.Tick+=(s,e)=>CheckOutside();
        Activated+=(s,e)=>{outsideTimer.Stop();mouseHeld=false;};
        Deactivate+=(s,e)=>{
            if(!CanCollapse())return;
            mouseHeld=false;
            outsideTimer.Start();
            CheckOutside();
        };
        VisibleChanged+=(s,e)=>{if(!Visible)outsideTimer.Stop();};
        themeTimer.Tick+=(s,e)=>{if(theme==0 && WindowsDark()!=oled)SetTheme();};
        SetTheme();
        Shown+=(s,e)=>{
            WindowCorners(); Bind(mod,key); StartWeb(); InitUpdates(); ListenWidget();
            if(hiddenStart && Environment.GetCommandLineArgs().Contains("--startup"))HideChat();
        };
        Resize+=(s,e)=>{
            if(max==null)return;
            if(WindowState==FormWindowState.Minimized)outsideTimer.Stop();
            WindowCorners();
            max.Text=WindowState==FormWindowState.Maximized?"\uE923":"\uE922";
            UpdateBubble();
        };
        ResizeEnd+=(s,e)=>Save();
        FormClosing+=(s,e)=>{
            Save();
            if(!exiting && e.CloseReason==CloseReason.UserClosing){e.Cancel=true;HideChat();}
        };
        FormClosed+=(s,e)=>{if(hot!=0)UnregisterHotKey(Handle,hot);EndUpdates();outsideTimer.Dispose();themeTimer.Dispose();unreadTimer.Dispose();tray.Dispose();if(unreadIcon!=null)unreadIcon.Dispose();bubble.Dispose();tip.Dispose();menu.Dispose();};
    }
    Button Tool(int i,string glyph,string label,Action action){
        var b=new Button{Text=glyph,AccessibleName=label,FlatStyle=FlatStyle.Flat,Font=new Font("Segoe MDL2 Assets",10),Cursor=Cursors.Hand};
        b.FlatAppearance.BorderSize=0;
        b.FlatAppearance.MouseOverBackColor=i==-1?Color.MistyRose:Color.FromArgb(221,232,245);
        b.SetBounds((i<0?bar.Width+i*D(38):i*D(38))+D(2),D(3),D(34),bar.Height-D(6));
        Round(b,D(8));
        if(i<0)b.Anchor=AnchorStyles.Top|AnchorStyles.Right;
        b.Click+=(s,e)=>action(); tip.SetToolTip(b,label);bar.Controls.Add(b);return b;
    }
    void PaintPin(){pin.BackColor=pinned?(oled?Blue:Color.FromArgb(209,232,255)):bar.BackColor;pin.ForeColor=pinned&&!oled?Blue:ForeColor;}
    void MaximizeChat(){
        MaximizedBounds=Screen.FromControl(this).WorkingArea;
        WindowState=WindowState==FormWindowState.Maximized?FormWindowState.Normal:FormWindowState.Maximized;
    }
    void Save(){
        var r=WindowState==FormWindowState.Normal?Bounds:RestoreBounds;
        try{File.WriteAllLines(Config,new[]{pinned?1:0,compact?1:0,mod,r.X,r.Y,r.Width,r.Height,key,floating?1:0,hiddenStart?1:0,bubble.Left,bubble.Top,zoom,theme,automatic?1:0,shareChat?1:0,collapseOutside?1:0}.Select(i=>i.ToString()).ToArray());}
        catch(Exception ex){Debug.WriteLine(ex);}
    }
    bool Bind(int m,int k){
        if(hot!=0 && mod==m && key==k)return true;
        int n=hot==1?2:1;
        if(!RegisterHotKey(Handle,n,(uint)m|0x4000u,(uint)k)){
            if(hot==0)tray.Text="messengur • brak skrótu";
            MessageBox.Show(dialog??this,"Ten skrót jest zajęty. Wybierz inny w ustawieniach.","messengur");return false;
        }
        if(hot!=0)UnregisterHotKey(Handle,hot);
        hot=n;mod=m;key=k;tray.Text="messengur • "+Shortcut;return true;
    }
    void UpdateBubble(){
        if(bubble==null||bubble.IsDisposed)return;
        if(floating && (!Visible||WindowState==FormWindowState.Minimized))bubble.Show();else bubble.Hide();
    }
    void HideChat(){Save();Hide();UpdateBubble();}
    void Reveal(){
        Show();if(WindowState==FormWindowState.Minimized)WindowState=FormWindowState.Normal;
        UpdateBubble();Activate();SetForegroundWindow(Handle);web.Focus();
    }
    void Toggle(){
        if(dialog!=null){FocusOptions();return;}
        if(Visible && WindowState!=FormWindowState.Minimized)HideChat();else Reveal();
    }
    protected override void WndProc(ref Message msg){
        if(Wake!=0 && msg.Msg==Wake){if(dialog!=null)FocusOptions();else Reveal();return;}
        if(msg.Msg==0x312 && hot!=0 && msg.WParam.ToInt32()==hot){Toggle();return;}
        base.WndProc(ref msg);
        if(msg.Msg==0x84 && WindowState==FormWindowState.Normal){
            Point p=PointToClient(MousePosition);int d=Padding.Left;
            bool l=p.X<d,r=p.X>=Width-d,t=p.Y<d,b=p.Y>=Height-d;
            int edge=t?(l?13:r?14:12):b?(l?16:r?17:15):l?10:r?11:0;
            if(edge>0)msg.Result=(IntPtr)edge;
        }
    }
    void FocusOptions(){
        var f=dialog;
        if(f==null || f.IsDisposed || !f.Visible || !f.Enabled)return;
        f.BringToFront();
        f.Activate();
        SetForegroundWindow(f.Handle);
    }
    void Options(){
        if(dialog!=null){FocusOptions();return;}
        Reveal();
        using(var f=new Form()){
            dialog=f;
            f.Text="Ustawienia messengur";f.Font=Font;f.BackColor=paper;f.ForeColor=ForeColor;
            f.FormBorderStyle=FormBorderStyle.FixedDialog; f.ShowInTaskbar=false;
            f.MaximizeBox=f.MinimizeBox=false; f.StartPosition=FormStartPosition.Manual;
            f.AutoScroll=true; f.ClientSize=new Size(D(446),Math.Min(D(676),Screen.FromControl(this).WorkingArea.Height-D(60)));
            var work=Screen.FromControl(this).WorkingArea;
            f.Location=new Point(Math.Max(work.Left,Math.Min(work.Right-f.Width,Left+(Width-f.Width)/2)),
                                 Math.Max(work.Top,Math.Min(work.Bottom-f.Height,Top+(Height-f.Height)/2)));
            MouseEventHandler drag=(s,e)=>{
                if(e.Button!=MouseButtons.Left)return;
                ReleaseCapture();
                SendMessage(f.Handle,0xA1,(IntPtr)2,IntPtr.Zero);
            };
            f.MouseDown+=drag;
            f.Shown+=(s,e)=>{f.TopMost=pinned;FocusOptions();};
            Action<Control,int,int,int,int> add=(c,x,y,w,h)=>{c.SetBounds(D(x),D(y),D(w),D(h));f.Controls.Add(c);if(c is Label)c.MouseDown+=drag;};
            Action<string,int> title=(txt,y)=>add(new Label{Text=txt,Font=new Font("Segoe UI Semibold",11),TextAlign=ContentAlignment.MiddleLeft},18,y,400,32);
            bool registered=false;
            try{registered=string.Equals(Registry.GetValue(@"HKEY_CURRENT_USER\"+RunPath,"messengur",null) as string,Command,StringComparison.OrdinalIgnoreCase);}catch(Exception){}
            var run=new Switch("Uruchamiaj przy logowaniu do Windows",registered);
            var quiet=new Switch("Po autostarcie ukryj okno",hiddenStart);
            var orb=new Switch("Pływająca ikona po ukryciu",floating);
            var above=new Switch("Zawsze na wierzchu",pinned);
            var slim=new Switch("Tylko czaty • zmniejsz marginesy",compact);
            quiet.Enabled=registered;run.CheckedChanged+=(s,e)=>quiet.Enabled=run.Checked;
            title("Uruchamianie i okno",10);
            add(run,18,46,410,40);add(quiet,18,88,410,40);add(orb,18,130,410,40);add(above,18,172,410,40);
            title("Widok rozmów",219);
            add(slim,18,254,410,40);
            add(new Label{Text="Powiększenie",TextAlign=ContentAlignment.MiddleLeft},26,300,220,32);
            var size=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList};
            for(int i=70;i<=125;i+=5)size.Items.Add(i+" %");
            size.SelectedIndex=(zoom-70)/5; add(size,303,302,118,32);
            add(new Label{Text="Motyw",TextAlign=ContentAlignment.MiddleLeft},26,341,112,32);
            var choice=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList};
            choice.Items.AddRange(new[]{"Zgodny z Windows","Jasny","Ciemny OLED • #000000"});
            choice.SelectedIndex=theme;add(choice,154,343,267,32);
            title("Pokaż lub ukryj messengur",385);
            var mods=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList};
            mods.Items.AddRange(combos);mods.SelectedIndex=Array.IndexOf(flags,mod);
            var letters=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList};
            letters.Items.AddRange(codes.Select(KeyName).ToArray());letters.SelectedIndex=Array.IndexOf(codes,key);
            add(mods,18,425,205,32);add(letters,232,425,76,32);
            var reset=new Button{Text="Domyślny",FlatStyle=FlatStyle.Flat,BackColor=Color.White};
            reset.FlatAppearance.BorderSize=0;reset.Click+=(s,e)=>{mods.SelectedIndex=0;letters.SelectedIndex=12;};
            add(reset,318,423,110,30);
            var auto=new Switch("Automatyczne aktualizacje z GitHub",automatic);add(auto,18,467,410,40);
            var check=new Button{Text="Sprawdź teraz",FlatStyle=FlatStyle.Flat};
            check.Click+=(s,e)=>CheckUpdates(true);add(check,250,515,178,34);
            add(new Label{Text="Wersja "+Updates.Current,TextAlign=ContentAlignment.MiddleLeft},26,516,212,30);
            var ok=new Button{Text="Zapisz",BackColor=Blue,ForeColor=Color.White,FlatStyle=FlatStyle.Flat};
            var cancel=new Button{Text="Anuluj",DialogResult=DialogResult.Cancel,BackColor=Color.White,FlatStyle=FlatStyle.Flat};
            cancel.FlatAppearance.BorderSize=ok.FlatAppearance.BorderSize=0;
            var widget=new Switch("Rozmowa w Win+W • tylko podgląd",shareChat);
            add(widget,18,560,410,40);
            add(cancel,184,619,115,36);add(ok,309,619,119,36);
            f.AcceptButton=ok;f.CancelButton=cancel;
            ok.Click+=(s,e)=>{
                int oldM=mod,oldK=key;
                if(!Bind(flags[mods.SelectedIndex],codes[letters.SelectedIndex]))return;
                try{
                    if(registered!=run.Checked){
                        using(var rk=Registry.CurrentUser.CreateSubKey(RunPath)){
                            if(run.Checked)rk.SetValue("messengur",Command);else rk.DeleteValue("messengur",false);
                        }
                    }
                }catch(Exception ex){Bind(oldM,oldK);MessageBox.Show(f,"Błąd autostartu. "+ex.Message);return;}
                hiddenStart=quiet.Checked;floating=orb.Checked;pinned=above.Checked;
                compact=slim.Checked;zoom=70+size.SelectedIndex*5;
                shareChat=widget.Checked;
                ConfigureUpdates(auto.Checked);
                theme=choice.SelectedIndex;SetTheme();Save();f.Close();
            };
            try{
                // Suspend the chat pin for the entire modal session, including its child dialogs.
                TopMost=false;
                f.Owner=this;
                f.TopMost=pinned;
                PaintOptions();
                f.ShowDialog(this);
            }finally{
                dialog=null;
                if(!IsDisposed){TopMost=pinned;PaintPin();UpdateBubble();}
            }
        }
    }
    static bool Allowed(Uri u){
        return u.Scheme=="https" && u.IsDefaultPort && (u.Host=="www.facebook.com" || u.Host=="facebook.com" || u.Host=="m.facebook.com" || u.Host=="accountscenter.facebook.com");
    }
    static void External(Uri u){
        if(u.Scheme=="https" || u.Scheme=="http")
            try{Process.Start(new ProcessStartInfo(u.AbsoluteUri){UseShellExecute=true});}
            catch(Exception){MessageBox.Show("Nie udało się otworzyć linku w przeglądarce.");}
    }
    readonly Timer unreadTimer=new Timer{Interval=5000};
    bool checkingUnread;
    Icon unreadIcon;
    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr handle);
    Icon MakeUnreadIcon(){
        using(var bitmap=new Bitmap(32,32)){
            using(var g=Graphics.FromImage(bitmap)){
                g.SmoothingMode=SmoothingMode.AntiAlias;
                using(var small=new Icon(Icon,32,32))g.DrawIcon(small,0,0);
                g.FillEllipse(Brushes.Black,16,-1,17,17);
                g.FillEllipse(Brushes.Tomato,18,1,13,13);
            }
            var h=bitmap.GetHicon();
            try{using(var temp=Icon.FromHandle(h))return (Icon)temp.Clone();}
            finally{DestroyIcon(h);}
        }
    }
    const string unreadScript=@"(() => {
        if(location.origin!=='https://www.facebook.com' || !/^\/messages(?:\/|$)/.test(location.pathname))return false;
        // A title counter may belong to Facebook or lag behind the conversation list.
        const ignored='[hidden],[inert],[aria-hidden=true],[role=menu],[role=menuitem],[role=tab],button,[role=button],[role=tooltip],[role=banner],[role=dialog]';
        const visible=n=>!n.closest(ignored) && (n.checkVisibility?
            n.checkVisibility({checkOpacity:true,checkVisibilityCSS:true}):
            n.getClientRects().length>0 && getComputedStyle(n).visibility==='visible');
        const status=/^(?:[1-9]\d*\+?\s+)?(?:unread(?: messages?)?|nieprzeczytan(?:a|e|ych)(?: wiadomoś(?:ć|ci))?)$/i;
        const marked=n=>{
            if(!visible(n))return false;
            const label=(n.getAttribute('aria-label')||'').trim();
            if(/mark as (?:un)?read|oznacz jako/i.test(label))return false;
            return status.test(label) || (n.matches('a,[role=row],[role=link]') &&
                label.split(/\s*[,•·]\s*/).some(part=>status.test(part)));
        };
        for(const link of document.querySelectorAll('a[href*=""/messages/""]')){
            if(link.origin!==location.origin || !/^\/messages\/(?:e2ee\/)?t\/[\w.-]+\/?$/.test(link.pathname) || !visible(link))continue;
            const row=link.closest('[role=row],[role=listitem]')||link;
            if(marked(row) || Array.from(row.querySelectorAll('[aria-label]')).some(marked))return true;
        }
        return false;
    })()";
    async void CheckUnread(){
        if(checkingUnread || exiting || web.IsDisposed || web.CoreWebView2==null)return;
        checkingUnread=true;
        try{
            var result=await web.CoreWebView2.ExecuteScriptAsync(unreadScript);
            if(exiting || IsDisposed || bubble.IsDisposed || (result!="true" && result!="false"))return;
            bool next=result=="true";
            if(next==bubble.Unread)return;
            if(next && unreadIcon==null)unreadIcon=MakeUnreadIcon();
            bubble.Unread=next;
            bubble.Invalidate();
            tray.Icon=next?unreadIcon:Icon;
            tray.Text=next?"messengur • Nieprzeczytane wiadomości":"messengur • "+Shortcut;
        }catch(InvalidOperationException){} catch(COMException){} catch(System.Runtime.InteropServices.ExternalException){}
        finally{checkingUnread=false;}
    }
    async void StartWeb(){
        try{
            var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(folder,"Profile"));
            await web.EnsureCoreWebView2Async(env);
            var core=web.CoreWebView2;
            BrowserTheme();
            core.Settings.AreHostObjectsAllowed=false;
            core.Settings.IsWebMessageEnabled=false;
            core.NavigationStarting+=(s,e)=>{
                Uri u;
                if(!Uri.TryCreate(e.Uri,UriKind.Absolute,out u)){e.Cancel=true;return;}
                if(!Allowed(u)){e.Cancel=true; if(e.IsUserInitiated)External(u);}
            };
            core.NewWindowRequested+=(s,e)=>{
                e.Handled=true;
                Uri u;
                if(e.IsUserInitiated && Uri.TryCreate(e.Uri,UriKind.Absolute,out u))External(u);
            };
            core.SourceChanged+=(s,e)=>ApplyView();
            core.NavigationCompleted+=(s,e)=>ApplyView();
            core.DOMContentLoaded+=(s,e)=>ApplyView();
            unreadTimer.Tick+=(s,e)=>CheckUnread();
            core.DocumentTitleChanged+=(s,e)=>CheckUnread();
            unreadTimer.Start();
            core.Navigate(Home);
        }catch(Exception ex){
            if(!IsDisposed)MessageBox.Show(this,"Nie udało się uruchomić widoku. Sprawdź Microsoft Edge WebView2 Runtime.\n"+ex.Message,"messengur");
        }
    }
    static readonly string script=new StreamReader(typeof(Messengur).Assembly.GetManifestResourceStream("compact.js")).ReadToEnd();
    async void ApplyView(){
        if(web.IsDisposed || web.CoreWebView2==null)return;
        try{
            web.ZoomFactor=zoom/100.0;
            await web.CoreWebView2.ExecuteScriptAsync(script.Replace("OLED_ENABLED",oled?"true":"false").Replace("COMPACT_ENABLED",compact?"true":"false"));
        }catch(InvalidOperationException){} catch(COMException){}
    }
}
