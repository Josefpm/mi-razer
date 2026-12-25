// Pestaña del ratón: niveles de DPI, frecuencia de sondeo y luz del logo.
using System;
using System.Windows;
using System.Windows.Controls;

public class PanelRaton
{
    readonly Window v;
    readonly Cola cola;
    readonly Luz luz;
    readonly Slider dpi, brillo;
    readonly Panel niveles;
    byte[] datos;                        // niveles tal como los guarda el ratón
    int activo;                          // posición del nivel activo, desde 0
    byte r = 0, g = 255, b = 0;          // el LED de este modelo es verde
    bool cargando;

    public PanelRaton(Window ventana, Cola cola, Luz luz)
    {
        v = ventana; this.cola = cola; this.luz = luz;
        dpi = B<Slider>("dpi"); brillo = B<Slider>("ratonBrillo"); niveles = B<Panel>("niveles");

        LeerLuz();
        LeerDpi();
        dpi.ValueChanged += delegate { if (!cargando) { PonerValor((int)dpi.Value); GuardarNiveles(); } };
        foreach (int hz in new[] { 125, 500, 1000 })
        {
            int valor = hz;
            B<RadioButton>("hz" + hz).Checked += delegate { if (!cargando) cola.Poner("hz", delegate { Dispositivo.Raton.PonerHz(valor); }); };
        }
        foreach (string n in new[] { "ratonFijo", "ratonRespira", "ratonApagado" })
            B<RadioButton>(n).Checked += delegate { if (!cargando) CambiarLuz(); };
        brillo.ValueChanged += delegate
        {
            if (cargando) return;
            byte nivel = (byte)Math.Round(brillo.Value * 2.55);
            cola.Poner("ratonBrillo", delegate { Dispositivo.Raton.PonerBrillo(nivel); });
            Pintar();
        };
        // El DPI también se cambia con los botones del ratón: se relee al volver a la ventana.
        v.Activated += delegate { if (!cola.Pendiente) LeerDpi(); };
        Pintar();
    }

    T B<T>(string nombre) { return (T)v.FindName(nombre); }

    void LeerLuz()
    {
        cargando = true;
        try
        {
            byte[] e = Dispositivo.Raton.LeerEfecto();
            if (e[3] >= 1 && (e[4] | e[5] | e[6]) != 0) { r = e[4]; g = e[5]; b = e[6]; }
            string n = e[0] == 0 ? "ratonApagado" : e[0] == 1 ? "ratonFijo" : e[0] == 2 ? "ratonRespira" : null;
            if (n != null) B<RadioButton>(n).IsChecked = true;
            brillo.Value = Math.Round(Dispositivo.Raton.LeerBrillo() / 2.55);
            RadioButton h = B<object>("hz" + Dispositivo.Raton.LeerHz()) as RadioButton;
            if (h != null) h.IsChecked = true;
        }
        catch (Exception ex) { cola.Avisar(ex.Message, false); }
        cargando = false;
    }

    void LeerDpi()
    {
        cargando = true;
        try
        {
            datos = Dispositivo.Raton.LeerNiveles();
            int actual = Dispositivo.Raton.LeerDpi();
            activo = 0;
            for (int i = 0; i < datos[2]; i++) if (datos[3 + i * 7] == datos[1]) activo = i;
            if (Valor(activo) != actual)
                for (int i = 0; i < datos[2]; i++) if (Valor(i) == actual) activo = i;
            if (niveles.Children.Count != datos[2]) CrearNiveles();
            ((RadioButton)niveles.Children[activo]).IsChecked = true;
            dpi.Value = actual;
            Pintar();
        }
        catch (Exception ex) { datos = null; cola.Avisar(ex.Message, false); }
        B<UIElement>("zonaDpi").IsEnabled = datos != null;
        cargando = false;
    }

    void CrearNiveles()
    {
        niveles.Children.Clear();
        for (int i = 0; i < datos[2]; i++)
        {
            int n = i;
            RadioButton nivel = new RadioButton { GroupName = "niveles" };
            nivel.Checked += delegate
            {
                if (cargando) return;
                activo = n;
                cargando = true; dpi.Value = Valor(n); cargando = false;
                GuardarNiveles();
            };
            niveles.Children.Add(nivel);
        }
    }

    int Valor(int i) { return datos[4 + i * 7] << 8 | datos[5 + i * 7]; }

    void PonerValor(int valor)
    {
        int p = 4 + activo * 7;
        datos[p] = datos[p + 2] = (byte)(valor >> 8);
        datos[p + 1] = datos[p + 3] = (byte)valor;
    }

    void GuardarNiveles()
    {
        datos[1] = datos[3 + activo * 7];
        byte[] copia = (byte[])datos.Clone();
        int valor = Valor(activo);
        cola.Poner("dpi", delegate { Dispositivo.Raton.PonerNiveles(copia); Dispositivo.Raton.PonerDpi(valor); });
        Pintar();
    }

    void CambiarLuz()
    {
        bool fijo = B<RadioButton>("ratonFijo").IsChecked == true, respira = B<RadioButton>("ratonRespira").IsChecked == true;
        cola.Poner("ratonEfecto", delegate
        {
            if (fijo) Dispositivo.Raton.Fijo(r, g, b);
            else if (respira) Dispositivo.Raton.Respiracion(r, g, b);
            else Dispositivo.Raton.Apagado();
        });
        Pintar();
    }

    void Pintar()
    {
        if (datos != null)
        {
            for (int i = 0; i < niveles.Children.Count; i++) ((RadioButton)niveles.Children[i]).Content = Valor(i).ToString();
            B<TextBlock>("textoDpi").Text = dpi.Value + " DPI";
        }
        B<TextBlock>("textoRatonBrillo").Text = Math.Round(brillo.Value) + " %";
        brillo.IsEnabled = B<RadioButton>("ratonApagado").IsChecked != true;
        System.Windows.Media.Color c = System.Windows.Media.Color.FromRgb(r, g, b);
        luz.Poner(B<RadioButton>("ratonFijo").IsChecked == true ? "fijo" : B<RadioButton>("ratonRespira").IsChecked == true ? "respira" : "apagado", c, c, brillo.Value / 100);
    }
}
