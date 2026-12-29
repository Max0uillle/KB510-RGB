using System; using System.Linq; using System.Runtime.InteropServices;
namespace Kb510 {
/// <summary>Souris et memoire du PC.</summary>
public static class Cadrans {
  [StructLayout(LayoutKind.Sequential)] struct PT { public int X,Y; } [DllImport("user32.dll")] static extern bool GetCursorPos(out PT p); [DllImport("user32.dll")] static extern int GetSystemMetrics(int i);
  [StructLayout(LayoutKind.Sequential)] struct MEM { public int N,Charge; public ulong A,B,C,D,E,F,G; } [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref MEM m);
  /// <summary>Position de la souris sur l'ecran principal, de 0 a 1.</summary>
  public static double[] Souris(){ PT p; if(!GetCursorPos(out p)) return new[]{.5,.5}; return new[]{B(p.X/(double)Math.Max(1,GetSystemMetrics(0))),B(p.Y/(double)Math.Max(1,GetSystemMetrics(1)))}; }
  public static double Memoire(){ MEM m=new MEM{N=64}; return GlobalMemoryStatusEx(ref m)?m.Charge/100.0:0; }
  static double B(double x){ return x<0?0:x>1?1:x; }
}
}
