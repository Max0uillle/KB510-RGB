using System; using System.Collections.Generic; using System.Runtime.InteropServices; using System.Text; using System.Threading;
namespace Kb510 {
public class ClavierException : Exception { public ClavierException(string m) : base(m) {} }
public struct Rgb { public byte R,G,B; public Rgb(byte r,byte g,byte b){R=r;G=g;B=b;}
  public string Hex { get { return "#"+R.ToString("X2")+G.ToString("X2")+B.ToString("X2"); } }
  public bool Noir { get { return R==0&&G==0&&B==0; } }
  public static Rgb Parse(string h){ int v=Convert.ToInt32(h.TrimStart('#'),16); return new Rgb((byte)(v>>16),(byte)(v>>8),(byte)v); } }

/// <summary>Une touche : nom, numero de LED, position et taille en unites de touche.</summary>
public class Touche { public string Nom; public int Led; public double X,W,H; public int Rang; }
public static class Disposition {
  public static readonly List<Touche> T=new List<Touche>();
  static double x; static int rang;
  static void K(string n,int led,double w,double h){ T.Add(new Touche{Nom=n,Led=led,X=x,W=w,H=h,Rang=rang}); x+=w; }
  static void Suite(string s,int led){ foreach(char c in s) K(c.ToString(),led++,1,1); }
  static Disposition(){
    K("Esc",19,1,1); Suite("&é\"'(-è_çà)=",20); K("⟵",103,2,1); K("Inser",116,1,1);
    x=0;rang=1; K("Tab",37,1.5,1); Suite("AZERTYUIOP^$",38); K("Entrée",85,1.5,2); K("Suppr",119,1,1);
    x=0;rang=2; K("Verr",55,1.75,1); Suite("QSDFGHJKLMù",56); K("*",110,1,1); x+=1.25; K("PgUp",118,1,1);
    x=0;rang=3; K("Maj",73,1.25,1); K("<",111,1,1); Suite("WXCVBN,;:!",74); K("Maj",84,1.75,1); K("↑",101,1,1); K("PgDn",121,1,1);
    x=0;rang=4; K("Ctrl",91,1.25,1); K("Win",92,1.25,1); K("Alt",93,1.25,1); K("",94,6.25,1); K("Alt",95,1,1); K("Fn",96,1,1); K("Ctrl",98,1,1); K("←",99,1,1); K("↓",100,1,1); K("→",102,1,1);
  }
}

/// <summary>Liaison USB : interface constructeur FF13, rapports Feature de 64 octets.</summary>
public sealed class Clavier : IDisposable {
  [StructLayout(LayoutKind.Sequential)] struct IFD { public int cb; public Guid g; public int f; public IntPtr r; }
  [StructLayout(LayoutKind.Sequential)] struct CAPS { public ushort u,up,inp,outp,feat; [MarshalAs(UnmanagedType.ByValArray,SizeConst=17)] public ushort[] res; [MarshalAs(UnmanagedType.ByValArray,SizeConst=10)] public ushort[] n; }
  [DllImport("hid.dll")] static extern void HidD_GetHidGuid(out Guid g);
  [DllImport("hid.dll")] static extern bool HidD_GetPreparsedData(IntPtr h,out IntPtr p);
  [DllImport("hid.dll")] static extern bool HidD_FreePreparsedData(IntPtr p);
  [DllImport("hid.dll")] static extern int HidP_GetCaps(IntPtr p,out CAPS c);
  [DllImport("hid.dll",CharSet=CharSet.Unicode)] static extern bool HidD_GetProductString(IntPtr h,StringBuilder s,int n);
  [DllImport("hid.dll",SetLastError=true)] static extern bool HidD_SetFeature(IntPtr h,byte[] b,int n);
  [DllImport("hid.dll",SetLastError=true)] static extern bool HidD_GetFeature(IntPtr h,byte[] b,int n);
  [DllImport("setupapi.dll",CharSet=CharSet.Unicode)] static extern IntPtr SetupDiGetClassDevs(ref Guid g,string e,IntPtr w,int f);
  [DllImport("setupapi.dll")] static extern bool SetupDiEnumDeviceInterfaces(IntPtr s,IntPtr d,ref Guid g,int i,ref IFD o);
  [DllImport("setupapi.dll",CharSet=CharSet.Unicode)] static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr s,ref IFD d,IntPtr o,int n,out int need,IntPtr z);
  [DllImport("setupapi.dll")] static extern bool SetupDiDestroyDeviceInfoList(IntPtr s);
  [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern IntPtr CreateFile(string p,uint a,int sh,IntPtr s,int c,int f,IntPtr t);
  [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
  static readonly IntPtr Nul=new IntPtr(-1); IntPtr h;

  public static string Trouver(){
    Guid g; HidD_GetHidGuid(out g); IntPtr s=SetupDiGetClassDevs(ref g,null,IntPtr.Zero,0x12);
    try { for(int i=0;;i++){
      IFD d=new IFD(); d.cb=Marshal.SizeOf(typeof(IFD)); if(!SetupDiEnumDeviceInterfaces(s,IntPtr.Zero,ref g,i,ref d)) return null;
      int n,z; SetupDiGetDeviceInterfaceDetail(s,ref d,IntPtr.Zero,0,out n,IntPtr.Zero); if(n<=0) continue;
      IntPtr b=Marshal.AllocHGlobal(n); string p=null;
      try { Marshal.WriteInt32(b,IntPtr.Size==8?8:6); if(SetupDiGetDeviceInterfaceDetail(s,ref d,b,n,out z,IntPtr.Zero)) p=Marshal.PtrToStringUni(new IntPtr(b.ToInt64()+4)); } finally { Marshal.FreeHGlobal(b); }
      if(p!=null && p.ToLowerInvariant().Contains("vid_05ac&pid_0250&mi_02") && EstKb510(p)) return p;
    } } finally { SetupDiDestroyDeviceInfoList(s); }
  }
  static bool EstKb510(string p){
    IntPtr f=CreateFile(p,0,3,IntPtr.Zero,3,0,IntPtr.Zero); if(f==Nul) return false;
    try { StringBuilder n=new StringBuilder(127); HidD_GetProductString(f,n,254); if(n.ToString()!="KB510-Keyboard") return false;
      IntPtr pp; CAPS c; if(!HidD_GetPreparsedData(f,out pp)) return false; HidP_GetCaps(pp,out c); HidD_FreePreparsedData(pp); return c.up==0xFF13 && c.feat==65; } finally { CloseHandle(f); }
  }
  public Clavier(){
    string p=Trouver(); if(p==null) throw new ClavierException("Clavier introuvable : branche-le avec le câble USB");
    h=CreateFile(p,0xC0000000,3,IntPtr.Zero,3,0,IntPtr.Zero); if(h==Nul) throw new ClavierException("Accès au clavier refusé");
  }
  public void Dispose(){ if(h!=Nul){ CloseHandle(h); h=Nul; } }
  void Envoi(params byte[] d){ byte[] b=new byte[65]; Array.Copy(d,0,b,1,Math.Min(64,d.Length)); Thread.Sleep(35); if(!HidD_SetFeature(h,b,65)) throw new ClavierException("Le clavier a refusé l'envoi"); }
  byte[] Lire(int ms){ byte[] b=new byte[65]; Thread.Sleep(ms); if(!HidD_GetFeature(h,b,65)) throw new ClavierException("Le clavier ne répond plus"); byte[] r=new byte[64]; Array.Copy(b,1,r,0,64); return r; }
  void Cmd(byte c,byte n){ for(int i=0;i<8;i++){ Envoi(4,c,0,0,0,0,0,0,n); byte[] r=Lire(35); if(r[0]==4&&r[1]==c&&r[3]==1) return; Thread.Sleep(60); } throw new ClavierException("Le clavier ne confirme pas la commande "+c.ToString("X2")); }
  void Bloc(byte mode,Rgb c,bool arc,int lum,int vit,int sens){
    Cmd(0x18,0); Cmd(0x13,1); Envoi(mode,c.R,c.G,c.B,0,0,0,0,(byte)(arc?1:0),(byte)lum,(byte)vit,(byte)sens,0,0,0xAA,0x55); Cmd(2,0); Envoi(4,0xF0); }
  public void Effet(int mode,Rgb c,bool arc,int lum,int vit,bool inverse){
    if(mode<0||mode>19||lum<0||lum>5||vit<0||vit>5) throw new ArgumentOutOfRangeException();
    if(mode==0){ mode=1; c=new Rgb(); arc=false; }
    Bloc((byte)mode,c,arc,lum,vit,inverse?1:0); }
  public void Dessin(Rgb[] parTouche,int lum){
    byte[] t=new byte[576]; for(int i=0;i<144;i++) t[4*i]=(byte)i;
    for(int k=0;k<Disposition.T.Count;k++){ int o=4*Disposition.T[k].Led; t[o+1]=parTouche[k].R; t[o+2]=parTouche[k].G; t[o+3]=parTouche[k].B; }
    t[574]=0xAA; t[575]=0x55; Cmd(0x18,0); Cmd(0x23,9);
    for(int i=0;i<576;i+=64){ byte[] p=new byte[64]; Array.Copy(t,i,p,0,64); Envoi(p); }
    Cmd(2,0); Envoi(4,0xF0); Bloc(0x80,new Rgb(),false,lum,3,0); }
  [DllImport("winmm.dll")] static extern int timeBeginPeriod(int ms);
  [DllImport("winmm.dll")] static extern int timeEndPeriod(int ms);
  void Brut(byte[] d){ byte[] b=new byte[65]; Array.Copy(d,0,b,1,d.Length); if(!HidD_SetFeature(h,b,65)) throw new ClavierException("Le clavier a refusé l'envoi"); }
  void CmdRapide(byte c,byte n){ for(int i=0;i<10;i++){ Brut(new byte[]{4,c,0,0,0,0,0,0,n}); Thread.Sleep(8+i); byte[] r=Lire(0); if(r[0]==4&&r[1]==c&&r[3]==1) return; Thread.Sleep(4); } throw new ClavierException("Le clavier ne suit plus l'animation"); }
  /// <summary>Affiche des images en temps reel (rien n'est enregistre dans le clavier) tant que continuer() est vrai.</summary>
  public void Direct(Func<Rgb[]> image,Func<bool> continuer,Action affichee){
    timeBeginPeriod(1);
    try { while(continuer()){ Rgb[] c=image(); byte[] t=new byte[512]; for(int i=0;i<128;i++) t[4*i]=(byte)i;
      for(int k=0;k<c.Length;k++){ Poser(t,Disposition.T[k].Led,c[k]); if(k==0) Poser(t,1,c[k]); if(Disposition.T[k].Led==85) Poser(t,67,c[k]); }
      CmdRapide(0x20,8); for(int p=0;p<8;p++){ byte[] b=new byte[64]; Array.Copy(t,64*p,b,0,64); Brut(b); Thread.Sleep(2); }
      CmdRapide(2,0); affichee(); } Envoi(4,0xF0); } finally { timeEndPeriod(1); } }
  static void Poser(byte[] t,int led,Rgb c){ t[4*led+1]=c.R; t[4*led+2]=c.G; t[4*led+3]=c.B; }
  /// <summary>Couleurs reellement affichees, dans l'ordre des touches.</summary>
  public Rgb[] Relire(){
    Cmd(0xF5,9); byte[] d=new byte[576]; for(int i=0;i<9;i++) Array.Copy(Lire(5),0,d,64*i,64); Cmd(2,0); Envoi(4,0xF0);
    for(int i=2;i<128;i++) if(d[4*i]!=i) throw new ClavierException("Relecture incohérente");
    Rgb[] r=new Rgb[Disposition.T.Count]; for(int k=0;k<r.Length;k++){ int o=4*Disposition.T[k].Led; r[k]=new Rgb(d[o+1],d[o+2],d[o+3]); } return r; }
}

/// <summary>Ce que le clavier doit montrer : soit un reglage fixe (memorise), soit une animation calculee par l'app.</summary>
/// Fige : ce que montre un reglage fixe sans mouvement, pour y revenir sans le reecrire en memoire. Une image sans Repli est passagere.
public class Consigne { public Action<Clavier> Fixe; public Func<Rgb[]> Image; public Rgb[] Repli,Fige; }

/// <summary>Entretient l'affichage du clavier : applique la derniere consigne, la remet apres un debranchement ou une veille.</summary>
public sealed class Liaison {
  readonly object verrou=new object(); readonly AutoResetEvent reveil=new AutoResetEvent(false);
  Consigne voulue,appliquee,memoire; Action<Clavier> ponctuel; bool enDirect,present,su; volatile bool refaire;
  public event Action<bool,string> Etat; public int Images;
  public Liaison(){ Thread t=new Thread(Boucle); t.IsBackground=true; t.Name="clavier"; t.Start(); }
  public void Demander(Consigne c){ lock(verrou) voulue=c; reveil.Set(); }
  /// <summary>Travail unique, sans changer la consigne (relecture, essais).</summary>
  public void Executer(Action<Clavier> a){ lock(verrou) ponctuel=a; reveil.Set(); }
  public void Reappliquer(){ lock(verrou) appliquee=null; refaire=true; reveil.Set(); }
  public bool AJour { get { lock(verrou) return ponctuel==null&&appliquee==voulue; } }
  public bool EnDirect { get { return enDirect; } }
  void Dire(bool ok,string m){ if(su&&present==ok&&ok) return; su=true; present=ok; Action<bool,string> e=Etat; if(e!=null) e(ok,m); }
  public void Annoncer(){ Action<bool,string> e=Etat; if(e!=null&&su) e(present,present?"KB510 connecté":"KB510 non connecté"); }
  void Boucle(){
    while(true){
      if(refaire){ refaire=false; enDirect=false; memoire=null; lock(verrou) appliquee=null; }
      Consigne c; Action<Clavier> p; lock(verrou){ c=voulue; p=ponctuel; }
      if(p==null&&(c==null||(c==appliquee&&c.Image==null))){
        bool la=Clavier.Trouver()!=null; if(!la){ memoire=null; lock(verrou) appliquee=null; } Dire(la,la?"KB510 connecté":"KB510 non connecté");
        if(la&&c!=null) lock(verrou) if(appliquee==null) continue;
        reveil.WaitOne(4000); continue; }
      try { using(Clavier k=new Clavier()){
          if(p!=null){ lock(verrou) if(ponctuel==p) ponctuel=null; p(k); }
          if(c!=null&&c.Image==null&&c!=appliquee){ enDirect=false; if(c==memoire&&c.Fige!=null){ bool une=true; k.Direct(delegate{ return c.Fige; },delegate{ bool u=une; une=false; return u; },delegate{}); } else { memoire=null; c.Fixe(k); memoire=c; } lock(verrou) appliquee=c; }
          if(c!=null&&c.Image!=null){
            if(c.Repli!=null&&!enDirect){ memoire=null; k.Dessin(c.Repli,5); enDirect=true; }
            Consigne en=c; k.Direct(delegate{ lock(verrou) en=voulue; return (en.Image??c.Image)(); },delegate{ lock(verrou) return !refaire&&ponctuel==null&&voulue!=null&&voulue.Image!=null&&(voulue.Repli==null||enDirect); },delegate{ Images++; lock(verrou) if(en.Image!=null) appliquee=en; Dire(true,"KB510 connecté"); }); }
        } Dire(true,"KB510 connecté"); }
      catch(Exception e){ enDirect=false; memoire=null; lock(verrou) appliquee=null; Dire(false,e is ClavierException?(Clavier.Trouver()==null?"KB510 non connecté":e.Message):"Erreur : "+e.Message); reveil.WaitOne(2500); }
    } }
}
}
