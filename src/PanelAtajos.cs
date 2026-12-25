// Pestañas de atajos de teclado y de ratón: crear, editar y quitar.
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

public class PanelAtajos
{
    static readonly string Pista = Idioma.T("Haz clic aquí y pulsa las teclas", "Click here and press the keys");

    readonly Window v;
    readonly Ajustes ajustes;
    readonly Motor motor;
    readonly Capturador capturador;
    readonly Action<string, bool> avisar;
    readonly Action alCambiar;
    readonly Button botonCuando, botonTeclas;
    readonly RadioButton[] multimedia = new RadioButton[Atajo.MultimediaVk.Length];
    Combo? cuando, teclas;
    readonly List<Paso> pasos = new List<Paso>();
    Atajo editando;
    bool raton;                          // qué pestaña se ve

    public PanelAtajos(Window ventana, Ajustes ajustes, Motor motor, Capturador capturador, Action<string, bool> avisar, Action alCambiar)
    {
        v = ventana; this.ajustes = ajustes; this.motor = motor; this.capturador = capturador; this.avisar = avisar; this.alCambiar = alCambiar;
        botonCuando = B<Button>("atajoCuando"); botonTeclas = B<Button>("atajoTeclas");

        motor.AlFallar = delegate(string s) { v.Dispatcher.BeginInvoke(new Action(delegate { avisar(s, false); })); };
        botonCuando.Click += delegate { capturador.Capturar(botonCuando, false, Elegida, Textos); };
        botonTeclas.Click += delegate { capturador.Capturar(botonTeclas, true, delegate(Combo c) { teclas = c; }, Textos); };
        foreach (string n in new[] { "hacerTeclas", "hacerAbrir", "hacerMultimedia", "hacerMacro", "hacerNada" })
            B<RadioButton>(n).Checked += delegate { Zonas(); };
        for (int i = 0; i < multimedia.Length; i++)
        {
            multimedia[i] = new RadioButton { Content = Atajo.MultimediaNombre[i], GroupName = "multimedia", IsChecked = i == 0, Margin = new Thickness(0, 0, 0, 6), FontSize = 12.5 };
            B<Panel>("zonaMultimedia").Children.Add(multimedia[i]);
        }
        B<Button>("buscar").Click += delegate
        {
            var d = new Microsoft.Win32.OpenFileDialog { Title = Idioma.T("Elige qué abrir", "Choose what to open"), Filter = Idioma.T("Programas y accesos directos|*.exe;*.lnk;*.url|Todos los archivos|*.*", "Programs and shortcuts|*.exe;*.lnk;*.url|All files|*.*"), DereferenceLinks = false };
            if (d.ShowDialog(v) == true) B<TextBox>("ruta").Text = d.FileName;
        };
        B<Button>("grabar").Click += delegate
        {
            capturador.Grabar(B<Button>("grabar"), delegate(Combo c) { AnadirPaso(new Paso { Teclas = c }); },
                delegate { B<Button>("grabar").Content = Idioma.T("Grabar teclas", "Record keys"); });
        };
        B<Button>("anadirTexto").Click += delegate
        {
            string t = B<TextBox>("textoMacro").Text;
            if (t == "") { avisar(Idioma.T("Escribe primero el texto.", "Type the text first."), false); return; }
            AnadirPaso(new Paso { Texto = t }); B<TextBox>("textoMacro").Text = "";
        };
        B<Button>("anadirPausa").Click += delegate
        {
            int ms;
            if (!int.TryParse(B<TextBox>("pausaMacro").Text, out ms) || ms < 1 || ms > Paso.PausaMaxima)
            { avisar(Idioma.T("La pausa va de 1 a ", "Pauses go from 1 to ") + Paso.PausaMaxima + Idioma.T(" milisegundos (1000 = 1 segundo).", " milliseconds (1000 = 1 second)."), false); return; }
            AnadirPaso(new Paso { Pausa = ms });
        };
        B<Button>("anadir").Click += delegate { Anadir(); };
        Textos(); Zonas(); Pasos(); Lista();
        motor.Poner(ajustes.Atajos);
    }

    T B<T>(string nombre) { return (T)v.FindName(nombre); }
    bool Marcado(string nombre) { return B<RadioButton>(nombre).IsChecked == true; }

    public void Modo(bool deRaton)
    {
        capturador.Cancelar();
        if (raton != deRaton) { raton = deRaton; if (editando != null) avisar("", true); Limpiar(); }
        B<UIElement>("cajaTeclado").Visibility = Ver(!raton);
        B<UIElement>("cajaRaton").Visibility = Ver(raton);
        Textos(); Lista();
    }

    void Elegida(Combo c)
    {
        if (c.EsRaton == raton) cuando = c;
        else avisar(raton ? Idioma.T("Eso es una tecla: ponla en «Atajos teclado».", "That is a key: set it in “Keyboard shortcuts”.") : Idioma.T("Eso es un botón del ratón: ponlo en «Atajos ratón».", "That is a mouse button: set it in “Mouse shortcuts”."), false);
    }

    void Textos()
    {
        botonCuando.Content = cuando == null ? (raton ? Idioma.T("Haz clic aquí y pulsa el botón", "Click here and press the button") : Pista) : cuando.Value.ToString();
        botonTeclas.Content = teclas == null ? Pista : teclas.Value.ToString();
    }

    void Zonas()
    {
        capturador.Cancelar();
        botonTeclas.Visibility = Ver(Marcado("hacerTeclas"));
        B<UIElement>("zonaAbrir").Visibility = Ver(Marcado("hacerAbrir"));
        B<UIElement>("zonaMultimedia").Visibility = Ver(Marcado("hacerMultimedia"));
        B<UIElement>("zonaMacro").Visibility = Ver(Marcado("hacerMacro"));
    }

    void AnadirPaso(Paso p) { pasos.Add(p); Pasos(); B<ScrollViewer>("verPasos").ScrollToEnd(); }

    void Pasos()
    {
        Panel lista = B<Panel>("pasosMacro");
        lista.Children.Clear();
        B<UIElement>("sinPasos").Visibility = Ver(pasos.Count == 0);
        foreach (Paso x in pasos)
        {
            Paso p = x;
            Button b = new Button { Content = p + "  ×", ToolTip = Idioma.T("Quitar este paso", "Remove this step"), Style = (Style)v.FindResource("otro"), Margin = new Thickness(-6, 0, 12, 6), MaxWidth = 440 };
            b.Click += delegate { capturador.Cancelar(); pasos.Remove(p); Pasos(); };
            lista.Children.Add(b);
        }
    }

    // Deja el formulario vacío.
    void Limpiar()
    {
        editando = null; cuando = null; teclas = null; pasos.Clear();
        B<TextBox>("ruta").Text = B<TextBox>("textoMacro").Text = "";
        B<Button>("anadir").Content = Idioma.T("Añadir atajo", "Add shortcut");
        Textos(); Pasos();
    }

    void Editar(Atajo a)
    {
        capturador.Cancelar();
        Limpiar();
        editando = a; cuando = a.Cuando;
        B<RadioButton>("hacer" + a.Accion).IsChecked = true;
        if (a.Accion == Accion.Teclas) teclas = a.Teclas;
        else if (a.Accion == Accion.Abrir) B<TextBox>("ruta").Text = a.Ruta;
        else if (a.Accion == Accion.Multimedia) multimedia[Array.IndexOf(Atajo.MultimediaVk, a.Teclas.Vk)].IsChecked = true;
        else if (a.Accion == Accion.Macro)
        {
            pasos.AddRange(a.Macro.Pasos);
            B<RadioButton>(a.Macro.Repetir ? "macroRepetir" : "macroUna").IsChecked = true;
        }
        B<Button>("anadir").Content = Idioma.T("Guardar cambios", "Save changes");
        Textos(); Pasos();
        avisar(Idioma.T("Editando: ", "Editing: ") + a.Cuando, true);
    }

    static Visibility Ver(bool si) { return si ? Visibility.Visible : Visibility.Collapsed; }

    void Anadir()
    {
        capturador.Cancelar();
        if (cuando == null) { avisar(Idioma.T("Elige primero la tecla o el botón que quieres cambiar.", "First choose the key or button you want to change."), false); return; }
        Atajo a = new Atajo { Cuando = cuando.Value };
        if (Marcado("hacerTeclas"))
        {
            if (teclas == null) { avisar(Idioma.T("Elige qué teclas se pulsarán.", "Choose which keys will be pressed."), false); return; }
            a.Accion = Accion.Teclas; a.Teclas = teclas.Value;
        }
        else if (Marcado("hacerAbrir"))
        {
            a.Accion = Accion.Abrir; a.Ruta = B<TextBox>("ruta").Text.Trim().Trim('"');
            if (a.Ruta == "") { avisar(Idioma.T("Escribe una web o elige un programa.", "Type a web address or choose a program."), false); return; }
        }
        else if (Marcado("hacerMultimedia"))
        {
            a.Accion = Accion.Multimedia;
            for (int i = 0; i < multimedia.Length; i++) if (multimedia[i].IsChecked == true) a.Teclas = new Combo { Vk = Atajo.MultimediaVk[i] };
        }
        else if (Marcado("hacerMacro"))
        {
            if (pasos.Count == 0) { avisar(Idioma.T("Añade al menos un paso a la macro.", "Add at least one step to the macro."), false); return; }
            a.Accion = Accion.Macro; a.Macro = new Macro { Repetir = Marcado("macroRepetir") };
            a.Macro.Pasos.AddRange(pasos);
        }
        else a.Accion = Accion.Nada;

        // El editado conserva su sitio en la lista; otro con la misma tecla se sustituye.
        bool cambio = editando != null;
        int sitio = ajustes.Atajos.IndexOf(editando);
        if (sitio >= 0) ajustes.Atajos[sitio] = a; else ajustes.Atajos.Add(a);
        ajustes.Atajos.RemoveAll(delegate(Atajo x) { return x != a && x.Cuando.Vk == a.Cuando.Vk && x.Cuando.Mods == a.Cuando.Mods; });
        Limpiar();
        Guardar((cambio ? Idioma.T("Atajo cambiado: ", "Shortcut changed: ") : Idioma.T("Atajo añadido: ", "Shortcut added: ")) + a.Cuando);
    }

    public void Guardar(string mensaje)
    {
        motor.Poner(ajustes.Atajos);
        avisar(mensaje, true);
        ajustes.Guardar(avisar);
        Lista();
        alCambiar();
    }

    void Lista()
    {
        Panel p = B<Panel>("lista");
        p.Children.Clear();
        B<UIElement>("sinAtajos").Visibility = Ver(!ajustes.Atajos.Exists(delegate(Atajo x) { return x.Cuando.EsRaton == raton; }));
        foreach (Atajo x in ajustes.Atajos)
        {
            if (x.Cuando.EsRaton != raton) continue;
            Atajo a = x;
            DockPanel fila = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
            Button quitar = new Button { Content = Idioma.T("Quitar", "Remove"), Style = (Style)v.FindResource("otro") };
            quitar.Click += delegate { if (editando == a) Limpiar(); ajustes.Atajos.Remove(a); Guardar(Idioma.T("Atajo quitado: ", "Shortcut removed: ") + a.Cuando); };
            DockPanel.SetDock(quitar, Dock.Right);
            fila.Children.Add(quitar);
            Button editar = new Button { Content = Idioma.T("Editar", "Edit"), Style = (Style)v.FindResource("otro") };
            editar.Click += delegate { Editar(a); };
            DockPanel.SetDock(editar, Dock.Right);
            fila.Children.Add(editar);
            TextBlock t = new TextBlock { VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, ToolTip = a.Que() };
            t.Inlines.Add(a.Cuando + "  →  ");
            t.Inlines.Add(new System.Windows.Documents.Run(a.Que()) { Foreground = new SolidColorBrush(Color.FromRgb(0x9A, 0xA3, 0xAD)) });
            fila.Children.Add(t);
            p.Children.Add(fila);
        }
    }
}
