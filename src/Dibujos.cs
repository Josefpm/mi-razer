// Ilustraciones propias del teclado y del ratón. Son vectores, así que su luz cambia en directo.
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

// Imita la luz del dispositivo con un único pincel, como su única zona de LED.
public class Luz
{
    public readonly SolidColorBrush Pincel = new SolidColorBrush(Colors.Black) { Opacity = 0 };
    string efecto = "apagado";
    Color a, b;
    double brillo;
    Color? temporal;
    bool visible;

    public void Poner(string efecto, Color a, Color b, double brillo)
    {
        this.efecto = efecto; this.a = a; this.b = b; this.brillo = brillo;
        Aplicar();
    }

    // Color del aviso de Bloq Mayús o Bloq Num; null para volver al normal.
    public void Temporal(Color? c) { if (!Nullable.Equals(c, temporal)) { temporal = c; Aplicar(); } }

    // Sin nadie mirando no se anima, para no gastar procesador.
    public void Visible(bool si) { if (si != visible) { visible = si; Aplicar(); } }

    void Aplicar()
    {
        string e = temporal != null ? "fijo" : efecto;
        Pincel.BeginAnimation(SolidColorBrush.ColorProperty, null);
        Pincel.BeginAnimation(Brush.OpacityProperty, null);
        Pincel.Color = temporal ?? a;
        Pincel.Opacity = e == "apagado" ? 0 : brillo;
        if (!visible) return;
        if (e == "respira" || e == "dos")
            Animar(Brush.OpacityProperty, new DoubleAnimation(brillo, brillo * 0.04, TimeSpan.FromSeconds(2)) { AutoReverse = true, EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut } });
        if (e == "dos")                  // cambia de color cuando está casi apagado
        {
            ColorAnimationUsingKeyFrames k = new ColorAnimationUsingKeyFrames { Duration = TimeSpan.FromSeconds(8) };
            k.KeyFrames.Add(new DiscreteColorKeyFrame(a, TimeSpan.Zero));
            k.KeyFrames.Add(new DiscreteColorKeyFrame(b, TimeSpan.FromSeconds(2)));
            k.KeyFrames.Add(new DiscreteColorKeyFrame(a, TimeSpan.FromSeconds(6)));
            Animar(SolidColorBrush.ColorProperty, k);
        }
        if (e == "arcoiris")
        {
            Color[] cs = { Colors.Red, Colors.Yellow, Colors.Lime, Colors.Cyan, Colors.Blue, Colors.Magenta, Colors.Red };
            ColorAnimationUsingKeyFrames k = new ColorAnimationUsingKeyFrames { Duration = TimeSpan.FromSeconds(12) };
            for (int i = 0; i < cs.Length; i++) k.KeyFrames.Add(new LinearColorKeyFrame(cs[i], TimeSpan.FromSeconds(i * 2)));
            Animar(SolidColorBrush.ColorProperty, k);
        }
    }

    void Animar(DependencyProperty p, AnimationTimeline t)
    {
        t.RepeatBehavior = RepeatBehavior.Forever;
        Timeline.SetDesiredFrameRate(t, 5);   // cambia tan despacio que basta
        Pincel.BeginAnimation(p, t);
    }
}

public abstract class Dibujo
{
    protected static readonly Brush Carcasa = Fijo("#0C0E10"), Pieza = Fijo("#23282E"), Borde = Fijo("#3A424B"), Gris = Fijo("#59636E"), Claro = Fijo("#9AA3AD");
    public static readonly Brush Acento = Fijo("#00E6FF");
    static readonly Brush Asignada = Fijo("#0E4A54");

    public readonly Canvas Lienzo = new Canvas();
    public readonly Luz Luz = new Luz();
    protected readonly Dictionary<int, Shape> Piezas = new Dictionary<int, Shape>();

    protected Dibujo(double ancho, double alto)
    {
        Lienzo.Width = ancho; Lienzo.Height = alto;
        Lienzo.IsVisibleChanged += delegate { Mirar(); };
        Lienzo.Loaded += delegate { Window w = Window.GetWindow(Lienzo); if (w != null) w.StateChanged += delegate { Mirar(); }; };
    }

    void Mirar()
    {
        Window w = Window.GetWindow(Lienzo);
        Luz.Visible(Lienzo.IsVisible && (w == null || w.WindowState != WindowState.Minimized));
    }

    // Marca las teclas o botones que tienen un atajo.
    public void Resaltar(ICollection<int> vks)
    {
        foreach (KeyValuePair<int, Shape> p in Piezas)
        {
            bool si = vks.Contains(p.Key);
            p.Value.Fill = si ? Asignada : Pieza;
            p.Value.Stroke = si ? Acento : Borde;
        }
    }

    protected static Brush Fijo(string hex)
    {
        Brush b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        b.Freeze();
        return b;
    }

    protected Path Forma(Geometry g, Brush relleno, Brush borde, double opacidad = 1)
    {
        Path p = new Path { Data = g, Fill = relleno, Stroke = borde, StrokeThickness = 1.2, Opacity = opacidad };
        Lienzo.Children.Add(p);
        return p;
    }

    protected Path Forma(string datos, Brush relleno, Brush borde) { return Forma(Geometry.Parse(datos), relleno, borde); }

    protected Path Caja(double x, double y, double w, double h, double r, Brush relleno, Brush borde, double opacidad = 1)
    {
        return Forma(new RectangleGeometry(new Rect(x, y, w, h), r, r), relleno, borde, opacidad);
    }
}

public class DibujoTeclado : Dibujo
{
    const double U = 40, X0 = 20, Y0 = 20;
    readonly Canvas brillan = new Canvas();   // lo que se ilumina: contornos y letras
    readonly Dictionary<int, Shape> leds = new Dictionary<int, Shape>();

    // texto:ancho:código; «~n» deja un hueco. Distribución española.
    static readonly string[] Filas = {
        "Esc:1:1B ~1 F1:1:70 F2:1:71 F3:1:72 F4:1:73 ~.5 F5:1:74 F6:1:75 F7:1:76 F8:1:77 ~.5 F9:1:78 F10:1:79 F11:1:7A F12:1:7B ~.25 Impr:1:2C Despl:1:91 Pausa:1:13",
        "º:1:DC 1:1:31 2:1:32 3:1:33 4:1:34 5:1:35 6:1:36 7:1:37 8:1:38 9:1:39 0:1:30 ':1:DB ¡:1:DD ←:2:08 ~.25 Ins:1:2D Inicio:1:24 RePág:1:21 ~.25 Num:1:90 /:1:6F *:1:6A -:1:6D",
        "Tab:1.5:09 Q:1:51 W:1:57 E:1:45 R:1:52 T:1:54 Y:1:59 U:1:55 I:1:49 O:1:4F P:1:50 `:1:BA +:1:BB ~1.5 ~.25 Supr:1:2E Fin:1:23 AvPág:1:22 ~.25 7:1:67 8:1:68 9:1:69",
        "Bloq:1.75:14 A:1:41 S:1:53 D:1:44 F:1:46 G:1:47 H:1:48 J:1:4A K:1:4B L:1:4C Ñ:1:C0 ´:1:DE Ç:1:BF ~1.25 ~3.5 4:1:64 5:1:65 6:1:66",
        "⇧:1.25:A0 <:1:E2 Z:1:5A X:1:58 C:1:43 V:1:56 B:1:42 N:1:4E M:1:4D ,:1:BC .:1:BE -:1:BD ⇧:2.75:A1 ~1.25 ↑:1:26 ~1.25 1:1:61 2:1:62 3:1:63",
        "Ctrl:1.25:A2 Win:1.25:5B Alt:1.25:A4 :6.25:20 AltGr:1.25:A5 Fn:1.25:0 Menú:1.25:5D Ctrl:1.25:A3 ~.25 ←:1:25 ↓:1:28 →:1:27 ~.25 0:2:60 .:1:6E" };

    public DibujoTeclado() : base(X0 * 2 + 22.5 * U, 318)
    {
        Caja(1, 1, Lienzo.Width - 2, Lienzo.Height - 2, 12, Carcasa, Borde);
        Pasar(Caja(X0 - 8, Y0 - 8, 22.5 * U + 16, 6.4 * U + 14, 8, Brushes.White, null, 0.13));
        for (int f = 0; f < Filas.Length; f++)
        {
            double x = X0, y = Y0 + (f == 0 ? 0 : f + 0.4) * U;
            foreach (string t in Filas[f].Split(' '))
            {
                if (t[0] == '~') { x += Num(t.Substring(1)) * U; continue; }
                string[] p = t.Split(':');
                double w = Num(p[1]) * U;
                Tecla(p[0], Convert.ToInt32(p[2], 16), new RectangleGeometry(new Rect(x + 2, y + 2, w - 4, U - 4), 5, 5), x + w / 2, y + U / 2);
                x += w;
            }
        }
        // Intro (con forma de L), y las dos teclas altas del teclado numérico.
        double ex = X0 + 13.5 * U, ey = Y0 + 2.4 * U;
        Tecla("Intro", 0x0D, Geometry.Combine(new RectangleGeometry(new Rect(ex + 2, ey + 2, 1.5 * U - 4, U - 4), 5, 5),
            new RectangleGeometry(new Rect(ex + 0.25 * U + 2, ey + 2, 1.25 * U - 4, 2 * U - 4), 5, 5), GeometryCombineMode.Union, null), ex + 0.87 * U, ey + U);
        double nx = X0 + 21.5 * U;
        Tecla("+", 0x6B, new RectangleGeometry(new Rect(nx + 2, ey + 2, U - 4, 2 * U - 4), 5, 5), nx + U / 2, ey + U);
        Tecla("Intro", 0, new RectangleGeometry(new Rect(nx + 2, ey + 2 * U + 2, U - 4, 2 * U - 4), 5, 5), nx + U / 2, ey + 3 * U);

        string[] n = { "1", "A", "↕", "M", "J" }, q = { Idioma.T("Bloq Num", "Num Lock"), Idioma.T("Bloq Mayús", "Caps Lock"), Idioma.T("Bloq Despl", "Scroll Lock"), Idioma.T("Grabación de macro", "Macro recording"), Idioma.T("Modo juego", "Gaming mode") };
        int[] vk = { 0x90, 0x14, 0x91, -1, -2 };
        for (int i = 0; i < 5; i++)
        {
            double cx = X0 + (18.9 + i * 0.8) * U;
            Path led = Forma(new EllipseGeometry(new Point(cx, Y0 + 9), 5, 5), Pieza, Borde);
            led.ToolTip = q[i];
            leds[vk[i]] = led;
            Texto(n[i], cx, Y0 + 28, 14, Claro);
        }
        Iluminar();
    }

    void Pasar(UIElement e) { Lienzo.Children.Remove(e); brillan.Children.Add(e); }

    // Toda la luz es una sola pieza recortada con una máscara: animarla apenas cuesta.
    void Iluminar()
    {
        Size t = new Size(Lienzo.Width, Lienzo.Height);
        brillan.Measure(t); brillan.Arrange(new Rect(t));
        RenderTargetBitmap m = new RenderTargetBitmap((int)(t.Width * 2), (int)(t.Height * 2), 192, 192, PixelFormats.Pbgra32);
        m.Render(brillan); m.Freeze();
        brillan.Children.Clear();
        Canvas fondo = new Canvas { Width = t.Width, Height = t.Height, CacheMode = new BitmapCache(1) };
        while (Lienzo.Children.Count > 0) { UIElement e = Lienzo.Children[0]; Lienzo.Children.RemoveAt(0); fondo.Children.Add(e); }
        Lienzo.Children.Add(fondo);
        Lienzo.Children.Add(new Rectangle { Width = t.Width, Height = t.Height, Fill = Luz.Pincel, OpacityMask = new ImageBrush(m), IsHitTestVisible = false });
    }

    static double Num(string s) { return double.Parse(s, System.Globalization.CultureInfo.InvariantCulture); }

    void Tecla(string texto, int vk, Geometry g, double cx, double cy)
    {
        Path base_ = Forma(g, Pieza, Borde);
        if (vk != 0) Piezas[vk] = base_;
        Pasar(Forma(g, null, Brushes.White, 0.55));
        if (texto == "") return;
        double tam = texto.Length > 3 ? 10 : texto.Length > 1 ? 11.5 : 15;
        Texto(texto, cx, cy, tam, Gris);       // serigrafía apagada
        Pasar(Texto(texto, cx, cy, tam, Brushes.White)); // y la misma, iluminada
    }

    TextBlock Texto(string s, double cx, double cy, double tam, Brush color)
    {
        TextBlock t = new TextBlock { Text = s, FontSize = tam, Foreground = color, Width = 60, TextAlignment = TextAlignment.Center, IsHitTestVisible = false };
        Canvas.SetLeft(t, cx - 30); Canvas.SetTop(t, cy - tam * 0.68);
        Lienzo.Children.Add(t);
        return t;
    }

    public void Led(int vk, bool encendido) { leds[vk].Fill = encendido ? Brushes.White : Pieza; }
}

public class DibujoRaton : Dibujo
{
    // Dónde termina la línea de cada botón.
    public static readonly Dictionary<int, Point> Anclas = new Dictionary<int, Point> { { 4, new Point(120, 62) }, { 6, new Point(44, 208) }, { 5, new Point(41, 254) } };

    public DibujoRaton() : base(240, 400)
    {
        Forma("M120,0 L120,16", null, Borde).StrokeThickness = 6;
        Forma("M120,14 C160,12 192,26 200,70 C207,110 200,150 206,200 C214,270 206,345 160,378 C135,394 100,394 76,378 C34,345 30,275 38,205 C43,155 34,115 40,70 C48,26 80,12 120,14 Z", Carcasa, Borde);
        Forma("M116,20 C80,20 55,34 48,72 C44,108 51,135 47,170 C68,178 92,180 116,178 Z", Pieza, Borde);
        Forma("M124,20 C160,20 185,34 192,72 C198,108 192,135 197,170 C172,178 148,180 124,178 Z", Pieza, Borde);
        Caja(105, 40, 30, 118, 13, Carcasa, Borde);
        Piezas[4] = Caja(111, 46, 18, 46, 8, Pieza, Borde);
        Caja(112, 104, 16, 18, 4, Pieza, Borde).ToolTip = Idioma.T("Subir DPI", "DPI up");
        Caja(112, 128, 16, 18, 4, Pieza, Borde).ToolTip = Idioma.T("Bajar DPI", "DPI down");
        Piezas[6] = Forma("M39,187 C37,200 36,213 35,228 L51,228 C51,213 52,201 55,190 Z", Pieza, Borde);
        Piezas[5] = Forma("M35,233 C33,247 33,262 35,278 L51,273 C50,259 50,246 51,233 Z", Pieza, Borde);
        // Logo genérico, con su resplandor
        Point c = new Point(122, 300);
        Forma(new EllipseGeometry(c, 26, 26), null, Gris);
        Forma(new EllipseGeometry(c, 58, 58), Luz.Pincel, null, 0.08);
        Forma(new EllipseGeometry(c, 42, 42), Luz.Pincel, null, 0.14);
        Forma(new EllipseGeometry(c, 26, 26), null, Luz.Pincel).StrokeThickness = 4;
        Forma(new EllipseGeometry(c, 11, 11), Luz.Pincel, Gris);
    }
}
