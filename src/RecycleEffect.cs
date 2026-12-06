using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Diagnostics;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.IO;
using System.Security.Principal;
using System.Collections.Generic;
using Accessibility;
using System.Text;

public class Shredder : Form {
    [DllImport("user32")] static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string cls,string name);
    [DllImport("user32")] static extern IntPtr WindowFromPoint(Point p);
    [DllImport("user32")] static extern bool IsChild(IntPtr parent,IntPtr child);
    delegate IntPtr MouseCallback(int code, IntPtr message, IntPtr data);
    [DllImport("user32", SetLastError=true)] static extern IntPtr SetWindowsHookEx(int kind,MouseCallback callback,IntPtr module,uint thread);
    [DllImport("user32")] static extern bool UnhookWindowsHookEx(IntPtr hook);
    [DllImport("user32")] static extern IntPtr CallNextHookEx(IntPtr hook,int code,IntPtr message,IntPtr data);
    [DllImport("kernel32",CharSet=CharSet.Unicode)] static extern IntPtr GetModuleHandle(string name);
    readonly MouseCallback mouseCallback;
    IntPtr mouseHook;
    [DllImport("user32")] static extern bool SetProcessDPIAware();
    [DllImport("oleacc")] static extern int AccessibleObjectFromWindow(IntPtr hwnd,uint id,ref Guid iid,[MarshalAs(UnmanagedType.Interface)] out IAccessible acc);
    [DllImport("shell32",CharSet=CharSet.Unicode)] static extern int SHParseDisplayName(string name,IntPtr ctx,out IntPtr pidl,uint mask,out uint attrs);
    [DllImport("shell32")] static extern int SHGetNameFromIDList(IntPtr pidl,uint sigdn,out IntPtr name);
    static string BinName(){
        IntPtr pidl,name;uint attrs;
        if(SHParseDisplayName("shell:RecycleBinFolder",IntPtr.Zero,out pidl,0,out attrs)!=0)return null;
        try{
            if(SHGetNameFromIDList(pidl,0,out name)!=0)return null;
            try{return Marshal.PtrToStringUni(name);}finally{Marshal.FreeCoTaskMem(name);}
        }finally{Marshal.FreeCoTaskMem(pidl);}
    }
    static IntPtr DesktopList(){
        foreach(string cls in new string[]{"Progman","WorkerW"}){
            IntPtr host=IntPtr.Zero;
            while((host=FindWindowEx(IntPtr.Zero,host,cls,null))!=IntPtr.Zero){
                IntPtr view=FindWindowEx(host,IntPtr.Zero,"SHELLDLL_DefView",null);
                if(view!=IntPtr.Zero)return FindWindowEx(view,IntPtr.Zero,"SysListView32",null);
            }
        }
        return IntPtr.Zero;
    }
    static Rectangle FindBin(IntPtr list,string name,out int index){
        index=-1;
        if(list==IntPtr.Zero||name==null)return Rectangle.Empty;
        Guid iid=typeof(IAccessible).GUID;IAccessible acc;
        if(AccessibleObjectFromWindow(list,0xfffffffc,ref iid,out acc)!=0)return Rectangle.Empty;
        try{
            for(int i=1;i<=acc.accChildCount;i++){
                if(acc.get_accName(i)!=name)continue;
                int x,y,w,h;acc.accLocation(out x,out y,out w,out h,i);
                index=i-1;return new Rectangle(x,y,w,h);
            }
        }catch(COMException){}finally{Marshal.ReleaseComObject(acc);}
        return Rectangle.Empty;
    }
    readonly Timer timer=new Timer();
    readonly Stopwatch watch=new Stopwatch();
    readonly Stopwatch clock=Stopwatch.StartNew();
    readonly List<FileSystemWatcher> watchers=new List<FileSystemWatcher>();
    readonly string binName=BinName();
    long release=-10000, recycled=-10000;
    bool held;
    Point start;
    Point dropPoint;
    const double End=2.48;
    readonly System.Media.SoundPlayer sound=new System.Media.SoundPlayer(
        typeof(Shredder).Assembly.GetManifestResourceStream("shred.wav"));
    protected override bool ShowWithoutActivation { get{return true;} }
    protected override CreateParams CreateParams { get {var p=base.CreateParams;p.ExStyle|=0x08000000|0x20|0x80;return p;} }
    public Shredder(){
        FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;
        BackColor=Color.Fuchsia;TransparencyKey=BackColor;DoubleBuffered=true;
        StartPosition=FormStartPosition.Manual;
        IntPtr handle=Handle;
        string sid=WindowsIdentity.GetCurrent().User.Value;
        foreach(var drive in DriveInfo.GetDrives()){
            if(drive.DriveType!=DriveType.Fixed && drive.DriveType!=DriveType.Removable)continue;
            string path=Path.Combine(drive.Name,"$Recycle.Bin",sid);
            try{
                if(!Directory.Exists(path))continue;
                var fs=new FileSystemWatcher(path,"$I*");
                fs.NotifyFilter=NotifyFilters.FileName;fs.SynchronizingObject=this;
                fs.Created+=OnRecycled;
                fs.Renamed+=OnRecycled;
                fs.EnableRaisingEvents=true;watchers.Add(fs);
            }catch(IOException){}catch(UnauthorizedAccessException){}
        }
        sound.Load();
        timer.Interval=30;
        timer.Tick+=DrawFrame;
        mouseCallback=OnMouse;
        mouseHook=SetWindowsHookEx(14,mouseCallback,GetModuleHandle(null),0);
        if(mouseHook==IntPtr.Zero)throw new System.ComponentModel.Win32Exception();
    }
    IntPtr OnMouse(int code,IntPtr message,IntPtr data){
        // Keep the synchronous hook short. Resolve the desktop icon only on a recycle event.
        if(code>=0 && (message==(IntPtr)0x201 || message==(IntPtr)0x202)){
            Point point=new Point(Marshal.ReadInt32(data),Marshal.ReadInt32(data,4));
            if(message==(IntPtr)0x201){
                held=true;start=point;release=-10000;
            }else if(held){
                held=false;
                if(Math.Abs(point.X-start.X)+Math.Abs(point.Y-start.Y)>6){
                    dropPoint=point;release=clock.ElapsedMilliseconds;
                    if(recycled>=0 && recycled>=release-200)BeginInvoke((Action)TryPlay);
                }
            }
        }
        return CallNextHookEx(IntPtr.Zero,code,message,data);
    }
    void OnRecycled(object sender,FileSystemEventArgs e){
        recycled=clock.ElapsedMilliseconds;
        TryPlay();
    }
    void TryPlay(){
        if(release<0 || recycled<0 || recycled<release-200 || clock.ElapsedMilliseconds-release>=5000)return;
        IntPtr list=DesktopList(),hit=WindowFromPoint(dropPoint);
        if(list==IntPtr.Zero || (hit!=list && !IsChild(list,hit)))return;
        int index;Rectangle target=FindBin(list,binName,out index);
        if(!target.Contains(dropPoint))return;
        release=recycled=-10000;
        Rectangle slot=IconGeometry.Read(list,index);
        if(slot.Height<12)return;
        // Explorer pads the icon image by two pixels above and below.
        int size=slot.Height-4;
        Bounds=new Rectangle(slot.Left+(slot.Width-size)/2,slot.Top+2,size,size);
        watch.Restart();Show();sound.Play();timer.Start();
    }
    void DrawFrame(object sender,EventArgs e){
        if(watch.Elapsed.TotalSeconds>=End){timer.Stop();Hide();watch.Reset();}
        else Invalidate();
    }
    protected override void Dispose(bool disposing){
        if(disposing){
            if(mouseHook!=IntPtr.Zero){UnhookWindowsHookEx(mouseHook);mouseHook=IntPtr.Zero;}
            foreach(var fs in watchers)fs.Dispose();
            timer.Dispose();sound.Dispose();
        }
        base.Dispose(disposing);
    }
    protected override void OnPaint(PaintEventArgs e){
        PaintPaper(e.Graphics,ClientSize.Width,watch.Elapsed.TotalSeconds);
    }
    static void PaintPaper(Graphics g,int size,double time){
        // Coordinates match the 256 px master artwork for both shell icons.
        g.ScaleTransform(size/256f,size/256f);
        using(Brush paper=new SolidBrush(Color.FromArgb(246,243,223)))
        using(Brush shadow=new SolidBrush(Color.FromArgb(174,197,183)))
        using(Brush print=new SolidBrush(Color.FromArgb(112,135,132))){
            GraphicsState feed=g.Save();
            g.SetClip(new Rectangle(31,0,194,48));
            double progress=Math.Min(1,time/1.20);
            int y=(int)(-30+80*progress);
            g.FillPolygon(paper,new Point[]{new Point(64,y),new Point(164,y),new Point(187,y+23),new Point(187,y+90),new Point(64,y+90)});
            g.FillPolygon(shadow,new Point[]{new Point(164,y),new Point(164,y+23),new Point(187,y+23)});
            for(int i=0;i<3;i++)g.FillRectangle(print,78,y+23+i*11,i==0?40:71,4);
            g.Restore(feed);
            GraphicsState bin=g.Save();
            g.SetClip(new Rectangle(54,128,146,80));
            for(int col=0;col<8;col++){
                float x=63+col*18;
                double delay=((col*5)%8)*.026;
                for(int row=0;row<3;row++){
                    double age=time-(.18+delay+row*.32);
                    if(age<=0)continue;
                    double fall=Math.Max(0,age-.30);
                    double settle=Math.Min(1,fall/(.55+(col%3)*.055));
                    double remaining=Math.Min(1,Math.Max(0,(2.36-time-delay*.4)/.34));
                    if(remaining==0)continue;
                    float length=(float)(15*Math.Min(1,age/.30)*(1-.46*settle)*remaining);
                    float drift=(float)(Math.Sin(col*1.9+row)*7*settle);
                    float py=(float)(130+settle*settle*(64+(col%3)*3-row*3));
                    GraphicsState piece=g.Save();
                    g.TranslateTransform(x+drift,py);
                    g.RotateTransform((float)(Math.Sin(col+row)*64*settle+13*Math.Sin(fall*10)*settle));
                    float width=(float)((5+4*Math.Abs(Math.Cos(fall*7+row)))*remaining);
                    g.FillRectangle((col+row)%3==0?shadow:paper,-width/2,0,width,length);
                    g.Restore(piece);
                }
            }
            g.Restore(bin);
        }
    }
    [STAThread] public static void Main(){
        SetProcessDPIAware(); Application.EnableVisualStyles();
        bool first;
        using(var single=new System.Threading.Mutex(false,@"Local\DesktopRecycleShredAnimation",out first)){
            if(!first)return;
            using(var app=new Shredder())Application.Run();
        }
    }
}



