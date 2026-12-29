using System; using System.Collections.Generic; using System.Linq; using System.Windows; using System.Windows.Controls; using System.Windows.Input; using System.Windows.Media; using System.Windows.Shapes;
namespace Kb510 {
/// <summary>Selecteur : carre saturation/luminosite et barre de teinte.</summary>
public class Selecteur : Grid {
  double h,s=1,v=1; readonly Grid carre=new Grid(),barre=new Grid(); readonly Rectangle fond=new Rectangle{RadiusX=12,RadiusY=12}; readonly Ellipse rond; readonly Border curseur; public event Action<Rgb> Change;
  public Rgb Couleur { get { return DeHsv(h,s,v); } }
  public static Rgb DeHsv(double h,double s,double v){ Rgb t=Natifs.Teinte(h); return new Rgb(M(t.R,s,v),M(t.G,s,v),M(t.B,s,v)); }
  static byte M(byte c,double s,double v){ return (byte)Math.Round(255*v*(1-s+s*c/255.0)); }
  public Selecteur(){
    RowDefinitions.Add(new RowDefinition{Height=new GridLength(108)}); RowDefinitions.Add(new RowDefinition{Height=new GridLength(28)}); ClipToBounds=false;
    Rectangle blanc=new Rectangle{RadiusX=12,RadiusY=12,Fill=new LinearGradientBrush(Colors.White,Color.FromArgb(0,255,255,255),0)},noir=new Rectangle{RadiusX=12,RadiusY=12,Fill=new LinearGradientBrush(Color.FromArgb(0,0,0,0),Colors.Black,90)};
    rond=new Ellipse{Width=18,Height=18,Stroke=Brushes.White,StrokeThickness=3,HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Top,IsHitTestVisible=false};
    foreach(UIElement e in new UIElement[]{fond,blanc,noir,rond}) carre.Children.Add(e); carre.Cursor=Cursors.Cross; Children.Add(carre);
    GradientStopCollection g=new GradientStopCollection(); for(int i=0;i<=6;i++){ Rgb c=Natifs.Teinte(i/6.0); g.Add(new GradientStop(Color.FromRgb(c.R,c.G,c.B),i/6.0)); }
    Rectangle arc=new Rectangle{Fill=new LinearGradientBrush(g,0),Height=12,RadiusX=6,RadiusY=6}; curseur=new Border{Width=18,Height=18,CornerRadius=new CornerRadius(9),BorderBrush=Brushes.White,BorderThickness=new Thickness(3),HorizontalAlignment=HorizontalAlignment.Left,IsHitTestVisible=false};
    barre.Background=Brushes.Transparent; barre.Margin=new Thickness(0,10,0,0); barre.Children.Add(arc); barre.Children.Add(curseur); SetRow(barre,1); Children.Add(barre);
    Suivre(carre,delegate(double x,double y){ s=x; v=1-y; }); Suivre(barre,delegate(double x,double y){ h=Math.Min(x,.9999); }); SizeChanged+=delegate{ Placer(); }; Placer(); }
  void Suivre(Grid g,Action<double,double> a){ Action<MouseEventArgs> f=delegate(MouseEventArgs e){ Point p=e.GetPosition(g); a(B(p.X/g.ActualWidth),B(p.Y/g.ActualHeight)); Placer(); if(Change!=null) Change(Couleur); };
    g.MouseLeftButtonDown+=delegate(object o,MouseButtonEventArgs e){ g.CaptureMouse(); f(e); }; g.MouseMove+=delegate(object o,MouseEventArgs e){ if(g.IsMouseCaptured) f(e); }; g.MouseLeftButtonUp+=delegate{ g.ReleaseMouseCapture(); }; }
  static double B(double x){ return double.IsNaN(x)?0:Math.Max(0,Math.Min(1,x)); }
  void Placer(){ Rgb t=Natifs.Teinte(h); fond.Fill=new SolidColorBrush(Color.FromRgb(t.R,t.G,t.B)); Rgb c=Couleur; rond.Fill=new SolidColorBrush(Color.FromRgb(c.R,c.G,c.B)); curseur.Background=fond.Fill; rond.Margin=new Thickness(s*carre.ActualWidth-9,(1-v)*carre.ActualHeight-9,-20,-20); curseur.Margin=new Thickness(h*Math.Max(0,barre.ActualWidth-18),0,0,0); }
  public void Definir(Rgb c){ if(c.Hex==Couleur.Hex) return; double r=c.R/255.0,g=c.G/255.0,b=c.B/255.0,mx=Math.Max(r,Math.Max(g,b)),d=mx-Math.Min(r,Math.Min(g,b)); if(d>0) h=((mx==r?(g-b)/d:mx==g?2+(b-r)/d:4+(r-g)/d)/6+1)%1; if(mx>0) s=d/mx; v=mx; Placer(); }
}

/// <summary>Barre de degrade : clic pour ajouter une couleur, glisser pour la deplacer, tirer vers le bas ou Suppr pour l'enlever.</summary>
public class BarreDegrade : FrameworkElement {
  public Degrade D=Degrade.De("","#FFFFFF"); public Arret Choisi; Arret pris; bool sorti; public event Action Change,Selection; const double M=16,H=38;
  static readonly Pen clair=P("#FFFFFF",3),fin=P("#50000000",1); static readonly Brush noir=Brushes.Transparent;
  static Pen P(string c,double e){ Pen p=new Pen((Brush)new BrushConverter().ConvertFromString(c),e); p.Freeze(); return p; }
  public BarreDegrade(){ Height=38; Cursor=Cursors.Hand; Focusable=true; FocusVisualStyle=null; ToolTip="Clic : ajouter une couleur. Glisser : la déplacer. La tirer vers le bas : l'enlever."; ToolTipService.SetInitialShowDelay(this,900); }
  public void Montrer(Degrade d,int choix){ D=d; Choisi=d.arrets[Math.Max(0,Math.Min(choix,d.arrets.Count-1))]; InvalidateVisual(); }
  public int Indice { get { return Math.Max(0,D.arrets.IndexOf(Choisi)); } }
  public static Brush Pinceau(Degrade d,int n){ GradientStopCollection g=new GradientStopCollection(); Rgb p=d.En(0); for(int i=0;i<=n;i++){ double x=(double)i/n; Rgb c=d.En(x); if(d.net&&c.Hex!=p.Hex) g.Add(new GradientStop(Color.FromRgb(p.R,p.G,p.B),x)); g.Add(new GradientStop(Color.FromRgb(c.R,c.G,c.B),x)); p=c; } Brush b=new LinearGradientBrush(g,0); b.Freeze(); return b; }
  double X(double p){ return M+p*Math.Max(1,ActualWidth-2*M); }
  protected override void OnRender(DrawingContext c){ double w=ActualWidth; c.DrawRectangle(noir,null,new Rect(0,0,w,ActualHeight)); Rect r=new Rect(4,5,Math.Max(1,w-8),H-10); double x0=(M-4)/r.Width; LinearGradientBrush g=((LinearGradientBrush)Pinceau(D,96)).Clone(); g.StartPoint=new Point(x0,0); g.EndPoint=new Point(1-x0,0); c.DrawRoundedRectangle(g,null,r,14,14);
    foreach(Arret a in D.arrets.OrderBy(q=>q==Choisi?1:0)){ if(a==pris&&sorti) continue; Rgb k=Rgb.Parse(a.c); double t=a==Choisi?11:8; Point p=new Point(X(a.p),H/2); c.DrawEllipse(null,fin,p,t+2,t+2); c.DrawEllipse(new SolidColorBrush(Color.FromRgb(k.R,k.G,k.B)),clair,p,t,t); } }
  Arret Sous(Point p){ Arret r=null; double m=13; foreach(Arret a in D.arrets){ double d=Math.Abs(X(a.p)-p.X)-(a==Choisi?1:0); if(d<m){ m=d; r=a; } } return r; }
  double Pos(Point p){ return Math.Round(Math.Max(0,Math.Min(1,(p.X-M)/Math.Max(1,ActualWidth-2*M))),3); }
  public void Ajouter(double x){ if(D.Nombre>=Degrade.Max) return; Arret a=new Arret(x,D.En(x).Hex); D.arrets.Add(a); Choisi=a; Ranger(); }
  public void Enlever(){ if(D.Nombre<=1) return; int i=Indice; D.arrets.Remove(Choisi); Choisi=D.arrets[Math.Min(i,D.arrets.Count-1)]; Ranger(); }
  void Ranger(){ D.arrets=D.arrets.OrderBy(a=>a.p).ToList(); Signaler(); if(Selection!=null) Selection(); }
  public void Signaler(){ D.Change(); InvalidateVisual(); if(Change!=null) Change(); }
  protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e){ Focus(); Point p=e.GetPosition(this); Arret a=Sous(p); if(a==null){ Ajouter(Pos(p)); a=Choisi; } else { Choisi=a; InvalidateVisual(); if(Selection!=null) Selection(); } pris=a; sorti=false; CaptureMouse(); e.Handled=true; }
  protected override void OnMouseMove(MouseEventArgs e){ if(pris==null) return; Point p=e.GetPosition(this); sorti=D.Nombre>1&&p.Y>ActualHeight+26; double x=Pos(p); if(x!=pris.p){ pris.p=x; Signaler(); } else InvalidateVisual(); }
  protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e){ if(pris==null) return; bool s=sorti; pris=null; sorti=false; ReleaseMouseCapture(); if(s) Enlever(); else Ranger(); }
  protected override void OnKeyDown(KeyEventArgs e){ if(e.Key==Key.Delete||e.Key==Key.Back) Enlever(); else if(e.Key==Key.Left||e.Key==Key.Right){ Choisi.p=Math.Max(0,Math.Min(1,Choisi.p+(e.Key==Key.Left?-.01:.01))); Ranger(); } else return; e.Handled=true; }
}
}
