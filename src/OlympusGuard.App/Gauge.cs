using System.Globalization;
using System.Windows;
using System.Windows.Media;
namespace OlympusGuard.App;
public sealed class Gauge:FrameworkElement
{
 double? current;
 public double? Value {get=>current;set{current=value is double n && double.IsFinite(n) && n>=0 && n<=100 ? n : null;InvalidateVisual();}}
 protected override void OnRender(DrawingContext dc)
 {
  base.OnRender(dc); double r=Math.Max(1,Math.Min(ActualWidth,ActualHeight)*0.36); var center=new Point(ActualWidth/2,ActualHeight*0.50); var dpi=VisualTreeHelper.GetDpi(this).PixelsPerDip;
  Point At(double angle){double a=angle*Math.PI/180;return new Point(center.X+r*Math.Cos(a),center.Y+r*Math.Sin(a));}
  void Arc(double from,double to,Brush color,double width){if(to<=from)return;var geo=new StreamGeometry();using(var ctx=geo.Open()){ctx.BeginFigure(At(from),false,false);ctx.ArcTo(At(to),new Size(r,r),0,to-from>180,SweepDirection.Clockwise,true,false);}var pen=new Pen(color,width){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};dc.DrawGeometry(null,pen,geo);}
  Arc(135,405,new SolidColorBrush(Color.FromRgb(44,60,78)),11);
  if(current is double v)Arc(135,135+270*Math.Clamp(v,0,100)/100,new SolidColorBrush(Color.FromRgb(45,188,255)),11);
  if(current is double reading && double.IsFinite(reading)){
   var tip=At(135+270*Math.Clamp(reading,0,100)/100);
   dc.DrawLine(new Pen(Brushes.Gold,2),center,tip);
   dc.DrawEllipse(Brushes.Gold,null,center,3,3);
  }
  var text=new FormattedText(current is double n?$"{n:0}%":"—",CultureInfo.GetCultureInfo("pt-BR"),FlowDirection.LeftToRight,new Typeface("Segoe UI Semibold"),Math.Max(12,r*0.42),Brushes.White,dpi);dc.DrawText(text,new Point(center.X-text.Width/2,center.Y+r*0.48));
 }
}
