using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

public static class SnowDesktop {
    [STAThread] public static void Main() {
        bool created;
        using (var mutex = new System.Threading.Mutex(true, "Local\\SnowDesktopOverlay_2026", out created)) {
            if (!created) { MessageBox.Show("SnowDesktop is already running. Check the system tray."); return; }
            try { Native.SetProcessDpiAwarenessContext(new IntPtr(-4)); } catch { try { Native.SetProcessDPIAware(); } catch {} }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using (var overlay = new SnowOverlay()) Application.Run(overlay);
        }
    }
}
internal static class Native {
    internal const int WS_EX_LAYERED=0x80000, WS_EX_TRANSPARENT=0x20, WS_EX_TOOLWINDOW=0x80, WS_EX_NOACTIVATE=0x08000000;
    [StructLayout(LayoutKind.Sequential)] internal struct RECT { public int l,t,r,b; public Rectangle Rect {get{return Rectangle.FromLTRB(l,t,r,b);}} }
    [StructLayout(LayoutKind.Sequential)] internal struct POINT {public int x,y; public POINT(int x,int y){this.x=x;this.y=y;}}
    [StructLayout(LayoutKind.Sequential)] internal struct SIZE {public int x,y; public SIZE(int x,int y){this.x=x;this.y=y;}}
    [StructLayout(LayoutKind.Sequential, Pack=1)] internal struct BLEND {public byte op,flags,alpha,format;}
    [StructLayout(LayoutKind.Sequential)] internal struct BI { public uint size; public int width,height; public ushort planes,bits; public uint compression,image; public int xppm,yppm; public uint used,important; }
    internal delegate bool EnumProc(IntPtr h,IntPtr l);
    [DllImport("user32.dll")] internal static extern bool SetProcessDpiAwarenessContext(IntPtr v);
    [DllImport("user32.dll")] internal static extern bool SetProcessDPIAware();
    [DllImport("winmm.dll")] internal static extern uint timeBeginPeriod(uint period);
    [DllImport("winmm.dll")] internal static extern uint timeEndPeriod(uint period);
    [DllImport("user32.dll")] internal static extern bool EnumWindows(EnumProc cb,IntPtr l);
    [DllImport("user32.dll")] internal static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] internal static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] internal static extern bool IsZoomed(IntPtr h);
    [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll", EntryPoint="GetWindowLongW")] internal static extern int GetWindowLong(IntPtr h,int index);
    [DllImport("user32.dll")] internal static extern bool GetWindowRect(IntPtr h,out RECT r);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] internal static extern int GetClassName(IntPtr h,System.Text.StringBuilder s,int n);
    [DllImport("dwmapi.dll")] internal static extern int DwmGetWindowAttribute(IntPtr h,int a,out RECT r,int size);
    [DllImport("dwmapi.dll",EntryPoint="DwmGetWindowAttribute")] internal static extern int DwmGetInt(IntPtr h,int a,out int r,int size);
    [DllImport("user32.dll")] internal static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] internal static extern int ReleaseDC(IntPtr h,IntPtr dc);
    [DllImport("gdi32.dll")] internal static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] internal static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")] internal static extern IntPtr CreateDIBSection(IntPtr dc,ref BI info,uint usage,out IntPtr bits,IntPtr sec,uint off);
    [DllImport("gdi32.dll")] internal static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
    [DllImport("gdi32.dll")] internal static extern bool DeleteObject(IntPtr obj);
    [DllImport("user32.dll",SetLastError=true)] internal static extern bool UpdateLayeredWindow(IntPtr h,IntPtr dst,ref POINT p,ref SIZE s,IntPtr src,ref POINT origin,uint key,ref BLEND blend,uint flags);
}
internal sealed class SnowOverlay : Form {
    sealed class Flake { public float x,y,v,dx,r,phase,ignoreLanding; public int alpha; public bool shed; }
    sealed class Bank { public float[] depth; public float[] ripple; public Rectangle rect; public int z; public bool[] visible; }
    sealed class Surface { public Rectangle r; public Bank bank; public IntPtr h; public bool taskbar,app,maximized; }
    sealed class Monitor { public Rectangle bounds; public bool hidden; }
    readonly List<Monitor> monitors = new List<Monitor>();
    readonly HashSet<IntPtr> seen = new HashSet<IntPtr>();
    readonly List<IntPtr> remove = new List<IntPtr>();
    readonly System.Text.StringBuilder classBuffer = new System.Text.StringBuilder(256);
    readonly Random rng = new Random();
    readonly List<Flake> flakes = new List<Flake>();
    readonly List<Surface> surfaces = new List<Surface>();
    readonly Dictionary<IntPtr,Bank> banks = new Dictionary<IntPtr,Bank>();
    readonly Timer timer = new Timer();
    readonly NotifyIcon tray = new NotifyIcon();
    readonly ContextMenuStrip menu = new ContextMenuStrip();
    readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
    Rectangle area;
    IntPtr mem=IntPtr.Zero, dib=IntPtr.Zero, old=IntPtr.Zero;
    Bitmap canvas;
    bool paused=false, accumulate=true, melt=true, cleaned=false, hideMaximized=true, allHidden=false, blanked=false;
    int density=1, shedBudget=0;
    bool highResolutionTimer=false;
    long lastMonitorCheck;
    float elapsed=0, spawnBudget=0;
    long lastTime;
    readonly SolidBrush[] snowBrush = new SolidBrush[256];
    readonly SolidBrush bankBrush = new SolidBrush(Color.FromArgb(245,237,247,255));
    readonly SolidBrush shadeBrush = new SolidBrush(Color.FromArgb(145,161,190,222));
    const int Step=7;
    public SnowOverlay() {
        FormBorderStyle=FormBorderStyle.None; ShowInTaskbar=false; TopMost=true;
        StartPosition=FormStartPosition.Manual;
        area=SystemInformation.VirtualScreen; Bounds=area;
        tray.Icon=SystemIcons.Information; tray.Text="SnowDesktop 2.0 - snieg na pulpicie"; tray.Visible=true;
        var intensity = new ToolStripMenuItem("Intensywnosc sniegu");
        string[] names={"Lekka","Normalna","Sniezyca"};
        for(int i=0;i<names.Length;i++){int j=i;var item=new ToolStripMenuItem(names[i]);item.Checked=i==density;item.Click+=delegate{density=j;foreach(ToolStripMenuItem it in intensity.DropDownItems)it.Checked=false;item.Checked=true;};intensity.DropDownItems.Add(item);}
        menu.Items.Add(intensity);
        var accum=new ToolStripMenuItem("Snieg na oknach i pasku zadan");accum.Checked=true;accum.CheckOnClick=true;accum.CheckedChanged+=delegate{accumulate=accum.Checked;if(!accumulate)ClearBanks();};menu.Items.Add(accum);
        var melting=new ToolStripMenuItem("Powolne topnienie");melting.Checked=true;melting.CheckOnClick=true;melting.CheckedChanged+=delegate{melt=melting.Checked;};menu.Items.Add(melting);
        var hide=new ToolStripMenuItem("Ukrywaj snieg w trybie maksymalnym");hide.Checked=true;hide.CheckOnClick=true;hide.CheckedChanged+=delegate{hideMaximized=hide.Checked;};menu.Items.Add(hide);
        menu.Items.Add("Usun zalegajacy snieg",null,delegate{ClearBanks();});
        var pause=new ToolStripMenuItem("Wstrzymaj efekt");pause.Click+=delegate{paused=!paused;pause.Text=paused?"Wznow efekt":"Wstrzymaj efekt";lastTime=clock.ElapsedMilliseconds;if(paused && canvas!=null){using(Graphics g=Graphics.FromImage(canvas)){g.Clear(Color.Transparent);}Present();}};menu.Items.Add(pause);
        menu.Items.Add(new ToolStripSeparator());menu.Items.Add("Zakoncz SnowDesktop",null,delegate{Close();});
        tray.ContextMenuStrip=menu;
        for(int i=0;i<256;i++)snowBrush[i]=new SolidBrush(Color.FromArgb(i,250,253,255));
        timer.Interval=15;timer.Tick+=delegate{Tick();};
        Shown+=delegate{try{highResolutionTimer=Native.timeBeginPeriod(1)==0;}catch{}Allocate();RefreshMonitors();RefreshSurfaces(0);if(!allHidden)for(int i=0;i<160;i++)Spawn(true);lastTime=clock.ElapsedMilliseconds;timer.Start();};
    }
    protected override bool ShowWithoutActivation {get{return true;}}
    protected override CreateParams CreateParams {get{CreateParams p=base.CreateParams;p.ExStyle|=Native.WS_EX_LAYERED|Native.WS_EX_TRANSPARENT|Native.WS_EX_TOOLWINDOW|Native.WS_EX_NOACTIVATE;return p;}}
    protected override void WndProc(ref Message m){if(m.Msg==0x84){m.Result=new IntPtr(-1);return;}if(m.Msg==0x21){m.Result=new IntPtr(3);return;}base.WndProc(ref m);}
    void Allocate(){FreeCanvas();area=SystemInformation.VirtualScreen;Bounds=area;int w=area.Width,h=area.Height;var info=new Native.BI();info.size=(uint)Marshal.SizeOf(typeof(Native.BI));info.width=w;info.height=-h;info.planes=1;info.bits=32;mem=Native.CreateCompatibleDC(IntPtr.Zero);IntPtr pixels;dib=Native.CreateDIBSection(mem,ref info,0,out pixels,IntPtr.Zero,0);if(dib==IntPtr.Zero||mem==IntPtr.Zero)throw new InvalidOperationException("Could not allocate snow overlay.");old=Native.SelectObject(mem,dib);canvas=new Bitmap(w,h,w*4,PixelFormat.Format32bppPArgb,pixels);}
    void FreeCanvas(){if(canvas!=null){canvas.Dispose();canvas=null;}if(mem!=IntPtr.Zero&&old!=IntPtr.Zero)Native.SelectObject(mem,old);if(dib!=IntPtr.Zero)Native.DeleteObject(dib);if(mem!=IntPtr.Zero)Native.DeleteDC(mem);mem=dib=old=IntPtr.Zero;}
    void Present(){var p=new Native.POINT(area.X,area.Y);var s=new Native.SIZE(area.Width,area.Height);var origin=new Native.POINT(0,0);var blend=new Native.BLEND();blend.alpha=255;blend.format=1;IntPtr dc=Native.GetDC(IntPtr.Zero);try{Native.UpdateLayeredWindow(Handle,dc,ref p,ref s,mem,ref origin,0,ref blend,2);}finally{Native.ReleaseDC(IntPtr.Zero,dc);}}
    void ClearBanks(){foreach(Bank b in banks.Values)Array.Clear(b.depth,0,b.depth.Length);flakes.RemoveAll(delegate(Flake f){return f.shed;});}
    void RefreshMonitors(){
        monitors.Clear();foreach(Screen screen in Screen.AllScreens){Rectangle r=screen.Bounds;r.Offset(-area.X,-area.Y);monitors.Add(new Monitor{bounds=r});}
        lastMonitorCheck=clock.ElapsedMilliseconds;
    }
    bool HiddenAt(float x,float y){foreach(Monitor m in monitors)if(m.hidden&&x>=m.bounds.Left&&x<m.bounds.Right&&y>=m.bounds.Top&&y<m.bounds.Bottom)return true;return false;}
    bool EdgeHasSpace(Rectangle r){foreach(Monitor m in monitors)if(!m.hidden&&r.Top>=m.bounds.Top&&r.Top<m.bounds.Bottom&&r.Left<m.bounds.Right&&r.Right>m.bounds.Left)return true;return false;}
    static bool Covers(Rectangle r,Rectangle m){return r.Left<=m.Left+2&&r.Top<=m.Top+2&&r.Right>=m.Right-2&&r.Bottom>=m.Bottom-2;}
    static long Overlap(Rectangle a,Rectangle b){Rectangle i=Rectangle.Intersect(a,b);return (long)i.Width*i.Height;}
    Monitor MainMonitor(Rectangle r){Monitor best=null;long n=0;foreach(Monitor m in monitors){long v=Overlap(r,m.bounds);if(v>n){best=m;n=v;}}return best;}
    void UpdateHiddenMonitors(){
        IntPtr fg=Native.GetForegroundWindow();
        allHidden=monitors.Count>0;
        foreach(Monitor m in monitors){
            m.hidden=false;
            if(hideMaximized){
                Surface top=null;
                // The foreground app takes precedence on its own monitor. On other
                // monitors, use the first substantial app in native Z order.
                foreach(Surface s in surfaces){if(!s.app)continue;if(MainMonitor(s.r)!=m&&!Covers(s.r,m.bounds))continue;if(top==null)top=s;if(s.h==fg){top=s;break;}}
                if(top!=null)m.hidden=Covers(top.r,m.bounds)||(top.maximized&&MainMonitor(top.r)==m);
            }
            if(!m.hidden)allHidden=false;
        }
    }
    void Shed(Bank b, Rectangle next,float dt){
        if(!accumulate||dt<=0||b.rect.IsEmpty)return;
        float dx=next.Left-b.rect.Left,dy=next.Top-b.rect.Top;
        float distance=(float)Math.Sqrt(dx*dx+dy*dy);
        if(distance<0.7f)return;
        float speed=distance/Math.Max(dt,0.008f);
        float fraction=1f-(float)Math.Exp(-distance*0.017f);
        fraction=Math.Min(0.92f,fraction);
        int start=rng.Next(b.depth.Length);
        for(int k=0;k<b.depth.Length;k++){
            int i=(start+k)%b.depth.Length;
            float oldDepth=b.depth[i];if(oldDepth<0.12f)continue;
            float amount=oldDepth*fraction*(0.7f+0.5f*b.ripple[i]);amount=Math.Min(oldDepth,amount);
            b.depth[i]=oldDepth-amount;
            if(!b.visible[i]||shedBudget<=0||flakes.Count>=3600)continue;
            float expected=amount*Step/5.5f;
            int count=(int)expected;if(rng.NextDouble()<expected-count)count++;count=Math.Min(5,count);
            for(int j=0;j<count&&shedBudget>0&&flakes.Count<3600;j++){
                float t=(float)rng.NextDouble();
                float x=b.rect.Left+i*Step+(float)rng.NextDouble()*Step+dx*t;
                float y=b.rect.Top+dy*t-oldDepth*(float)rng.NextDouble();
                if(HiddenAt(x,y))continue;
                float radius=0.65f+(float)rng.NextDouble()*1.75f;
                float inherit=Math.Min(85,speed*0.14f)/Math.Max(1,distance);
                flakes.Add(new Flake{x=x,y=y,dx=dx*inherit+(float)(rng.NextDouble()*50-25),v=dy*inherit+18+(float)rng.NextDouble()*40,r=radius,phase=(float)(rng.NextDouble()*6.28),alpha=rng.Next(170,251),shed=true,ignoreLanding=0.20f});shedBudget--;
            }
        }
    }
    Bank GetBank(IntPtr id,Rectangle r,int z,float dt,bool moving){
        seen.Add(id);int n=Math.Max(2,(r.Width+Step-1)/Step);Bank b;
        if(banks.TryGetValue(id,out b)&&moving)Shed(b,r,dt);
        if(b==null||b.depth.Length!=n){Bank previous=b;b=new Bank{depth=new float[n],ripple=new float[n],visible=new bool[n]};for(int i=0;i<n;i++){b.ripple[i]=0.5f+(float)rng.NextDouble()*0.8f;if(previous!=null&&i<previous.depth.Length){b.depth[i]=previous.depth[i];b.ripple[i]=previous.ripple[i];}}banks[id]=b;}
        b.rect=r;b.z=z;return b;
    }
    void RefreshSurfaces(float dt){
        surfaces.Clear();seen.Clear();shedBudget=120;
        Native.EnumWindows(delegate(IntPtr h,IntPtr unused){
            if(h==Handle||!Native.IsWindowVisible(h)||Native.IsIconic(h))return true;
            classBuffer.Length=0;Native.GetClassName(h,classBuffer,classBuffer.Capacity);string cls=classBuffer.ToString();
            if(cls=="Progman"||cls=="WorkerW"||cls=="tooltips_class32"||cls=="#32768"||cls=="SysShadow"||cls=="NotifyIconOverflowWindow"||cls=="TopLevelWindowForOverflowXamlIsland")return true;
            int cloaked;try{if(Native.DwmGetInt(h,14,out cloaked,4)==0&&cloaked!=0)return true;}catch{}
            Native.RECT nr;bool valid=false;try{valid=Native.DwmGetWindowAttribute(h,9,out nr,16)==0;}catch{nr=new Native.RECT();}if(!valid&&!Native.GetWindowRect(h,out nr))return true;
            Rectangle r=nr.Rect;r.Offset(-area.X,-area.Y);if(r.Width<55||r.Height<26||!r.IntersectsWith(new Rectangle(0,0,area.Width,area.Height)))return true;
            bool taskbar=cls=="Shell_TrayWnd"||cls=="Shell_SecondaryTrayWnd";
            bool zoom=Native.IsZoomed(h);bool tool=(Native.GetWindowLong(h,-20)&Native.WS_EX_TOOLWINDOW)!=0;
            bool app=!taskbar&&(!tool||h==Native.GetForegroundWindow())&&r.Width>=160&&r.Height>=100;
            surfaces.Add(new Surface{h=h,r=r,taskbar=taskbar,app=app,maximized=zoom});return true;
        },IntPtr.Zero);
        UpdateHiddenMonitors();
        if(accumulate&&!allHidden){
            for(int z=0;z<surfaces.Count;z++){
                Surface s=surfaces[z];Rectangle r=s.r;
                if(!s.maximized&&r.Top>=0&&r.Top<area.Height&&r.Width<=area.Width*2&&EdgeHasSpace(r)){
                    bool fullscreen=false;foreach(Monitor m in monitors)if(Covers(r,m.bounds)){fullscreen=true;break;}
                    if(!fullscreen)s.bank=GetBank(s.h,r,z,dt,!s.taskbar);
                }
            }
            for(int i=0;i<monitors.Count;i++){
                Monitor m=monitors[i];if(m.hidden)continue;Rectangle sr=m.bounds;
                Rectangle r=new Rectangle(sr.Left,sr.Bottom-1,sr.Width,1);
                Bank b=GetBank(new IntPtr(-1000-i),r,surfaces.Count,dt,false);surfaces.Add(new Surface{r=r,bank=b});
            }
        }
        remove.Clear();foreach(IntPtr h in banks.Keys)if(!seen.Contains(h))remove.Add(h);foreach(IntPtr h in remove)banks.Remove(h);
        foreach(Surface s in surfaces){Bank b=s.bank;if(b==null)continue;int y=b.rect.Top;
            for(int i=0;i<b.depth.Length;i++){int x=b.rect.Left+i*Step+Step/2;b.visible[i]=x>=0&&x<area.Width&&y>=0&&y<area.Height&&!HiddenAt(x,y);if(HiddenAt(x,y))b.depth[i]=0;}
            // Clip covered parts in contiguous ranges instead of testing every
            // snow cell against every other window.
            for(int j=0;j<b.z;j++){Rectangle r=surfaces[j].r;if(y<r.Top||y>=r.Bottom||r.Right<=b.rect.Left||r.Left>=b.rect.Right)continue;
                int first=Math.Max(0,(int)Math.Ceiling((r.Left-b.rect.Left-Step/2)/(double)Step));int end=Math.Min(b.depth.Length,(int)Math.Ceiling((r.Right-b.rect.Left-Step/2)/(double)Step));for(int i=first;i<end;i++)b.visible[i]=false;
            }
        }
    }
    void Spawn(bool anywhere){float r=(float)(0.65+rng.NextDouble()*2.2);flakes.Add(new Flake{x=(float)rng.NextDouble()*area.Width,y=anywhere?(float)rng.NextDouble()*area.Height:-5-r,dx=(float)(rng.NextDouble()*18-9),v=23+r*12+(float)rng.NextDouble()*25,r=r,phase=(float)(rng.NextDouble()*6.28),alpha=rng.Next(95,235)});}
    bool Land(Flake f,float prev){if(!accumulate||f.y<0||f.ignoreLanding>0)return false;Bank best=null;int idx=0;float bestY=float.MaxValue;foreach(Surface s in surfaces){Bank b=s.bank;if(b==null||f.x<b.rect.Left||f.x>=b.rect.Right)continue;int i=(int)(f.x-b.rect.Left)/Step;if(i<0||i>=b.depth.Length||!b.visible[i])continue;float y=b.rect.Top-b.depth[i];if(prev+f.r<=y+0.6f&&f.y+f.r>=y&&y<bestY){best=b;idx=i;bestY=y;}}
        if(best==null)return false;for(int j=-2;j<=2;j++){int k=idx+j;if(k<0||k>=best.depth.Length||!best.visible[k])continue;float d=(j==0?1.5f:Math.Abs(j)==1?0.65f:0.22f)*(0.65f+f.r*0.3f);best.depth[k]=Math.Min(19,best.depth[k]+d);}return true;}
    void DrawBank(Graphics g,Bank b){int n=b.depth.Length;int i=0;while(i<n){while(i<n&&(!b.visible[i]||b.depth[i]<0.12f))i++;int start=i;while(i<n&&b.visible[i]&&b.depth[i]>=0.12f)i++;int end=i;if(end<=start)continue;float y=b.rect.Top;float left=b.rect.Left+start*Step,right=Math.Min(b.rect.Right,b.rect.Left+end*Step);var pts=new List<PointF>();pts.Add(new PointF(left,y+0.9f));pts.Add(new PointF(left,y-Math.Min(b.depth[start],1.2f)));for(int k=start;k<end;k++){float x=Math.Min(right,b.rect.Left+k*Step+Step*0.5f);pts.Add(new PointF(x,y-b.depth[k]-b.ripple[k]*Math.Min(1,b.depth[k])));}pts.Add(new PointF(right,y-Math.Min(b.depth[end-1],1.2f)));pts.Add(new PointF(right,y+0.9f));g.FillPolygon(bankBrush,pts.ToArray());g.FillRectangle(shadeBrush,left,y,right-left,0.8f);}}
    void Tick(){
        if(paused)return;long now=clock.ElapsedMilliseconds;float dt=Math.Min(0.08f,Math.Max(0.001f,(now-lastTime)/1000f));lastTime=now;elapsed+=dt;
        if(now-lastMonitorCheck>=500){if(area!=SystemInformation.VirtualScreen){Allocate();flakes.Clear();banks.Clear();blanked=false;}RefreshMonitors();}
        // Sample real DWM window geometry for every rendered frame. Never ease
        // bank positions toward old coordinates: snow stays attached while dragging.
        RefreshSurfaces(dt);
        if(allHidden){timer.Interval=80;flakes.Clear();spawnBudget=0;if(!blanked&&canvas!=null){using(Graphics g=Graphics.FromImage(canvas)){g.Clear(Color.Transparent);}Present();blanked=true;}return;}
        if(timer.Interval!=15)timer.Interval=15;
        if(blanked){blanked=false;for(int i=0;i<90;i++)Spawn(true);}
        float scale=Math.Max(0.35f,area.Width*(float)area.Height/2073600f);float rate=(density==0?24:density==1?58:135)*scale;int limit=(int)Math.Min(2600,(density==0?260:density==1?650:1500)*scale);spawnBudget=Math.Min(15,spawnBudget+dt*rate);while(spawnBudget>=1&&flakes.Count<limit){Spawn(false);spawnBudget--;}
        if(accumulate&&melt){foreach(Bank b in banks.Values)for(int k=0;k<b.depth.Length;k++)b.depth[k]=Math.Max(0,b.depth[k]-dt*0.025f);}
        for(int i=flakes.Count-1;i>=0;i--){
            Flake f=flakes[i];float prev=f.y;f.ignoreLanding=Math.Max(0,f.ignoreLanding-dt);
            if(f.shed){f.v=Math.Min(240,f.v+210*dt);f.dx*=Math.Max(0,1-0.8f*dt);}
            f.y+=f.v*dt;f.x+=(f.dx+(float)Math.Sin(elapsed*0.8+f.phase)*15+(float)Math.Sin(elapsed*0.17)*8)*dt;
            if(f.shed&&(f.x<-8||f.x>area.Width+8)){flakes.RemoveAt(i);continue;}
            if(f.x<-5)f.x=area.Width+4;if(f.x>area.Width+5)f.x=-4;
            if(HiddenAt(f.x,f.y)||Land(f,prev)||f.y>area.Height+7)flakes.RemoveAt(i);
        }
        using(Graphics g=Graphics.FromImage(canvas)){
            g.CompositingMode=CompositingMode.SourceCopy;g.Clear(Color.Transparent);g.CompositingMode=CompositingMode.SourceOver;g.SmoothingMode=SmoothingMode.AntiAlias;
            foreach(Monitor m in monitors)if(m.hidden)g.ExcludeClip(m.bounds);
            if(accumulate){for(int i=surfaces.Count-1;i>=0;i--)if(surfaces[i].bank!=null)DrawBank(g,surfaces[i].bank);}
            foreach(Flake f in flakes)g.FillEllipse(snowBrush[f.alpha],f.x-f.r,f.y-f.r,f.r*2,f.r*2);
        }
        Present();
    }
    protected override void Dispose(bool disposing){if(disposing&&!cleaned){cleaned=true;timer.Stop();timer.Dispose();if(highResolutionTimer){try{Native.timeEndPeriod(1);}catch{}highResolutionTimer=false;}tray.Visible=false;tray.Dispose();menu.Dispose();foreach(SolidBrush b in snowBrush)if(b!=null)b.Dispose();bankBrush.Dispose();shadeBrush.Dispose();FreeCanvas();}base.Dispose(disposing);}
}
