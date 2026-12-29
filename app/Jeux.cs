using System; using System.Collections.Generic; using System.Linq; using System.Windows.Input;
namespace Kb510 {
/// <summary>Base des jeux : une partie se joue seule en attendant un joueur, peut etre mise en pause, et garde un record.</summary>
public abstract class Jeu {
  public enum Phase { Auto,Joue,Pause,Perdu }
  protected static readonly Rgb Blanc=new Rgb(255,255,255); protected readonly Random Z=new Random(Guid.NewGuid().GetHashCode()); protected Phase phase; protected double depuis,h; double avant=-1; public string Id="",Regle=""; public int Score,Dernier=-1;
  public Phase Etat { get { lock(this) return phase; } } protected bool Seul { get { return phase==Phase.Auto; } }
  public static readonly Dictionary<string,Jeu> Tous=new Dictionary<string,Jeu>(); public static Dictionary<string,int> Records=new Dictionary<string,int>(); public static bool RecordNeuf;
  static void Aj(string id,Jeu j,string regle){ j.Id=id; j.Regle=regle; Tous[id]=j; }
  static Jeu(){ Aj("snake",new Snake(),"Flèches ou ZQSD pour tourner. Les bords se traversent.");
    Aj("reflexes",new Reflexes(),"Tape la touche allumée avant qu'elle change de couleur et s'éteigne. Trois erreurs et c'est fini : tes vies sont sur les flèches."); Aj("memoire",new Memoire(),"Le clavier est coupé en 4 zones de couleur. Regarde l'ordre, puis refais-le en tapant une touche dans chaque zone."); Aj("duel",new Duel(),"À deux : l'un tape sur la moitié gauche, l'autre sur la droite, le plus vite possible. Le premier qui remplit tout gagne."); }
  public static Jeu Par(string id){ Jeu j; return id!=null&&Tous.TryGetValue(id,out j)?j:null; }
  public static int RecordDe(string id){ int r; return Records.TryGetValue(id,out r)?r:0; }
  protected void Noter(int s){ Dernier=s; if(Id!=""&&s>RecordDe(Id)){ Records[Id]=s; RecordNeuf=true; } }
  protected abstract void Neuf(); protected abstract void Pas(double dt,double allure); protected abstract void Dessiner(Degrade g,Rgb[] o); protected virtual bool Jouer(Key k,int touche){ return false; } protected virtual double Attente { get { return 5.6; } }
  protected void Lancer(Phase p){ phase=p; depuis=0; Score=0; Neuf(); }
  protected void Perdre(){ if(Seul){ Lancer(Phase.Auto); return; } phase=Phase.Perdu; depuis=0; Noter(Score); }
  /// <summary>Espace : commencer, mettre en pause, reprendre.</summary>
  public virtual void Espace(){ lock(this){ if(phase==Phase.Joue) phase=Phase.Pause; else if(phase==Phase.Pause) phase=Phase.Joue; else if(phase==Phase.Auto||depuis>.7) Lancer(Phase.Joue); } }
  public void Pause(){ lock(this) if(phase==Phase.Joue) phase=Phase.Pause; }
  public void Arreter(){ lock(this) Lancer(Phase.Auto); }
  /// <summary>Une touche du joueur ; vrai si le jeu s'en sert.</summary>
  public bool Cle(Key k,int touche){ if(k==Key.Space||k==Key.Enter){ Espace(); return true; } if(k==Key.Escape){ Arreter(); return true; } lock(this) return Jouer(k,touche); }
  public static int Direction(Key k){ return k==Key.Right||k==Key.D?0:k==Key.Down||k==Key.S?1:k==Key.Left||k==Key.Q?2:k==Key.Up||k==Key.Z?3:-1; }
  /// <summary>Avance jusqu'a l'instant t : la meme partie peut etre montree a plusieurs endroits.</summary>
  public void Vers(double t,double allure){ lock(this){ if(t<avant) return; double dt=avant<0?0:Math.Min(.5,t-avant); avant=t; h+=dt; depuis+=dt; if(phase==Phase.Perdu){ if(depuis>Attente) Lancer(Phase.Auto); return; } if(phase!=Phase.Pause) Pas(dt,allure); } }
  public void Peindre(Degrade g,Rgb[] o){ lock(this){ for(int i=0;i<o.Length;i++) o[i]=new Rgb(); Dessiner(g,o); } }
  static string Pts(int n){ return n+(n>1?" points":" point"); }
  public virtual string Grand { get { lock(this) return phase==Phase.Auto?"À toi de jouer":phase==Phase.Perdu?"Perdu, "+Pts(Score):Pts(Score); } }
  public virtual string Bouton { get { Phase p=Etat; return p==Phase.Auto?"Jouer":p==Phase.Joue?"Pause":p==Phase.Pause?"Reprendre":"Rejouer"; } }
  /// <summary>Le score, chiffre par chiffre, sur les touches 1 a 0.</summary>
  protected void Chiffres(Rgb[] o,double t){ string s=Dernier.ToString(); double p=t%(s.Length*.7+.75); int q=(int)(p/.7); if(q<s.Length&&p-q*.7<.55) o[s[q]=='0'?10:s[q]-'0']=Blanc; }
}

/// <summary>Le serpent : 13 x 4 touches carrees du clavier.</summary>
public class Snake : Jeu { static readonly int[] rang={0,15,30,44}; readonly int C,L; public static Snake Partie { get { return (Snake)Jeu.Par("snake"); } } public static int Record { get { return RecordDe("snake"); } set { Records["snake"]=value; } }
  readonly List<int> corps=new List<int>(); readonly Queue<int> ordres=new Queue<int>(); int dir,pomme,depart; double attente;
  public Snake():this(13,4){} public Snake(int c,int l){ C=c; L=l; Lancer(Phase.Auto); }
  protected override void Neuf(){ dir=depart; depart=0; corps.Clear(); ordres.Clear(); int x=dir==2?C*2/3:C/3,y=L/3; int[] q=D((dir+2)%4); for(int i=0;i<3;i++) corps.Add(((y+q[1]*i+L)%L)*C+x+q[0]*i); attente=.3; Semer(); }
  /// <summary>0 droite, 1 bas, 2 gauche, 3 haut.</summary>
  static int[] D(int d){ return d==0?new[]{1,0}:d==1?new[]{0,1}:d==2?new[]{-1,0}:new[]{0,-1}; }
  int Voisin(int p,int d){ int[] q=D(d); return ((p/C+q[1]+L)%L)*C+(p%C+q[0]+C)%C; }
  void Semer(){ List<int> l=Enumerable.Range(0,C*L).Where(i=>!corps.Contains(i)).ToList(); pomme=l.Count==0?-1:l[Z.Next(l.Count)]; }
  public void Diriger(int d){ lock(this){ if(phase==Phase.Auto||phase==Phase.Perdu){ if(phase==Phase.Auto||depuis>1){ depart=d; Lancer(Phase.Joue); } return; } if(phase==Phase.Pause) phase=Phase.Joue; int der=ordres.Count>0?ordres.Last():dir; if(ordres.Count<2&&d!=der&&(d+2)%4!=der) ordres.Enqueue(d); } }
  protected override bool Jouer(Key k,int touche){ int d=Direction(k); if(d<0) return false; Diriger(d); return true; }
  int Choix(){ int best=dir; double m=1e9; for(int k=0;k<4;k++){ if((k+2)%4==dir) continue; int n=Voisin(corps[0],k); if(corps.Contains(n)&&n!=corps[corps.Count-1]) continue; int libre=Enumerable.Range(0,4).Count(j=>!corps.Contains(Voisin(n,j))); int dx=Math.Abs(n%C-pomme%C),dy=Math.Abs(n/C-pomme/C); double s=Math.Min(dx,C-dx)+Math.Min(dy,L-dy)+(libre==0?50:0)+(k==dir?0:.1); if(s<m){ m=s; best=k; } } return best; }
  void Avancer(){ if(Seul) dir=Choix(); else if(ordres.Count>0) dir=ordres.Dequeue(); int n=Voisin(corps[0],dir); bool mange=n==pomme; if(!mange) corps.RemoveAt(corps.Count-1); if(corps.Contains(n)||(Seul&&corps.Count>(18))){ if(!mange) corps.Add(corps[corps.Count-1]); Perdre(); return; } corps.Insert(0,n); if(mange){ Score++; Semer(); if(pomme<0) Perdre(); } }
  protected override void Pas(double dt,double allure){ attente-=dt; while(attente<=0){ attente+=Math.Max(.13,.3-.006*Score)/allure; Avancer(); if(phase==Phase.Perdu) return; } }
  void Case(Rgb[] o,int p,Rgb c){ o[rang[p/C]+p%C]=c; }
  protected override void Dessiner(Degrade g,Rgb[] o){ double k=phase==Phase.Pause?.35:1; if(phase==Phase.Perdu&&depuis>1.3){ Chiffres(o,depuis-1.3); return; } if(phase==Phase.Perdu) k=(int)(depuis/.16)%2==0?1:.12;
      for(int i=corps.Count-1;i>=0;i--) Case(o,corps[i],Natifs.Mul(g.En(corps.Count<2?0:(double)i/(corps.Count-1)),k*(i==0?1:.8-.35*i/corps.Count))); if(pomme>=0&&phase!=Phase.Perdu) Case(o,pomme,Natifs.Mul(Blanc,k*(.6+.4*Math.Sin(h*7))));
      if(phase!=Phase.Perdu) foreach(int f in new[]{57,66,67,68}) o[f]=Natifs.Mul(Blanc,.3); if(phase==Phase.Pause) o[62]=Natifs.Mul(Blanc,.5+.5*Math.Sin(h*4)); }
}

/// <summary>Taper la touche allumee avant la fin de son temps.</summary>
public class Reflexes : Jeu { static readonly int[] T=Enumerable.Range(1,10).Concat(Enumerable.Range(16,10)).Concat(Enumerable.Range(31,11)).Concat(Enumerable.Range(46,6)).ToArray(); int cible=20,vies; double reste,duree,eclat; int touchee=-1; bool rate; public Reflexes(){ Lancer(Phase.Auto); }
  protected override void Neuf(){ vies=3; eclat=0; Suivante(); reste=duree=2.6; } void Suivante(){ int a=cible; do cible=T[Z.Next(T.Length)]; while(cible==a); duree=Seul?1.1:Math.Max(.6,2.1*Math.Pow(.965,Score)); reste=duree; }
  void Rater(){ rate=true; eclat=.35; touchee=cible; if(--vies<=0) Perdre(); else Suivante(); }
  protected override void Pas(double dt,double allure){ eclat-=dt; reste-=dt*allure; if(Seul){ if(reste<duree*.35){ rate=false; touchee=cible; eclat=.35; Suivante(); } } else if(reste<=0) Rater(); }
  protected override bool Jouer(Key k,int i){ if(i<0||Array.IndexOf(T,i)<0) return false; if(phase!=Phase.Joue) return true; if(i==cible){ rate=false; touchee=i; eclat=.35; Score++; Suivante(); } else Rater(); return true; }
  protected override void Dessiner(Degrade g,Rgb[] o){ if(phase==Phase.Perdu){ if(depuis>1) Chiffres(o,depuis-1); else for(int i=0;i<69;i++) o[i]=Natifs.Mul(new Rgb(255,0,0),1-depuis); return; } double p=phase==Phase.Pause?.3:1; if(eclat>0&&touchee>=0){ Touche a=Disposition.T[touchee]; for(int i=0;i<69;i++){ Touche b=Disposition.T[i]; double dx=b.X+b.W/2-a.X-a.W/2,dy=b.Rang-a.Rang,d=Math.Sqrt(dx*dx+dy*dy); double v=Math.Max(0,1-Math.Abs(d-(.35-eclat)*9)/1.1)*eclat/.35; o[i]=Natifs.Mul(rate?new Rgb(255,0,0):g.En(0),v*.8); } } o[cible]=Natifs.Mul(g.En(Math.Max(0,Math.Min(1,1-reste/duree))),p*(.45+.55*Math.Max(0,reste/duree)));  int[] f={66,67,68}; if(!Seul) for(int i=0;i<3;i++) o[f[i]]=i<vies?Natifs.Mul(Blanc,.6*p):new Rgb(); if(phase==Phase.Pause) o[62]=Natifs.Mul(Blanc,.5+.5*Math.Sin(h*4)); }
}

/// <summary>Refaire une suite de zones qui s'allonge.</summary>
public class Memoire : Jeu { readonly List<int> suite=new List<int>(); int pos,zone=-1; double temps; bool montre; public Memoire(){ Lancer(Phase.Auto); } static int Zone(int i){ Touche t=Disposition.T[i]; return Math.Min(3,(int)((t.X+t.W/2)/4)); }
  protected override void Neuf(){ suite.Clear(); Allonger(); temps=-.8; } void Allonger(){ int n; do n=Z.Next(4); while(suite.Count>1&&suite[suite.Count-1]==n&&suite[suite.Count-2]==n); suite.Add(n); pos=0; montre=true; temps=-.7; zone=-1; }
  protected override void Pas(double dt,double allure){ temps+=dt*allure; if(!montre){ if(temps>.28) zone=-1; return; } double pas=Math.Max(.32,.62-.02*suite.Count); if(temps<0) return; int k=(int)(temps/pas); if(k>=suite.Count){ zone=-1; if(Seul){ if(suite.Count>5) suite.Clear(); Allonger(); } else { montre=false; pos=0; temps=1; } return; } zone=temps-k*pas<pas*.7?suite[k]:-1; }
  protected override bool Jouer(Key k,int i){ if(i<0) return false; if(phase!=Phase.Joue||montre) return true; zone=Zone(i); temps=0; if(zone!=suite[pos]){ Perdre(); return true; } if(++pos==suite.Count){ Score++; int z=zone; Allonger(); zone=z; temps=-.9; } return true; }
  protected override void Dessiner(Degrade g,Rgb[] o){ if(phase==Phase.Perdu&&depuis>1.2){ Chiffres(o,depuis-1.2); return; } int z=phase==Phase.Perdu?suite[pos]:zone; bool allume=phase!=Phase.Perdu||(int)(depuis/.15)%2==0; if(montre&&temps<-.6&&zone<0) z=-1; for(int i=0;i<69;i++){ int q=Zone(i); o[i]=Natifs.Mul(g.En(q/3.0),q==z&&allume?1:montre?.22:.42); } if(phase==Phase.Pause) for(int i=0;i<69;i++) o[i]=i==62?Natifs.Mul(Blanc,.5+.5*Math.Sin(h*4)):Natifs.Mul(o[i],.5); }
  public override string Grand { get { lock(this) return phase==Phase.Joue?(montre?"Regarde":"À toi")+", "+Score+(Score>1?" réussies":" réussie"):base.Grand; } }
}

/// <summary>Deux joueurs, chacun sa moitie de clavier.</summary>
public class Duel : Jeu { double p,vu,compte; public Duel(){ Lancer(Phase.Auto); } protected override double Attente { get { return 4; } }
  protected override void Neuf(){ p=vu=0; compte=Seul?0:2.4; }
  protected override void Pas(double dt,double allure){ compte-=dt; if(Seul) p=.7*Math.Sin(h*.9)*Math.Sin(h*.37+1); vu+=(p-vu)*(1-Math.Exp(-dt*14)); }
  protected override bool Jouer(Key k,int i){ if(i<0) return false; if(phase!=Phase.Joue||compte>0) return true; Touche t=Disposition.T[i]; p+=t.X+t.W/2<8?.04:-.04; if(Math.Abs(p)>=1){ phase=Phase.Perdu; depuis=0; } return true; }
  protected override void Dessiner(Degrade g,Rgb[] o){ if(!Seul&&compte>0){ o[Math.Min(3,(int)(compte/.8)+1)]=Blanc; return; } bool fin=phase==Phase.Perdu; double x=fin?(p>0?17:-1):8+vu*8,k=phase==Phase.Pause?.35:fin?((int)(depuis/.25)%2==0?1:.3):1; for(int i=0;i<69;i++){ Touche t=Disposition.T[i]; double c=t.X+t.W/2,d=Math.Abs(c-x); o[i]=Degrade.Melange(Natifs.Mul(g.En(c<x?0:1),k*(.55+.45*Math.Max(0,1-d/4))),Blanc,fin?0:Math.Max(0,1-d/.7)*k); } }
  public override string Grand { get { lock(this) return phase==Phase.Auto?"À vous de jouer":phase==Phase.Perdu?(p>0?"La gauche gagne":"La droite gagne"):compte>0?"Prêts ?":p>.08?"La gauche mène":p<-.08?"La droite mène":"Égalité"; } }
}
}
