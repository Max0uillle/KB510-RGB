using System; using System.Collections.Generic; using System.Diagnostics; using System.Linq; using System.Runtime.InteropServices; using System.Threading;
namespace Kb510 {
/// <summary>Tire d'une pochette ses 2 a 5 couleurs marquantes.</summary>
public static class Palette {
  static double Sat(double r,double g,double b){ double m=Math.Max(r,Math.Max(g,b)); return m<1?0:(m-Math.Min(r,Math.Min(g,b)))/m; }
  public static Degrade De(Rgb[] p){ if(p==null) return Degrade.De("","#FFB46B"); const int K=8; List<double[]> c=new List<double[]>(); c.Add(new double[]{p[p.Length/2].R,p[p.Length/2].G,p[p.Length/2].B}); Func<Rgb,double[],double> d=(a,b)=>(a.R-b[0])*(a.R-b[0])+(a.G-b[1])*(a.G-b[1])+(a.B-b[2])*(a.B-b[2]);
    while(c.Count<K){ Rgb loin=p.OrderByDescending(x=>c.Min(y=>d(x,y))).First(); if(c.Min(y=>d(loin,y))<200) break; c.Add(new double[]{loin.R,loin.G,loin.B}); }
    int[] n=new int[c.Count]; for(int tour=0;tour<8;tour++){ double[][] s=c.Select(x=>new double[3]).ToArray(); Array.Clear(n,0,n.Length); foreach(Rgb x in p){ int m=0; double dm=1e18; for(int i=0;i<c.Count;i++){ double e=d(x,c[i]); if(e<dm){ dm=e; m=i; } } n[m]++; s[m][0]+=x.R; s[m][1]+=x.G; s[m][2]+=x.B; } for(int i=0;i<c.Count;i++) if(n[i]>0) c[i]=s[i].Select(x=>x/n[i]).ToArray(); }
    // une grande zone vive compte plus qu'une grande zone grise ; le noir ne donne pas de lumiere
    var l=Enumerable.Range(0,c.Count).Select(i=>new{V=c[i],M=c[i].Max(),S=Sat(c[i][0],c[i][1],c[i][2]),P=(double)n[i]/p.Length}).Where(x=>x.M>38&&x.P>.012).Select(x=>new{x.V,x.M,x.S,N=Math.Sqrt(x.P)*(.12+x.S)*(.35+.65*x.M/255)}).OrderByDescending(x=>x.N).ToList(); if(l.Count==0) return Degrade.De("","#FFFFFF");
    bool vif=l[0].S>.25; List<Rgb> r=new List<Rgb>(); foreach(var x in l){ if(r.Count==5||x.N<l[0].N*.16) break; if(vif&&x.S<.14&&r.Count>0) continue; double g=x.V.Average(),k=x.S>.14?1.35:1; double[] q=x.V.Select(y=>Math.Max(0,g+(y-g)*k)).ToArray(); double e=255/q.Max(),f=vif||l.Count==1?1:.45+.55*x.M/l.Max(y=>y.M); Rgb u=new Rgb((byte)Math.Min(255,q[0]*e*f),(byte)Math.Min(255,q[1]*e*f),(byte)Math.Min(255,q[2]*e*f)); if(r.All(y=>d(y,new double[]{u.R,u.G,u.B})>2600)) r.Add(u); }
    List<Rgb> o=new List<Rgb>{r[0]}; r.RemoveAt(0); while(r.Count>0){ Rgb b=o[o.Count-1]; Rgb w=r.OrderBy(x=>d(x,new double[]{b.R,b.G,b.B})).First(); r.Remove(w); o.Add(w); } return Degrade.De("",o.Select(x=>x.Hex).ToArray()); }
}

/// <summary>Surveille le volume general de Windows et le montre un instant sur les touches 1 a 0.</summary>
public static class Volume {
  [ComImport,Guid("5CDF2C82-841E-4546-9722-0CF74078229A"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IVolume { [PreserveSig] int A(IntPtr n); [PreserveSig] int B(IntPtr n); [PreserveSig] int C(out int n); [PreserveSig] int D(float v,IntPtr g); [PreserveSig] int Mettre(float v,IntPtr g); [PreserveSig] int E(out float v); [PreserveSig] int Lire(out float v); [PreserveSig] int F(int c,float v,IntPtr g); [PreserveSig] int G(int c,float v,IntPtr g); [PreserveSig] int H(int c,out float v); [PreserveSig] int I(int c,out float v); [PreserveSig] int J(int m,IntPtr g); [PreserveSig] int Muet(out int m); }
  static Degrade couleurs=Defaut(); static volatile bool apercu; public static Degrade Defaut(){ return Degrade.De("D'origine","#00FF46","#00FF46","#FFBE00","#FF3200"); }
  /// <summary>Couleurs de la jauge, de la touche 1 a la touche 0.</summary>
  public static Degrade Couleurs { set { couleurs=value.Copie(); } }
  /// <summary>Montre la jauge pleine un instant, pour choisir ses couleurs.</summary>
  public static void Apercu(){ apercu=true; }
  public static event Action<bool> Bouge; public const double Duree=1.7; static volatile bool voulu; static Thread fil; static double fin=-1,niveau; static bool muet; static readonly object v=new object(); public static volatile string Erreur=""; public static int Vus;
  public static void Regler(bool oui){ voulu=oui; if(oui) lock(v) if(fil==null){ fil=new Thread(Suivre); fil.IsBackground=true; fil.Name="volume"; fil.SetApartmentState(ApartmentState.MTA); fil.Start(); } }
  static IVolume Ouvrir(out string id){ Son.IEnum e=(Son.IEnum)new Son.Enumerateur(); Son.IDevice d; Marshal.ThrowExceptionForHR(e.GetDefaultAudioEndpoint(0,1,out d)); Marshal.ThrowExceptionForHR(d.GetId(out id)); Guid g=typeof(IVolume).GUID; object o; Marshal.ThrowExceptionForHR(d.Activate(ref g,23,IntPtr.Zero,out o)); return (IVolume)o; }
  static void Suivre(){ IVolume s=null; string id=""; double verif=-9; float av=-1; int am=0; bool montre=false; while(true){ Thread.Sleep(voulu||montre?50:400); double t=Moteur.Temps; if(montre&&(!voulu||t>=fin)){ montre=false; fin=-1; Action<bool> b=Bouge; if(b!=null) b(false); } if(!voulu){ s=null; av=-1; verif=-9; continue; }
      try { if(apercu){ apercu=false; Montrer(1,false); if(!montre){ montre=true; Action<bool> b=Bouge; if(b!=null) b(true); } }
        if(t-verif>2){ verif=t; string id2; IVolume n=Ouvrir(out id2); if(s==null||id2!=id){ s=n; id=id2; av=-1; } } if(s==null) continue; float x; int m; Marshal.ThrowExceptionForHR(s.Lire(out x)); Marshal.ThrowExceptionForHR(s.Muet(out m)); Erreur=""; if(av<0){ av=x; am=m; continue; } if(Math.Abs(x-av)<.004&&m==am) continue; av=x; am=m; Montrer(x,m!=0); if(!montre){ montre=true; Action<bool> b=Bouge; if(b!=null) b(true); } }
      catch(Exception e){ Erreur=e.Message; s=null; av=-1; } } }
  static void Montrer(double x,bool m){ niveau=x; muet=m; Vus++; fin=Moteur.Temps+Duree; }
  /// <summary>Pour les essais : decale le vrai volume et rend la valeur d'avant.</summary>
  public static float Decaler(float? vers){ string id; IVolume s=Ouvrir(out id); float x; s.Lire(out x); if(vers.HasValue) s.Mettre(vers.Value,IntPtr.Zero); return x; }
  public static bool Visible(double t){ return t<fin; }
  /// <summary>Pose la jauge sur une image : dix touches qui se remplissent, le reste s'assombrit.</summary>
  public static Rgb[] Poser(Rgb[] c,double t){ return Poser(c,niveau,muet,Math.Max(0,Math.Min(1,(fin-t)/.35))); }
  public static Rgb[] Poser(Rgb[] c,double x,bool m,double a){ Degrade g=couleurs; Rgb[] r=new Rgb[c.Length]; for(int i=0;i<r.Length;i++){ Rgb u=Natifs.Mul(c[i],.3); if(i>=1&&i<=10){ double k=Math.Max(0,Math.Min(1,Math.Round(x*100)/10-(i-1))); u=Natifs.Mul(m?new Rgb(255,0,0):g.En((i-1)/9.0),k==0?0:(m?.45:1)*(.35+.65*k)); } r[i]=Degrade.Melange(c[i],u,a); } return r; }
}
}
