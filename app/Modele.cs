using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Web.Script.Serialization;
namespace Kb510 {
public class Arret { public double p; public string c; public Arret(){} public Arret(double pos,string col){p=pos;c=col;} }

/// <summary>Degrade de 1 a 10 couleurs. Le melange se fait en lumiere (et non en valeurs d'ecran) pour eviter les milieux ternes.</summary>
public class Degrade {
  public const int Max=10; public string nom=""; public bool net; public List<Arret> arrets=new List<Arret>();
  [ScriptIgnore] Rgb[] cc; [ScriptIgnore] double[] pp;
  public static Degrade De(string nom,params string[] c){ Degrade d=new Degrade{nom=nom}; for(int i=0;i<c.Length;i++) d.arrets.Add(new Arret(c.Length==1?.5:(double)i/(c.Length-1),c[i])); return d; }
  public Degrade Copie(){ return new Degrade{nom=nom,net=net,arrets=arrets.Select(a=>new Arret(a.p,a.c)).ToList()}; }
  public void Change(){ cc=null; }
  void Preparer(){ if(cc!=null) return; List<Arret> l=arrets.OrderBy(a=>a.p).ToList(); pp=l.Select(a=>a.p).ToArray(); cc=l.Select(a=>Rgb.Parse(a.c)).ToArray(); }
  public int Nombre { get { return arrets.Count; } }
  public Rgb Couleur(int i){ Preparer(); return cc[((i%cc.Length)+cc.Length)%cc.Length]; }
  public static Rgb Melange(Rgb a,Rgb b,double t){ return new Rgb(M(a.R,b.R,t),M(a.G,b.G,t),M(a.B,b.B,t)); }
  static byte M(byte a,byte b,double t){ return (byte)Math.Round(Math.Sqrt(a*a*(1-t)+b*(double)b*t)); }
  /// <summary>Couleur a la position x (0..1).</summary>
  public Rgb En(double x){ Preparer(); int n=cc.Length; if(n==1) return cc[0];
    if(net){ int k=0; while(k<n-1&&x>(pp[k]+pp[k+1])/2) k++; return cc[k]; }
    if(x<=pp[0]) return cc[0]; for(int i=1;i<n;i++) if(x<=pp[i]){ double e=pp[i]-pp[i-1]; return e<1e-6?cc[i]:Melange(cc[i-1],cc[i],(x-pp[i-1])/e); } return cc[n-1]; }
  /// <summary>Lecture en boucle : la derniere couleur rejoint la premiere.</summary>
  public Rgb Boucle(double x){ Preparer(); int n=cc.Length; if(n==1) return cc[0]; x-=Math.Floor(x); double s=1-1.0/n,y=x/s; if(net){ int m=0; double dm=9; for(int i=0;i<n;i++){ double e=Math.Abs(x-pp[i]*s); e=Math.Min(e,1-e); if(e<dm){ dm=e; m=i; } } return cc[m]; } if(y<=pp[n-1]&&y>=pp[0]) return En(y);
    double vide=1-(pp[n-1]-pp[0])*s,d=(x-pp[n-1]*s+1)%1; return Melange(cc[n-1],cc[0],Math.Max(0,Math.Min(1,d/vide))); }
  public bool Valide(){ if(arrets==null||arrets.Count<1||arrets.Count>Max) return false; try { foreach(Arret a in arrets){ Rgb.Parse(a.c); if(!(a.p>=0&&a.p<=1)) return false; } return true; } catch(Exception){ return false; } }
  public void Nombrer(int n,int choisi){ Degrade avant=Copie(); if(n==1){ string c=arrets[Math.Max(0,Math.Min(choisi,arrets.Count-1))].c; arrets.Clear(); arrets.Add(new Arret(.5,c)); }
    else { arrets.Clear(); for(int i=0;i<n;i++){ double p=(double)i/(n-1); arrets.Add(new Arret(p,avant.En(p).Hex)); } } Change(); }
  public static readonly Degrade[] Modeles={
    De("Spectre","#FF0000","#FFB000","#40FF00","#00FFD0","#0060FF","#C000FF"),De("Braise","#3A0000","#C81400","#FF5A00","#FFC040"),De("Crépuscule","#FF7A1A","#FF2E63","#6A1BFF"),
    De("Océan","#00204A","#0068FF","#00E0D0"),De("Boréale","#00FF9D","#00B3FF","#7A3CFF"),De("Forêt","#0B3D0B","#2FBF3A","#D6FF4A"),De("Glace","#0A3CFF","#66D9FF","#FFFFFF"),
    De("Cerise","#5A0018","#FF1744","#FF9EB5"),De("Néon","#FF00A8","#00E5FF"),De("Or","#7A3A00","#FFB300","#FFF0B0"),De("Menthe","#00FF87","#D8FFF0"),De("Corail","#FF4D2E","#FFB38A"),
    De("Arcade","#FF2A6D","#FFD319","#05D9E8","#3A1CFF"),De("Bonbon","#FF7AD9","#B49CFF","#7AE0FF","#A8FFC4","#FFF3A0"),De("Tricolore","#0030FF","#FFFFFF","#FF0020"),De("Acide","#C6FF00","#00FF3C"),De("Blanc chaud","#FFB46B"),De("Blanc","#FFFFFF"),De("Chaleur","#0018FF","#00C8FF","#30FF30","#FFD000","#FF1800") };
  static Degrade(){ Modeles[14].net=true; }
}

/// <summary>Reglages propres a un mode.</summary>
public class ReglageMode { public Degrade degrade; public int vitesse=50,angle,taille=1; public string forme="lineaire"; public bool inverse,arc,lueur=true;
  public ReglageMode Copie(){ ReglageMode r=(ReglageMode)MemberwiseClone(); r.degrade=degrade.Copie(); return r; } }

public class Etat {
  public int version=4; public bool allume=true,dessinActif,fond=true,correction=true,jour,dejaReduit,demarrageRegle,frappe=true,volume=true,compter=true,chaleurVue; public Dictionary<string,int> records=new Dictionary<string,int>(); public Degrade degradeVolume=Volume.Defaut(); public string mode="vague",couleur="#FF2A00",remplissage="couleur"; public int luminosite=100;
  public Dictionary<string,ReglageMode> modes=new Dictionary<string,ReglageMode>(); public string[] dessin; public List<string> favoris=new List<string>(); public List<Degrade> mesDegrades=new List<Degrade>();
  public static string Dossier=AppDomain.CurrentDomain.BaseDirectory; static string F { get { return Path.Combine(Dossier,"kb510.json"); } }
  public ReglageMode Reglage(string id){ ReglageMode r; if(!modes.TryGetValue(id,out r)){ r=Mode.Par(id).Defaut(); modes[id]=r; } return r; }
  static string[] Noir(){ return Enumerable.Repeat("#000000",Disposition.T.Count).ToArray(); }
  static bool Coul(string s){ try { Rgb.Parse(s); return s.Length==7; } catch(Exception){ return false; } }
  public static Etat Charger(){ Etat e=null; try { e=new JavaScriptSerializer().Deserialize<Etat>(File.ReadAllText(F)); } catch(Exception){}
    if(e==null) e=new Etat();
    if(e.dessin==null||e.dessin.Length!=Disposition.T.Count||!e.dessin.All(Coul)) e.dessin=Noir(); if(!Coul(e.couleur)) e.couleur="#FF2A00"; if(!Mode.Existe(e.mode)) e.mode="vague";
    if(e.modes==null) e.modes=new Dictionary<string,ReglageMode>(); foreach(string k in e.modes.Keys.ToArray()) if(e.modes[k]==null||e.modes[k].degrade==null||!e.modes[k].degrade.Valide()) e.modes.Remove(k);
    e.favoris=(e.favoris??new List<string>()).Where(Coul).ToList(); e.mesDegrades=(e.mesDegrades??new List<Degrade>()).Where(d=>d!=null&&d.Valide()).ToList(); e.luminosite=Math.Max(0,Math.Min(100,e.luminosite)); if(e.degradeVolume==null||!e.degradeVolume.Valide()) e.degradeVolume=Volume.Defaut(); if(e.records==null) e.records=new Dictionary<string,int>(); return e; }
  public void Sauver(){ string t=F+".tmp"; File.WriteAllText(t,new JavaScriptSerializer().Serialize(this)); if(File.Exists(F)) File.Replace(t,F,null); else File.Move(t,F); }
}

/// <summary>Traduit l'etat en consigne pour le clavier. Vit sans fenetre, pour le demarrage de Windows.</summary>
public class Moteur {
  public readonly Etat E=Etat.Charger(); public readonly Liaison Usb=new Liaison(); static readonly System.Diagnostics.Stopwatch h=System.Diagnostics.Stopwatch.StartNew(); Joueur joueur; string joue;
  public Moteur(){ Jeu.Records=E.records; Volume.Bouge+=Jauger; }
  public static double Temps { get { return h.Elapsed.TotalSeconds; } }
  public Mode ModeActuel { get { return Mode.Par(E.mode); } }
  public double Force { get { return E.luminosite/100.0; } }
  /// <summary>Les LED sont lineaires, pas les ecrans : sans correction un vert citron sort jaune.</summary>
  public static Rgb VersLed(Rgb c,double k,bool corrige){ return new Rgb(L(c.R,k,corrige),L(c.G,k,corrige),L(c.B,k,corrige)); }
  static byte L(byte v,double k,bool c){ double x=v/255.0*k; return (byte)Math.Round(255*(c?Math.Pow(x,2.2):x)); }
  public bool Anime { get { Mode m=ModeActuel; return E.allume&&E.luminosite>0&&!E.dessinActif&&!m.Natif&&!m.Statique; } }
  Rgb[] Leds(Rgb[] c,double k,bool corr){ Rgb[] r=new Rgb[c.Length]; for(int i=0;i<r.Length;i++) r[i]=VersLed(c[i],k,corr); return r; }
  public Rgb[] Dessin(){ return E.dessin.Select(Rgb.Parse).ToArray(); }
  /// <summary>L'app ne recoit les touches que si un effet ou la carte de chaleur en a besoin, et si l'option est active.</summary>
  public bool BesoinTouches { get { bool chaud=E.mode=="chaleur"&&!E.dessinActif; return E.frappe&&((E.allume&&!E.dessinActif&&ModeActuel.Detecte)||chaud||(E.compter&&E.chaleurVue)); } }
  void Veilles(){ if(E.mode=="chaleur") E.chaleurVue=true; Frappe.Regler(BesoinTouches,E.frappe&&E.chaleurVue&&(E.compter||E.mode=="chaleur"&&!E.dessinActif)); Volume.Couleurs=E.degradeVolume; Volume.Regler(E.volume); }
  // --- jauge de volume : une image passagere par-dessus un reglage fixe, melangee aux effets animes
  readonly object verrou=new object(); Consigne posee; Func<double,Rgb[]> dessous; public volatile bool Jauge;
  void Poser(Consigne c,Func<double,Rgb[]> d){ posee=c; dessous=d; Jauge=false; Usb.Demander(c); }
  void Jauger(bool debut){ lock(verrou){ if(debut){ if(Jauge||posee==null||dessous==null) return; Func<double,Rgb[]> d=dessous; double k=Force; bool corr=E.correction; Jauge=true; Usb.Demander(new Consigne{Image=delegate{ double t=Temps; Rgb[] v=Volume.Poser(d(t),t); Vu=v; return Leds(v,k,corr); }}); } else if(Jauge){ Jauge=false; Usb.Demander(posee); } } }
  public void Appliquer(){ Veilles(); lock(verrou) Clavier_(); }
  void Clavier_(){ if(!Anime){ dernier=null; Vu=null; joue=null; } double k=Force; bool corr=E.correction;
    if(!E.allume||E.luminosite==0){ Poser(new Consigne{Fixe=c=>c.Effet(0,new Rgb(),false,0,0,false)},null); return; }
    if(E.dessinActif){ Rgb[] e=Dessin(),d=Leds(e,k,corr); Poser(new Consigne{Fixe=c=>c.Dessin(d,5),Fige=d},t=>e); return; }
    Mode m=ModeActuel; ReglageMode r=E.Reglage(m.Cle).Copie();
    if(m.Natif){ Rgb u=VersLed(Rgb.Parse(E.couleur),k,corr); int v=(int)Math.Round(r.vitesse/20.0),n=m.Numero; bool arc=r.arc&&m.Arc,multi=arc||!m.Couleur; int lum=multi?Math.Max(1,(int)Math.Round(k*5)):5; bool inv=r.inverse&&m.Inverse; Joueur nj=new Joueur(m,false); string ec=E.couleur; Poser(new Consigne{Fixe=c=>c.Effet(n,u,arc,lum,v,inv),Fige=n==1&&!arc?Enumerable.Repeat(u,Disposition.T.Count).ToArray():null},t=>nj.Image(r,t,ec)); return; }
    if(m.Statique){ Rgb[] e=new Joueur(m,false).Image(r,0),f=Leds(e,k,corr); Poser(new Consigne{Fixe=c=>c.Dessin(f,5),Fige=f},t=>e); return; }
    bool neuf=joueur==null||joue!=m.Id; if(neuf){ joueur=new Joueur(m,false); joue=m.Id; } Joueur j=joueur; double debut=Temps; Rgb[] avant=neuf?dernier:null;
    Poser(new Consigne{ Repli=Leds(Joueur.Repos(m,r),k,corr), Image=delegate{ double t=Temps; Rgb[] v=j.Image(r,t); if(Volume.Visible(t)) v=Volume.Poser(v,t); Vu=v; Rgb[] f=Leds(v,k,corr); double a=(t-debut)/.35; if(avant!=null&&a<1) for(int i=0;i<f.Length;i++) f[i]=Degrade.Melange(avant[i],f[i],a); dernier=f; return f; } },null); }
  volatile Rgb[] dernier; /// <summary>Derniere image envoyee, en couleurs d'ecran.</summary>
  public volatile Rgb[] Vu;
  /// <summary>Laisse sur le clavier une version fixe avant de quitter une animation.</summary>
  public void Terminer(){ Volume.Regler(false); Frappe.Sauver(); Mode m=ModeActuel; if(!E.allume||E.dessinActif||m.Natif||m.Statique) return; Rgb[] f=Leds(Joueur.Repos(m,E.Reglage(m.Cle)),Force,E.correction); Usb.Demander(new Consigne{Fixe=c=>c.Dessin(f,5)}); System.Diagnostics.Stopwatch w=System.Diagnostics.Stopwatch.StartNew(); while(!Usb.AJour&&w.ElapsedMilliseconds<3000) System.Threading.Thread.Sleep(20); }
}
}
