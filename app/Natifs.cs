using System; using System.Collections.Generic; using System.IO; using System.IO.Compression; using System.Reflection;
namespace Kb510 {
/// <summary>Rejoue les effets filmes sur le vrai clavier ; simule ceux qui reagissent a la frappe.</summary>
public static class Natifs {
  class Film { public float[] T; public byte[][] I; }
  static readonly Dictionary<int,Film> films=new Dictionary<int,Film>(); static readonly double[] rythme={.59,.59,.71,1,1.37,2.2}, periode={8,6.5,5,4,3,2}; static readonly byte[] gamma=new byte[256];
  static Natifs(){ for(int i=0;i<256;i++) gamma[i]=(byte)Math.Min(255,Math.Round(255*Math.Pow(Math.Min(1,i/253.0),.6)));
    using(Stream s=Assembly.GetExecutingAssembly().GetManifestResourceStream("effets.bin")) using(BinaryReader r=new BinaryReader(new GZipStream(s,CompressionMode.Decompress))){
      int n=r.ReadByte(); while(n-->0){ int m=r.ReadByte(),a=r.ReadByte(),k=r.ReadUInt16(); Film f=new Film{T=new float[k],I=new byte[k][]}; for(int i=0;i<k;i++){ f.T[i]=r.ReadSingle(); f.I[i]=r.ReadBytes(207); } films[m*2+a]=f; } } }
  static readonly Rgb[] palette={new Rgb(255,128,0),new Rgb(255,255,0),new Rgb(255,0,205),new Rgb(195,160,255),new Rgb(255,0,0),new Rgb(0,255,0),new Rgb(0,0,255)};
  static void Lire(Film f,double t,double[] o){ int n=f.T.Length; if(n==1){ for(int i=0;i<207;i++) o[i]=f.I[0][i]; return; }
    int k=1; while(k<n-1&&f.T[k]<t) k++; double a=Math.Max(0,Math.Min(1,(t-f.T[k-1])/(f.T[k]-f.T[k-1]))); byte[] x=f.I[k-1],y=f.I[k]; for(int i=0;i<207;i++) o[i]=x[i]+(y[i]-x[i])*a; }
  public static bool Reactif(int m){ return m==2||m==3||(m>=13&&m<=15); }
  /// <summary>Image d'un effet du clavier. couleur : teinte choisie ; arc : arc-en-ciel ; multi : l'effet impose ses couleurs.</summary>
  public static Rgb[] Image(int mode,Rgb c,bool arc,bool multi,int vit,bool inverse,double temps){
    int n=Disposition.T.Count; Rgb[] r=new Rgb[n]; if(mode==7){ double s=temps/periode[vit]; Rgb u=Mul(palette[(int)s%palette.Length],(1-Math.Cos(2*Math.PI*s))/2); for(int i=0;i<n;i++) r[i]=u; return r; }
    temps*=rythme[vit]; if(Reactif(mode)){ Reagir(mode,c,arc,1,temps,r); return r; }
    Film f=films[mode*2+(arc?1:0)]; double[] o=new double[207];
    if(f.T.Length>1){ double fin=f.T[f.T.Length-1],fondu=.5,p=fin-fondu,t=temps%p; if(inverse) t=p-t; Lire(f,t,o); if(t<fondu){ double[] q=new double[207]; Lire(f,t+p,q); double a=t/fondu; for(int i=0;i<207;i++) o[i]=q[i]+(o[i]-q[i])*a; } } else Lire(f,0,o);
    for(int i=0;i<n;i++){ if(arc||multi) r[i]=new Rgb(G(o[3*i],1),G(o[3*i+1],1),G(o[3*i+2],1)); else r[i]=Mul(c,gamma[(int)Math.Max(o[3*i],Math.Max(o[3*i+1],o[3*i+2]))]/255.0); } return r; }
  static byte G(double v,double k){ return (byte)(gamma[(int)Math.Max(0,Math.Min(255,v))]*k); }
  public static Rgb Mul(Rgb c,double k){ k=Math.Max(0,Math.Min(1,k)); return new Rgb((byte)(c.R*k),(byte)(c.G*k),(byte)(c.B*k)); }
  public static Rgb Teinte(double h){ h=(h%1+1)%1*6; double x=1-Math.Abs(h%2-1); double[] v=h<1?new[]{1,x,0}:h<2?new[]{x,1,0}:h<3?new[]{0,1,x}:h<4?new[]{0,x,1}:h<5?new[]{x,0,1}:new[]{1,0,x}; return new Rgb((byte)(v[0]*255),(byte)(v[1]*255),(byte)(v[2]*255)); }
  static readonly int[] frappes={22,48,35,18,61,40,8,52,27,57};
  static void Reagir(int mode,Rgb c,bool arc,double k,double t,Rgb[] r){ List<Touche> T=Disposition.T; const double pas=.8;
    for(int i=0;i<r.Length;i++){ double v=mode==3?1:0; double x=T[i].X+T[i].W/2,y=T[i].Rang+T[i].H/2; int teinte=i*37;
      for(int j=0;j<3;j++){ int q=(int)(t/pas)-j; if(q<0) continue; double age=t-q*pas; int f=frappes[q%frappes.Length]; double dx=x-(T[f].X+T[f].W/2),dy=(y-(T[f].Rang+T[f].H/2))*1.3,d=Math.Sqrt(dx*dx+dy*dy),w=0;
        if(mode==2) w=i==f?1-age/1.1:0; else if(mode==3){ if(i==f) v=Math.Min(v,Math.Max(0,age/1.1-.1)); }
        else if(mode==13) w=T[i].Rang==T[f].Rang?1-Math.Abs(Math.Abs(dx)-age*11)/1.6:0; else if(mode==14) w=d<age*10?1-age/1.0:0; else w=(1-Math.Abs(d-age*9)/1.5)*(1-age/2);
        if(w>v){ v=w; if(mode!=3) teinte=q*29+(mode==2?i*37:0); } }
      r[i]=Mul(arc?Teinte((teinte%100)/100.0):c,v*k); } }
}
}
