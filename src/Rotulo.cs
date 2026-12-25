// Nombres de los modelos con letras propias: trazos angulosos sobre una cuadrícula de 6 x 8.
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

public static class Rotulo
{
    // Solo las letras que hacen falta.
    static readonly Dictionary<char, string> Letras = new Dictionary<char, string> {
        { 'A', "M0,8 L0,2 L2,0 L6,0 L6,8 M0,5 L6,5" },
        { 'C', "M6,0 L2,0 L0,2 L0,6 L2,8 L6,8" },
        { 'D', "M0,0 L4,0 L6,2 L6,6 L4,8 L0,8 Z" },
        { 'E', "M6,0 L0,0 L0,8 L6,8 M0,4 L5,4" },
        { 'H', "M0,0 L0,8 M6,0 L6,8 M0,4 L6,4" },
        { 'I', "M0,0 L0,8" },
        { 'L', "M0,0 L0,8 L6,8" },
        { 'N', "M0,8 L0,0 L2,0 L6,5.5 M6,0 L6,8" },
        { 'O', "M2,0 L4,0 L6,2 L6,6 L4,8 L2,8 L0,6 L0,2 Z" },
        { 'R', "M0,8 L0,0 L6,0 L6,3 L4,5 L0,5 M3,5 L6,8" },
        { 'S', "M6,0 L2,0 L0,2 L0,4 L6,4 L6,6 L4,8 L0,8" },
        { 'T', "M0,0 L6,0 M3,0 L3,8" },
        { 'Y', "M0,0 L0,2.5 L2,4.5 L6,4.5 M6,0 L6,6 L4,8 L1,8" },
        { 'Z', "M0,0 L6,0 L0,8 L6,8" } };

    public static Path Linea(string texto, double alto, Color color)
    {
        GeometryGroup g = new GeometryGroup();
        double x = 0;
        foreach (char c in texto)
        {
            if (c == ' ') { x += 5; continue; }
            Geometry l = Geometry.Parse(Letras[c]).Clone();
            l.Transform = new TranslateTransform(x, 0);
            g.Children.Add(l);
            x += (c == 'I' ? 0 : 6) + 2.8;
        }
        double e = alto / 8;
        g.Transform = new ScaleTransform(e, e);
        return new Path { Data = g, Stroke = new SolidColorBrush(color), StrokeThickness = e * 1.35, StrokeLineJoin = PenLineJoin.Miter, StrokeStartLineCap = PenLineCap.Square, StrokeEndLineCap = PenLineCap.Square };
    }

    // La marca en pequeño y el modelo debajo, en una o dos líneas.
    public static void Poner(Panel sitio, double alto, HorizontalAlignment lado, params string[] modelo)
    {
        Path marca = Linea("RAZER", alto * 0.6, Color.FromRgb(0x9A, 0xA3, 0xAD));
        marca.HorizontalAlignment = lado; marca.Margin = new Thickness(0, 0, 0, alto * 0.6);
        sitio.Children.Add(marca);
        foreach (string s in modelo)
        {
            Path p = Linea(s, alto, Color.FromRgb(0xEC, 0xEF, 0xF2));
            p.HorizontalAlignment = lado; p.Margin = new Thickness(0, 0, 0, alto * 0.5);
            sitio.Children.Add(p);
        }
        System.Windows.Automation.AutomationProperties.SetName(sitio, "Razer " + string.Join(" ", modelo));
    }
}
