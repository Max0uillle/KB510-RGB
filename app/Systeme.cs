using System; using System.Diagnostics; using System.Drawing; using System.Drawing.Drawing2D; using System.Drawing.Imaging; using System.IO; using System.Reflection; using System.Runtime.InteropServices; using System.Threading; using Microsoft.Win32;
namespace Kb510 {
/// <summary>Ecoute le son sorti par le PC (jamais le micro) et le decoupe en 16 bandes. S'arrete seul quand plus rien ne s'en sert.</summary>
public static class Son {
  [ComImport,Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] internal class Enumerateur {}
  [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] internal interface IEnum { [PreserveSig] int EnumAudioEndpoints(int f,int m,out IntPtr d); [PreserveSig] int GetDefaultAudioEndpoint(int f,int r,out IDevice d); }
  [ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] internal interface IDevice { [PreserveSig] int Activate(ref Guid i,int c,IntPtr p,[MarshalAs(UnmanagedType.IUnknown)] out object o); [PreserveSig] int OpenPropertyStore(int a,out IntPtr p); [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id); }
  [ComImport,Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IClient { [PreserveSig] int Initialize(int mode,int flags,long duree,long periode,IntPtr format,IntPtr session); [PreserveSig] int GetBufferSize(out int n); [PreserveSig] int GetStreamLatency(out long l); [PreserveSig] int GetCurrentPadding(out int p); [PreserveSig] int IsFormatSupported(int m,IntPtr f,out IntPtr c); [PreserveSig] int GetMixFormat(out IntPtr f); [PreserveSig] int GetDevicePeriod(out long a,out long b); [PreserveSig] int Start(); [PreserveSig] int Stop(); [PreserveSig] int Reset(); [PreserveSig] int SetEventHandle(IntPtr h); [PreserveSig] int GetService(ref Guid i,[MarshalAs(UnmanagedType.IUnknown)] out object o); }
  [ComImport,Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface ICapture { [PreserveSig] int GetBuffer(out IntPtr d,out int n,out int flags,out long p,out long q); [PreserveSig] int ReleaseBuffer(int n); [PreserveSig] int GetNextPacketSize(out int n); }
  static volatile float[] bandes=new float[16]; static long demande; static int actif; public static string Erreur="";
  public static float[] Bandes(){ Interlocked.Exchange(ref demande,Stopwatch.GetTimestamp()); if(Interlocked.CompareExchange(ref actif,1,0)==0){ Thread t=new Thread(Ecouter); t.IsBackground=true; t.Name="son"; t.SetApartmentState(ApartmentState.MTA); t.Start(); } return bandes; }
  public static float[] Faux(double t){ float[] b=new float[16]; for(int i=0;i<16;i++){ double c=Math.Pow(Math.Max(0,Math.Sin(t*5.2)),6)*(i<4?.5:0); b[i]=(float)Math.Min(1,Math.Max(.05,.5-.018*i+.28*Math.Sin(t*2.3+i*.75)*Math.Sin(t*1.1-i*.4)+c)); } return b; }
  static bool Utile(){ return (Stopwatch.GetTimestamp()-Interlocked.Read(ref demande))/(double)Stopwatch.Frequency<2; }
  static void V(int hr){ if(hr<0) Marshal.ThrowExceptionForHR(hr); }
  static void Ecouter(){
    try { while(Utile()){ try { Session(); } catch(Exception e){ Erreur=e.Message; bandes=new float[16]; Thread.Sleep(800); } } } finally { bandes=new float[16]; Interlocked.Exchange(ref actif,0); } }
  static void Session(){
    IEnum en=(IEnum)new Enumerateur(); IDevice d; V(en.GetDefaultAudioEndpoint(0,1,out d)); string id; V(d.GetId(out id)); Guid g=typeof(IClient).GUID; object o; V(d.Activate(ref g,23,IntPtr.Zero,out o)); IClient c=(IClient)o; IntPtr f; V(c.GetMixFormat(out f));
    int tag=(ushort)Marshal.ReadInt16(f),can=Marshal.ReadInt16(f,2),hz=Marshal.ReadInt32(f,4),bloc=Marshal.ReadInt16(f,12),bits=Marshal.ReadInt16(f,14); if(tag==0xFFFE) tag=Marshal.ReadInt32(f,24)&0xFFFF; bool flot=tag==3&&bits==32; if(!flot&&bits!=16) throw new NotSupportedException("format audio "+tag+"/"+bits);
    V(c.Initialize(0,0x20000,1000000,0,f,IntPtr.Zero)); Marshal.FreeCoTaskMem(f); g=typeof(ICapture).GUID; V(c.GetService(ref g,out o)); ICapture cap=(ICapture)o; V(c.Start()); Erreur="";
    const int N=2048; double[] anneau=new double[N]; int pos=0; double gain=.02; double[] lisse=new double[16]; Stopwatch h=Stopwatch.StartNew(); double dernier=0,verif=0,recu=0;
    try { while(Utile()){ int n; V(cap.GetNextPacketSize(out n)); while(n>0){ IntPtr p; int fl; long a,b; V(cap.GetBuffer(out p,out n,out fl,out a,out b)); if((fl&2)==0&&n>0){ byte[] buf=new byte[n*bloc]; Marshal.Copy(p,buf,0,buf.Length); for(int i=0;i<n;i++){ double s=0; for(int k=0;k<can;k++) s+=flot?BitConverter.ToSingle(buf,i*bloc+4*k):BitConverter.ToInt16(buf,i*bloc+2*k)/32768.0; anneau[pos]=s/can; pos=(pos+1)%N; } recu=h.Elapsed.TotalSeconds; } V(cap.ReleaseBuffer(n)); V(cap.GetNextPacketSize(out n)); }
        double t=h.Elapsed.TotalSeconds,dt=t-dernier; dernier=t; if(t-recu>.15) Array.Clear(anneau,0,N);
        double[] re=new double[N],im=new double[N]; for(int i=0;i<N;i++) re[i]=anneau[(pos+i)%N]*(.5-.5*Math.Cos(2*Math.PI*i/(N-1))); Fft(re,im); double[] v=new double[16]; double max=0;
        for(int b=0;b<16;b++){ double f0=45*Math.Pow(12000/45.0,b/16.0),f1=45*Math.Pow(12000/45.0,(b+1)/16.0); int i0=Math.Max(1,(int)Math.Round(f0*N/hz)),i1=Math.Max(i0+1,(int)Math.Round(f1*N/hz)); double m=0; for(int i=i0;i<i1&&i<N/2;i++) m=Math.Max(m,Math.Sqrt(re[i]*re[i]+im[i]*im[i])/N*4); v[b]=m*(1+b*.22); max=Math.Max(max,v[b]); }
        gain=max>gain?max:Math.Max(.0015,gain*Math.Exp(-dt*.12)); float[] s2=new float[16]; for(int b=0;b<16;b++){ double x=Math.Pow(Math.Min(1,v[b]/gain),.6); if(max<.0004) x=0; lisse[b]=x>lisse[b]?lisse[b]+(x-lisse[b])*Math.Min(1,dt*28):Math.Max(x,lisse[b]-dt*2.1); s2[b]=(float)lisse[b]; } bandes=s2;
        if(t-verif>2){ verif=t; IDevice d2; string id2; if(en.GetDefaultAudioEndpoint(0,1,out d2)>=0&&d2.GetId(out id2)>=0&&id2!=id) return; }
        Thread.Sleep(22); } } finally { c.Stop(); Marshal.ReleaseComObject(cap); Marshal.ReleaseComObject(c); } }
  static void Fft(double[] re,double[] im){ int n=re.Length; for(int i=1,j=0;i<n;i++){ int b=n>>1; for(;(j&b)!=0;b>>=1) j^=b; j^=b; if(i<j){ double t=re[i]; re[i]=re[j]; re[j]=t; } } for(int l=2;l<=n;l<<=1){ double a=-2*Math.PI/l,wr=Math.Cos(a),wi=Math.Sin(a); for(int i=0;i<n;i+=l){ double cr=1,ci=0; for(int k=0;k<l/2;k++){ int u=i+k,v=u+l/2; double xr=re[v]*cr-im[v]*ci,xi=re[v]*ci+im[v]*cr; re[v]=re[u]-xr; im[v]=im[u]-xi; re[u]+=xr; im[u]+=xi; double q=cr*wr-ci*wi; ci=cr*wi+ci*wr; cr=q; } } } }
}

/// <summary>Couleurs moyennes de l'ecran principal, sur une grille 16 x 5.</summary>
public static class Ecran {
  [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h); [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h,IntPtr d); [DllImport("user32.dll")] static extern int GetSystemMetrics(int i);
  [DllImport("gdi32.dll")] static extern bool StretchBlt(IntPtr d,int x,int y,int w,int h,IntPtr s,int sx,int sy,int sw,int sh,int op); [DllImport("gdi32.dll")] static extern int SetStretchBltMode(IntPtr d,int m);
  static readonly object v=new object(); static volatile Rgb[] cache=new Rgb[80]; static double quand=-1;
  static int occupe;
  /// <summary>Rend la derniere capture sans attendre ; la suivante se fait en arriere-plan.</summary>
  public static Rgb[] Lire(){ double t=Moteur.Temps; if((quand<0||t-quand>=.07)&&Interlocked.CompareExchange(ref occupe,1,0)==0){ quand=t; ThreadPool.QueueUserWorkItem(delegate{ try { Capturer(); } catch(Exception){} finally { Interlocked.Exchange(ref occupe,0); } }); } return cache; }
  static Rgb[] Capturer(){ lock(v){ const int W=64,H=20; using(Bitmap b=new Bitmap(W,H,PixelFormat.Format32bppRgb)){ using(Graphics g=Graphics.FromImage(b)){ IntPtr s=GetDC(IntPtr.Zero),d=g.GetHdc(); try { SetStretchBltMode(d,4); StretchBlt(d,0,0,W,H,s,0,0,GetSystemMetrics(0),GetSystemMetrics(1),0x00CC0020); } finally { g.ReleaseHdc(d); ReleaseDC(IntPtr.Zero,s); } }
      BitmapData q=b.LockBits(new Rectangle(0,0,W,H),ImageLockMode.ReadOnly,PixelFormat.Format32bppRgb); byte[] p=new byte[W*H*4]; Marshal.Copy(q.Scan0,p,0,p.Length); b.UnlockBits(q); Rgb[] r=new Rgb[80]; for(int y=0;y<5;y++) for(int x=0;x<16;x++){ double R=0,G=0,B=0; for(int j=0;j<4;j++) for(int i=0;i<4;i++){ int o=((y*4+j)*W+x*4+i)*4; B+=p[o]; G+=p[o+1]; R+=p[o+2]; } R/=16;G/=16;B/=16; double m=(R+G+B)/3; r[y*16+x]=new Rgb(C(m+(R-m)*1.7),C(m+(G-m)*1.7),C(m+(B-m)*1.7)); } return cache=r; } } }
  static byte C(double x){ return (byte)Math.Max(0,Math.Min(255,x)); }
}

public static class Charge { [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long i,out long k,out long u); static long i0,k0,u0; static double quand=-9,val; static readonly object v=new object();
  public static double Lire(){ lock(v){ double t=Moteur.Temps; if(t-quand<.5) return val; long i,k,u; GetSystemTimes(out i,out k,out u); long tot=(k-k0)+(u-u0); if(quand>=0&&tot>0) val=Math.Max(0,Math.Min(1,1-(i-i0)/(double)tot)); i0=i;k0=k;u0=u;quand=t; return val; } } }

/// <summary>Lancement avec la session Windows, sans fenetre.</summary>
public static class Demarrage { const string Cle=@"Software\Microsoft\Windows\CurrentVersion\Run",Accord=@"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run"; public static string Nom="KB510 RGB";
  static string Commande { get { return "\""+Assembly.GetExecutingAssembly().Location+"\" --arriere-plan"; } }
  /// <summary>Faux aussi si l'utilisateur l'a coupe dans le Gestionnaire des taches.</summary>
  public static bool Actif { get { using(RegistryKey k=Registry.CurrentUser.OpenSubKey(Cle)) if(k==null||(k.GetValue(Nom) as string)!=Commande) return false; using(RegistryKey a=Registry.CurrentUser.OpenSubKey(Accord)){ byte[] b=a==null?null:a.GetValue(Nom) as byte[]; return b==null||b.Length==0||(b[0]&1)==0; } } }
  public static void Regler(bool oui){ using(RegistryKey k=Registry.CurrentUser.CreateSubKey(Cle)){ if(oui) k.SetValue(Nom,Commande); else k.DeleteValue(Nom,false); } if(oui) using(RegistryKey a=Registry.CurrentUser.OpenSubKey(Accord,true)) if(a!=null) a.DeleteValue(Nom,false); } }

public static class Installation {
  public static string Cible { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","KB510 RGB"); } }
  public static bool Faite { get { return string.Equals(AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\'),Cible,StringComparison.OrdinalIgnoreCase); } }
  public static string Installer(string cible,bool raccourcis){ Directory.CreateDirectory(cible); string exe=Path.Combine(cible,"KB510 RGB.exe"); File.Copy(Assembly.GetExecutingAssembly().Location,exe,true); string r=Path.Combine(Etat.Dossier,"kb510.json"); if(File.Exists(r)) File.Copy(r,Path.Combine(cible,"kb510.json"),true); string tc=Path.Combine(Etat.Dossier,"touches.json"); if(File.Exists(tc)) File.Copy(tc,Path.Combine(cible,"touches.json"),true);
    if(raccourcis) foreach(Environment.SpecialFolder s in new[]{Environment.SpecialFolder.Programs,Environment.SpecialFolder.DesktopDirectory}) Raccourci(Path.Combine(Environment.GetFolderPath(s),"KB510 RGB.lnk"),exe); return exe; }
  public static void Raccourci(string lnk,string exe){ dynamic sh=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")); dynamic l=sh.CreateShortcut(lnk); l.TargetPath=exe; l.WorkingDirectory=Path.GetDirectoryName(exe); l.IconLocation=exe+",0"; l.Description="Éclairage du clavier Tecurs KB510"; l.Save(); }
}
}
