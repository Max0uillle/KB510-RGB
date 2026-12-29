using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Runtime.InteropServices; using System.Threading; using System.Web.Script.Serialization; using Forms=System.Windows.Forms;
namespace Kb510 {
/// <summary>Signale quelles touches viennent d'etre pressees, pour les effets de frappe et la carte de chaleur.
/// Rien n'est bloque ni modifie. Aucun texte ni ordre de frappe n'est garde : les dernieres touches sont oubliees apres 3 secondes, et seul un compteur par touche et par jour est enregistre.</summary>
public static class Frappe {
  public struct Coup { public int K; public long N; public double T; }
  [StructLayout(LayoutKind.Sequential)] struct RID { public ushort Page,Usage; public int Flags; public IntPtr H; }
  [DllImport("user32.dll",SetLastError=true)] static extern bool RegisterRawInputDevices(RID[] d,int n,int cb);
  [DllImport("user32.dll")] static extern int GetRawInputData(IntPtr h,int c,byte[] b,ref int n,int entete);
  [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h,int m,IntPtr w,IntPtr l);
  static readonly object v=new object(); static readonly Dictionary<int,int> codes=Codes(); static readonly List<Coup> coups=new List<Coup>(); static readonly double[] vu=new double[256]; static long numero; static Oreille oreille; static bool voulu; static volatile bool compter;
  static int[] compte=new int[Disposition.T.Count]; static string jour=""; static bool sale,charge; public static volatile string Erreur=""; public static int Recus;
  /// <summary>Position physique (code materiel, +256 si etendu) vers numero de touche : ne depend pas de la langue du clavier.</summary>
  static Dictionary<int,int> Codes(){ Dictionary<int,int> d=new Dictionary<int,int>(); int k=0; Action<int> a=c=>d[c]=k++; Action<int,int> s=(de,n)=>{ for(int i=0;i<n;i++) a(de+i); };
    a(1); s(2,12); a(0x0E); a(0x152); s(0x0F,14); a(0x153); a(0x3A); s(0x1E,11); a(0x2B); a(0x149); a(0x2A); a(0x56); s(0x2C,10); a(0x36); a(0x148); a(0x151); a(0x1D); a(0x15B); a(0x38); a(0x39); a(0x138); k++; a(0x11D); a(0x14B); a(0x150); a(0x14D); return d; }
  public static int Touche(int code){ int k; return codes.TryGetValue(code,out k)?k:-1; }
  public static bool Active { get { lock(v) return oreille!=null; } }
  /// <summary>Lance ou arrete l'ecoute ; en dehors, l'app ne recoit aucune touche.</summary>
  public static void Regler(bool ecouter,bool compte_){ compter=compte_; if(compte_) Charger(); lock(v){ if(ecouter==voulu) return; voulu=ecouter; if(ecouter){ Thread t=new Thread(Ecouter); t.IsBackground=true; t.Name="touches"; t.SetApartmentState(ApartmentState.STA); t.Start(); } else { coups.Clear(); if(oreille!=null) PostMessage(oreille.Handle,0x8001,IntPtr.Zero,IntPtr.Zero); } } }
  static void Ecouter(){ Oreille o; lock(v){ if(!voulu||oreille!=null) return; o=oreille=new Oreille(); } using(Forms.Timer t=new Forms.Timer{Interval=60000}){ t.Tick+=delegate{ Sauver(); }; t.Start(); Forms.Application.Run(); } Sauver(); }
  class Oreille : Forms.NativeWindow {
    public Oreille(){ CreateHandle(new Forms.CreateParams{Parent=new IntPtr(-3)}); Erreur=RegisterRawInputDevices(new[]{new RID{Page=1,Usage=6,Flags=0x100,H=Handle}},1,Marshal.SizeOf(typeof(RID)))?"":"Windows refuse la détection des touches ("+Marshal.GetLastWin32Error()+")"; }
    protected override void WndProc(ref Forms.Message m){
      if(m.Msg==0xFF){ byte[] b=new byte[64]; int n=b.Length; if(GetRawInputData(m.LParam,0x10000003,b,ref n,24)>=40&&BitConverter.ToInt32(b,0)==1){ int c=BitConverter.ToUInt16(b,24),f=BitConverter.ToUInt16(b,26); Recevoir(c|((f&2)!=0?256:0),(f&1)!=0); } }
      else if(m.Msg==0x8001){ bool relancer; lock(v){ RegisterRawInputDevices(new[]{new RID{Page=1,Usage=6,Flags=1}},1,Marshal.SizeOf(typeof(RID))); oreille=null; relancer=voulu; } DestroyHandle(); Forms.Application.ExitThread(); if(relancer){ Thread t=new Thread(Ecouter); t.IsBackground=true; t.Name="touches"; t.SetApartmentState(ApartmentState.STA); t.Start(); } return; }
      base.WndProc(ref m); } }
  /// <summary>Une touche bouge. La repetition automatique d'une touche maintenue ne compte pas.</summary>
  public static void Recevoir(int code,bool relachee){ int k=Touche(code); Recus++; if(k<0) return; double t=Moteur.Temps; lock(v){ if(relachee){ vu[k]=0; return; } bool rep=vu[k]>0&&t-vu[k]<1.2; vu[k]=t; if(rep) return; coups.RemoveAll(c=>t-c.T>3); coups.Add(new Coup{K=k,N=++numero,T=t}); if(compter){ Aujourdhui(); compte[k]++; sale=true; } } }
  public static long Numero { get { lock(v) return numero; } }
  /// <summary>Touches pressees depuis la derniere lecture.</summary>
  public static List<int> Depuis(ref long n){ lock(v){ long d=n; n=numero; if(d==numero) return Rien; return coups.Where(c=>c.N>d).Select(c=>c.K).ToList(); } }
  static readonly List<int> Rien=new List<int>();
  // --- compteurs du jour
  class Jour { public string jour=""; public int[] touches; }
  static string F { get { return Path.Combine(Etat.Dossier,"touches.json"); } }
  static void Aujourdhui(){ string j=DateTime.Now.ToString("yyyy-MM-dd"); if(jour!=j){ jour=j; compte=new int[compte.Length]; sale=true; } }
  static void Charger(){ lock(v){ if(charge) return; charge=true; try { Jour q=new JavaScriptSerializer().Deserialize<Jour>(File.ReadAllText(F)); if(q!=null&&q.touches!=null&&q.touches.Length==compte.Length&&q.touches.All(x=>x>=0)){ compte=q.touches; jour=q.jour; } } catch(Exception){} Aujourdhui(); } }
  public static int[] Compte(){ Charger(); lock(v){ Aujourdhui(); return (int[])compte.Clone(); } }
  public static void Effacer(){ lock(v){ charge=true; compte=new int[compte.Length]; sale=true; } Sauver(); }
  public static void Sauver(){ lock(v){ if(!sale) return; try { string t=F+".tmp"; File.WriteAllText(t,new JavaScriptSerializer().Serialize(new Jour{jour=jour,touches=compte})); if(File.Exists(F)) File.Replace(t,F,null); else File.Move(t,F); sale=false; } catch(Exception){} } }
}

/// <summary>Donne a un effet les touches pressees depuis l'image precedente ; en apercu, une frappe inventee.</summary>
public class Doigts { readonly bool demo; long vu; double attente=.15; int k; static readonly int[] suite={31,18,34,24,62,45,20,38,62,48,17,41,24,62,33,50,22,35};
  public Doigts(bool d){ demo=d; vu=Frappe.Numero; }
  public List<int> Lire(double dt){ if(!demo) return Frappe.Depuis(ref vu); List<int> l=new List<int>(); attente-=dt; if(attente<=0){ attente=.42; l.Add(suite[k++%suite.Length]); } return l; } }
}
