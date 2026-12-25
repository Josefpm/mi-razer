// Botones del ratón: cada uno puede quedarse normal o pulsar una combinación de teclas.
// Son atajos corrientes, así que también aparecen en la pestaña Atajos.
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

// Convierte un botón de la ventana en «pulsa ahora la tecla que quieras».
public class Capturador
{
    readonly Window v;
    readonly Motor motor;
    Button activo;
    Action alAcabar;

    public Capturador(Window ventana, Motor motor)
    {
        v = ventana; this.motor = motor;
        v.Deactivated += delegate { Cancelar(); };
    }

    // alAcabar se llama siempre, haya captura o se cancele.
    public void Capturar(Button b, bool admitirModSolo, Action<Combo> usar, Action alAcabar)
    {
        Empezar(b, Idioma.T("Pulsa ahora…", "Press now…"), admitirModSolo, false, usar, alAcabar);
    }

    // Recoge todas las pulsaciones hasta otro clic en el botón.
    public void Grabar(Button b, Action<Combo> usar, Action alAcabar) { Empezar(b, Idioma.T("Parar", "Stop"), false, true, usar, alAcabar); }

    void Empezar(Button b, string texto, bool admitirModSolo, bool seguir, Action<Combo> usar, Action alAcabar)
    {
        bool cancelar = activo == b;
        Cancelar();
        if (cancelar) return;            // un segundo clic lo cancela
        activo = b; this.alAcabar = alAcabar;
        b.Content = texto;
        motor.Capturar(admitirModSolo, seguir, delegate(Combo c)
        {
            v.Dispatcher.BeginInvoke(new Action(delegate
            {
                if (activo != b) return;
                usar(c);
                if (!seguir) { activo = null; alAcabar(); }
            }));
        });
    }

    public void Cancelar()
    {
        if (activo == null) return;
        activo = null;
        motor.CancelarCaptura();
        alAcabar();
    }
}

public class PanelBotones
{
    class Fila { public int Vk; public string Siempre; public RadioButton Normal, Combinacion; public Button Teclas; public Polyline Linea; public Ellipse Punto; }

    readonly Ajustes ajustes;
    readonly Capturador capturador;
    readonly Action<string> guardar;
    readonly List<Fila> filas = new List<Fila>();
    readonly Canvas lineas, raton;
    bool pintando;
    static readonly Brush Suave = new SolidColorBrush(Color.FromRgb(0x59, 0x63, 0x6E));

    public PanelBotones(Window v, Ajustes ajustes, Capturador capturador, Canvas raton, Action<string> guardar)
    {
        this.ajustes = ajustes; this.capturador = capturador; this.guardar = guardar;
        this.raton = raton; lineas = (Canvas)v.FindName("lineas");
        // En este orden las líneas hacia el dibujo no se cruzan.
        Crear(v, 4, Idioma.T("Central", "Middle"), "Central", Idioma.T("Clic central", "Middle click"));
        Crear(v, 6, Idioma.T("Lateral adelante", "Forward side"), "Adelante", Idioma.T("Ir adelante", "Go forward"));
        Crear(v, 5, Idioma.T("Lateral atrás", "Back side"), "Atras", Idioma.T("Ir atrás", "Go back"));
        lineas.LayoutUpdated += delegate { if (lineas.IsVisible) Unir(); };
        Pintar();
    }

    void Crear(Window v, int vk, string texto, string nombre, string siempre)
    {
        Fila f = new Fila { Vk = vk, Siempre = siempre };
        f.Normal = new RadioButton { Content = "Normal", GroupName = "boton" + vk, Width = 82 };
        f.Combinacion = new RadioButton { Content = Idioma.T("Combinación", "Key combo"), GroupName = "boton" + vk, Width = 110 };
        f.Teclas = new Button { Style = (Style)v.FindResource("ancho") };
        v.RegisterName("normal" + nombre, f.Normal);
        v.RegisterName("combinacion" + nombre, f.Combinacion);
        v.RegisterName("teclas" + nombre, f.Teclas);

        f.Normal.Checked += delegate
        {
            if (pintando) return;
            capturador.Cancelar();
            if (ajustes.Atajos.RemoveAll(delegate(Atajo a) { return Es(a, vk); }) > 0) guardar(texto + Idioma.T(": normal", ": normal"));
            Pintar();
        };
        f.Combinacion.Checked += delegate { if (!pintando) Elegir(f, texto); };
        f.Teclas.Click += delegate { Elegir(f, texto); };

        DockPanel d = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
        d.Children.Add(new TextBlock { Text = texto, Width = 112, VerticalAlignment = VerticalAlignment.Center });
        d.Children.Add(f.Normal); d.Children.Add(f.Combinacion); d.Children.Add(f.Teclas);
        ((Panel)v.FindName("botonesRaton")).Children.Add(d);
        f.Linea = new Polyline { StrokeThickness = 1.5, StrokeLineJoin = PenLineJoin.Round };
        f.Punto = new Ellipse { Width = 9, Height = 9 };
        lineas.Children.Add(f.Linea); lineas.Children.Add(f.Punto);
        filas.Add(f);
    }

    // Une cada fila con su botón en el dibujo.
    void Unir()
    {
        foreach (Fila f in filas)
        {
            Point a = f.Teclas.TranslatePoint(new Point(f.Teclas.ActualWidth, f.Teclas.ActualHeight / 2), lineas);
            Point b = raton.TranslatePoint(DibujoRaton.Anclas[f.Vk], lineas);
            PointCollection p = f.Linea.Points;
            if (p.Count == 3 && (p[0] - a).Length < 0.5 && (p[2] - b).Length < 0.5) continue;   // sin cambios
            f.Linea.Points = new PointCollection { a, new Point(a.X + 14, a.Y), b };
            Canvas.SetLeft(f.Punto, b.X - 4.5); Canvas.SetTop(f.Punto, b.Y - 4.5);
        }
    }

    static bool Es(Atajo a, int vk) { return a.Cuando.Vk == vk && a.Cuando.Mods == Mods.Ninguno; }

    void Elegir(Fila f, string texto)
    {
        f.Teclas.IsEnabled = true;
        capturador.Capturar(f.Teclas, true, delegate(Combo c)
        {
            ajustes.Atajos.RemoveAll(delegate(Atajo a) { return Es(a, f.Vk); });
            ajustes.Atajos.Add(new Atajo { Cuando = new Combo { Vk = f.Vk }, Accion = Accion.Teclas, Teclas = c });
            guardar(texto + ": " + c);
        }, Pintar);
    }

    // Si se cancela sin elegir nada, el botón vuelve a «Normal».
    public void Pintar()
    {
        pintando = true;
        foreach (Fila f in filas)
        {
            Atajo a = ajustes.Atajos.Find(delegate(Atajo x) { return Es(x, f.Vk); });
            f.Normal.IsChecked = a == null;
            f.Combinacion.IsChecked = a != null;
            f.Teclas.IsEnabled = a != null;
            f.Teclas.Content = f.Teclas.ToolTip = a == null ? f.Siempre : a.Que();
            f.Linea.Stroke = f.Punto.Fill = a == null ? Suave : Dibujo.Acento;
        }
        pintando = false;
    }
}
