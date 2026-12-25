// Ventana de la app. Cada cambio se aplica al momento y lo recuerda el propio dispositivo.
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;

public class App
{
    static readonly string[] Paleta = {
        "#FF0000", "#FF5000", "#FFB400", "#50FF00", "#00FF64",
        "#00E6FF", "#0050FF", "#8200FF", "#FF00A0", "#FFFFFF" };

    public readonly Window Ventana;
    readonly Cola cola;
    readonly RadioButton fijo, respira, dos, arcoiris, apagado;
    readonly Slider brillo;
    readonly TextBlock estado, textoBrillo;
    Color color1 = Color.FromRgb(0, 230, 255), color2 = Color.FromRgb(255, 0, 160);
    bool cargando = true;

    readonly Ajustes ajustes;
    readonly Motor motor = new Motor();
    readonly DispatcherTimer vigilar = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
    readonly DibujoTeclado teclado = new DibujoTeclado(), miniTeclado = new DibujoTeclado();
    readonly DibujoRaton raton = new DibujoRaton(), miniRaton = new DibujoRaton();
    Color? temporal;                     // color de aviso puesto ahora mismo
    bool avisado, terminado;

    public bool OcultarAlCerrar, Saliendo;
    public Action AlOcultar = delegate { };

    public App()
    {
        Ventana = (Window)XamlReader.Parse(Idioma.Elegir(Xaml));
        Ventana.MaxHeight = SystemParameters.WorkArea.Height;
        fijo = B<RadioButton>("fijo"); respira = B<RadioButton>("respira"); dos = B<RadioButton>("dos");
        arcoiris = B<RadioButton>("arcoiris"); apagado = B<RadioButton>("apagado");
        brillo = B<Slider>("brillo"); estado = B<TextBlock>("estado"); textoBrillo = B<TextBlock>("textoBrillo");

        B<Viewbox>("dibujoTeclado").Child = teclado.Lienzo; B<Viewbox>("miniTeclado").Child = miniTeclado.Lienzo;
        B<Viewbox>("dibujoRaton").Child = raton.Lienzo; B<Viewbox>("miniRaton").Child = miniRaton.Lienzo;

        Rotulo.Poner(B<Panel>("nombreTeclado"), 18, HorizontalAlignment.Left, "CYNOSA", "LITE");
        Rotulo.Poner(B<Panel>("nombreMiniTeclado"), 13, HorizontalAlignment.Center, "CYNOSA LITE");
        Rotulo.Poner(B<Panel>("nombreRaton"), 17, HorizontalAlignment.Center, "DEATHADDER", "ESSENTIAL");
        Rotulo.Poner(B<Panel>("nombreMiniRaton"), 15, HorizontalAlignment.Right, "DEATHADDER", "ESSENTIAL");

        cola = new Cola(Estado);
        Estado(Idioma.T("Conectado", "Connected"), true);
        Leer();
        CrearPaleta(B<Panel>("paleta1"), delegate { return color1; }, delegate(Color c) { color1 = c; CambiarEfecto(); });
        CrearPaleta(B<Panel>("paleta2"), delegate { return color2; }, delegate(Color c) { color2 = c; CambiarEfecto(); });
        foreach (RadioButton b in new[] { fijo, respira, dos, arcoiris, apagado })
            b.Checked += delegate { CambiarEfecto(); };
        brillo.ValueChanged += delegate
        {
            byte nivel = (byte)Math.Round(brillo.Value * 2.55);
            cola.Poner("brillo", delegate { Dispositivo.Teclado.PonerBrillo(nivel); });
            Pintar();
        };
        new PanelRaton(Ventana, cola, raton.Luz);
        ajustes = Ajustes.Leer(Estado);
        Capturador capturador = new Capturador(Ventana, motor);
        PanelBotones botones = null;
        PanelAtajos atajos = new PanelAtajos(Ventana, ajustes, motor, capturador, Estado, delegate { botones.Pintar(); Resaltar(); });
        botones = new PanelBotones(Ventana, ajustes, capturador, raton.Lienzo, atajos.Guardar);
        Resaltar();
        foreach (string n in Pestanas)
            B<RadioButton>("ver" + n).Checked += delegate
            {
                capturador.Cancelar();
                if (Marcada("AtajosTeclado") || Marcada("AtajosRaton")) atajos.Modo(Marcada("AtajosRaton"));
                Mostrar();
            };
        PrepararAvisos();
        PrepararInicio();
        Ventana.Closing += delegate(object o, System.ComponentModel.CancelEventArgs e)
        {
            if (!OcultarAlCerrar || Saliendo) { Terminar(); return; }
            e.Cancel = true;             // sigue junto al reloj
            Ventana.Hide();
            if (!avisado) { avisado = true; AlOcultar(); }
        };
        cargando = false;
        Pintar();
    }

    static readonly string[] Pestanas = { "Teclado", "Raton", "AtajosTeclado", "AtajosRaton", "Otros" };

    bool Marcada(string pestana) { return B<RadioButton>("ver" + pestana).IsChecked == true; }

    T B<T>(string nombre) { return (T)Ventana.FindName(nombre); }

    // Guarda lo pendiente, suelta los atajos y devuelve al teclado su luz.
    public void Terminar()
    {
        if (terminado) return;
        terminado = true;
        vigilar.Stop();
        if (temporal != null) cola.Poner("aviso", delegate { Dispositivo.Teclado.Restaurar(); });
        cola.Terminar();
        motor.Terminar();
    }

    public void Pausar(bool si) { motor.Pausar(si); }

    void Resaltar()
    {
        List<int> vks = new List<int>();
        foreach (Atajo a in ajustes.Atajos) vks.Add(a.Cuando.Vk);
        miniTeclado.Resaltar(vks); miniRaton.Resaltar(vks); raton.Resaltar(vks);
    }

    // ---------- Color con Bloq Mayús y Bloq Num ----------

    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern short GetKeyState(int vk);

    static bool Activada(int vk) { return (GetKeyState(vk) & 1) != 0; }

    void PrepararAvisos()
    {
        CheckBox mayus = B<CheckBox>("avisoMayus"), num = B<CheckBox>("avisoNum");
        RadioButton alDesactivar = B<RadioButton>("numDesactivar");
        mayus.IsChecked = ajustes.AvisoMayus; num.IsChecked = ajustes.AvisoNum;
        (ajustes.NumAlDesactivar ? alDesactivar : B<RadioButton>("numActivar")).IsChecked = true;
        CrearPaleta(B<Panel>("paleta3"), delegate { return ajustes.ColorMayus; }, delegate(Color c) { ajustes.ColorMayus = c; ajustes.Guardar(Estado); });
        CrearPaleta(B<Panel>("paleta4"), delegate { return ajustes.ColorNum; }, delegate(Color c) { ajustes.ColorNum = c; ajustes.Guardar(Estado); });
        Action ver = delegate
        {
            B<UIElement>("paleta3").Visibility = ajustes.AvisoMayus ? Visibility.Visible : Visibility.Collapsed;
            B<UIElement>("zonaNum").Visibility = ajustes.AvisoNum ? Visibility.Visible : Visibility.Collapsed;
            vigilar.IsEnabled = Ventana.IsVisible || ajustes.AvisoMayus || ajustes.AvisoNum;
        };
        RoutedEventHandler cambio = delegate
        {
            ajustes.AvisoMayus = mayus.IsChecked == true; ajustes.AvisoNum = num.IsChecked == true;
            ajustes.NumAlDesactivar = alDesactivar.IsChecked == true;
            ajustes.Guardar(Estado);
            Vigilar(); ver();
        };
        mayus.Checked += cambio; mayus.Unchecked += cambio; num.Checked += cambio; num.Unchecked += cambio;
        alDesactivar.Checked += cambio; alDesactivar.Unchecked += cambio;
        vigilar.Tick += delegate { Vigilar(); };
        Ventana.IsVisibleChanged += delegate { if (!terminado) ver(); };
        ver();
    }

    // Si coinciden los dos avisos, manda Bloq Mayús.
    void Vigilar()
    {
        bool mayus = Activada(0x14), num = Activada(0x90);
        if (Ventana.IsVisible) { teclado.Led(0x14, mayus); teclado.Led(0x90, num); teclado.Led(0x91, Activada(0x91)); }
        Color? c = null;
        if (ajustes.AvisoMayus && mayus) c = ajustes.ColorMayus;
        else if (ajustes.AvisoNum && num != ajustes.NumAlDesactivar) c = ajustes.ColorNum;
        teclado.Luz.Temporal(c);
        if (Nullable.Equals(c, temporal)) return;
        temporal = c;
        cola.Poner("aviso", delegate
        {
            if (c != null) Dispositivo.Teclado.ColorTemporal(c.Value.R, c.Value.G, c.Value.B); else Dispositivo.Teclado.Restaurar();
        });
    }
    void PrepararInicio()
    {
        CheckBox inicio = B<CheckBox>("conWindows");
        try
        {
            inicio.IsChecked = Ajustes.ConWindows;
            if (inicio.IsChecked == true) Ajustes.ConWindows = true;   // por si el programa ha cambiado de carpeta
        }
        catch (Exception ex) { Estado(ex.Message, false); }
        RoutedEventHandler cambio = delegate
        {
            try { Ajustes.ConWindows = inicio.IsChecked == true; Estado(inicio.IsChecked == true ? Idioma.T("Se iniciará con Windows", "It will start with Windows") : Idioma.T("Ya no se iniciará con Windows", "It will no longer start with Windows"), true); }
            catch (Exception ex) { Estado(Idioma.T("No puedo cambiar el inicio con Windows: ", "I can't change the start with Windows setting: ") + ex.Message, false); }
        };
        inicio.Checked += cambio; inicio.Unchecked += cambio;
    }

    // La ventana arranca mostrando lo que el teclado tiene puesto.
    void Leer()
    {
        try
        {
            byte[] e = Dispositivo.Teclado.LeerEfecto();
            brillo.Value = Math.Round(Dispositivo.Teclado.LeerBrillo() / 2.55);
            if (e[3] >= 1) color1 = Color.FromRgb(e[4], e[5], e[6]);
            if (e[3] >= 2) color2 = Color.FromRgb(e[7], e[8], e[9]);
            RadioButton b = e[0] == 0 ? apagado : e[0] == 1 ? fijo : e[0] == 3 ? arcoiris
                : e[0] == 2 ? (e[3] == 2 ? dos : respira) : null;
            if (b != null) b.IsChecked = true;
        }
        catch (Exception ex) { Estado(ex.Message, false); }
    }

    void CrearPaleta(Panel panel, Func<Color> actual, Action<Color> elegir)
    {
        Style estilo = (Style)Ventana.FindResource("muestra");
        foreach (string hex in Paleta)
        {
            Color c = (Color)ColorConverter.ConvertFromString(hex);
            RadioButton m = new RadioButton { Style = estilo, Background = new SolidColorBrush(c), IsChecked = c == actual(), ToolTip = hex };
            m.Checked += delegate { elegir(c); };
            panel.Children.Add(m);
        }
        Button otro = new Button { Content = Idioma.T("Otro…", "Other…"), Style = (Style)Ventana.FindResource("otro") };
        otro.Click += delegate
        {
            Color a = actual();
            using (var d = new System.Windows.Forms.ColorDialog { FullOpen = true, Color = System.Drawing.Color.FromArgb(a.R, a.G, a.B) })
            {
                if (d.ShowDialog() != System.Windows.Forms.DialogResult.OK) return;
                foreach (UIElement u in panel.Children) if (u is RadioButton) ((RadioButton)u).IsChecked = false;
                elegir(Color.FromRgb(d.Color.R, d.Color.G, d.Color.B));
            }
        };
        panel.Children.Add(otro);
    }

    void Mostrar()
    {
        bool atajos = Marcada("AtajosTeclado") || Marcada("AtajosRaton");
        foreach (string n in new[] { "Teclado", "Raton", "Atajos", "Otros" })
            B<UIElement>("panel" + n).Visibility = (n == "Atajos" ? atajos : Marcada(n)) ? Visibility.Visible : Visibility.Collapsed;
    }
    void CambiarEfecto()
    {
        if (cargando) return;
        Color a = color1, b = color2;
        bool f = fijo.IsChecked == true, r = respira.IsChecked == true, d = dos.IsChecked == true,
             s = arcoiris.IsChecked == true, n = apagado.IsChecked == true;
        cola.Poner("efecto", delegate
        {
            Dispositivo t = Dispositivo.Teclado;
            if (f) t.Fijo(a.R, a.G, a.B);
            else if (r) t.Respiracion(a.R, a.G, a.B);
            else if (d) t.Respiracion2(a.R, a.G, a.B, b.R, b.G, b.B);
            else if (s) t.Espectro();
            else if (n) t.Apagado();
        });
        temporal = null;                 // el cambio pisa el color de aviso: se volverá a poner si toca
        Pintar();
    }

    void Estado(string texto, bool bien)
    {
        estado.Text = texto;
        estado.Foreground = new SolidColorBrush(bien ? Color.FromRgb(0x9A, 0xA3, 0xAD) : Color.FromRgb(0xFF, 0x8A, 0x7A));
    }

    void Pintar()
    {
        bool usaColor = fijo.IsChecked == true || respira.IsChecked == true || dos.IsChecked == true;
        B<UIElement>("zona1").IsEnabled = usaColor;
        B<UIElement>("zona2").Visibility = dos.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        brillo.IsEnabled = apagado.IsChecked != true;
        textoBrillo.Text = Math.Round(brillo.Value) + " %";

        string efecto = fijo.IsChecked == true ? "fijo" : respira.IsChecked == true ? "respira" : dos.IsChecked == true ? "dos"
            : arcoiris.IsChecked == true ? "arcoiris" : "apagado";
        teclado.Luz.Poner(efecto, color1, color2, brillo.Value / 100);
    }

    const string Xaml = @"
<Window xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
        Title='" + Programa.Nombre + " " + Programa.Version + @"' Width='800' SizeToContent='Height' ResizeMode='CanMinimize' WindowStartupLocation='CenterScreen'
        Background='#16191D' Foreground='#ECEFF2' FontFamily='Segoe UI' FontSize='14' UseLayoutRounding='True'>
  <Window.Resources>
    <Style x:Key='foco'><Setter Property='Control.Template'><Setter.Value><ControlTemplate>
      <Rectangle Margin='-3' Stroke='#ECEFF2' StrokeDashArray='2 2' RadiusX='8' RadiusY='8'/></ControlTemplate></Setter.Value></Setter></Style>
    <Style TargetType='RadioButton'>
      <Setter Property='Foreground' Value='#ECEFF2'/><Setter Property='Cursor' Value='Hand'/>
      <Setter Property='FocusVisualStyle' Value='{StaticResource foco}'/>
      <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='RadioButton'>
        <Border x:Name='f' Background='#23282E' CornerRadius='6' Margin='0,0,6,0' Padding='4,10'>
          <ContentPresenter HorizontalAlignment='Center'/></Border>
        <ControlTemplate.Triggers>
          <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='f' Property='Background' Value='#2E353D'/></Trigger>
          <Trigger Property='IsChecked' Value='True'><Setter TargetName='f' Property='Background' Value='#ECEFF2'/>
            <Setter Property='Foreground' Value='#16191D'/></Trigger>
        </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
    </Style>
    <Style x:Key='muestra' TargetType='RadioButton'>
      <Setter Property='Cursor' Value='Hand'/><Setter Property='FocusVisualStyle' Value='{StaticResource foco}'/>
      <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='RadioButton'>
        <Grid Width='34' Height='34' Margin='0,0,4,0' Background='Transparent'>
          <Ellipse x:Name='aro' Stroke='Transparent' StrokeThickness='2'/>
          <Ellipse Margin='5' Fill='{TemplateBinding Background}'/></Grid>
        <ControlTemplate.Triggers>
          <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='aro' Property='Stroke' Value='#59636E'/></Trigger>
          <Trigger Property='IsChecked' Value='True'><Setter TargetName='aro' Property='Stroke' Value='#ECEFF2'/></Trigger>
        </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
    </Style>
    <Style x:Key='otro' TargetType='Button'>
      <Setter Property='Foreground' Value='#ECEFF2'/><Setter Property='Cursor' Value='Hand'/>
      <Setter Property='FocusVisualStyle' Value='{StaticResource foco}'/>
      <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
        <Border x:Name='f' Background='#23282E' CornerRadius='6' Padding='12,6' VerticalAlignment='Center' Margin='6,0,0,0'><ContentPresenter/></Border>
        <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='f' Property='Background' Value='#2E353D'/></Trigger>
        </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
    </Style>
    <Style x:Key='ancho' TargetType='Button'>
      <Setter Property='Foreground' Value='#ECEFF2'/><Setter Property='Cursor' Value='Hand'/>
      <Setter Property='FocusVisualStyle' Value='{StaticResource foco}'/>
      <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
        <Border x:Name='f' Background='#0C0E10' BorderBrush='#3A424B' BorderThickness='1' CornerRadius='6' Padding='12,10'><ContentPresenter HorizontalAlignment='Center'/></Border>
        <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='f' Property='BorderBrush' Value='#9AA3AD'/></Trigger>
        </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
    </Style>
    <Style TargetType='StackPanel'><Style.Triggers><Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='0.3'/></Trigger></Style.Triggers></Style>
  </Window.Resources>
  <ScrollViewer VerticalScrollBarVisibility='Auto'>
  <StackPanel Margin='24,20,24,20'>
    <UniformGrid Rows='1' Margin='0,0,-6,20'>
      <RadioButton x:Name='verTeclado' GroupName='ver' Content='[[Teclado|Keyboard]]' IsChecked='True'/>
      <RadioButton x:Name='verRaton' GroupName='ver' Content='[[Ratón|Mouse]]'/>
      <RadioButton x:Name='verAtajosTeclado' GroupName='ver' Content='[[Atajos teclado|Keyboard shortcuts]]'/>
      <RadioButton x:Name='verAtajosRaton' GroupName='ver' Content='[[Atajos ratón|Mouse shortcuts]]'/>
      <RadioButton x:Name='verOtros' GroupName='ver' Content='[[Otros ajustes|Other settings]]'/>
    </UniformGrid>
    <StackPanel x:Name='panelTeclado'>
    <StackPanel Orientation='Horizontal' HorizontalAlignment='Center' Margin='0,0,0,20'>
      <Viewbox x:Name='dibujoTeclado' Width='376'/>
      <StackPanel x:Name='nombreTeclado' VerticalAlignment='Center' Margin='36,8,0,0'/>
    </StackPanel>
    <TextBlock Text='[[Efecto|Effect]]' FontWeight='SemiBold' Margin='0,0,0,8'/>
    <UniformGrid Rows='1' Margin='0,0,-6,20'>
      <RadioButton x:Name='fijo' GroupName='efecto' Content='[[Fijo|Static]]'/>
      <RadioButton x:Name='respira' GroupName='efecto' Content='[[Respira|Breathing]]'/>
      <RadioButton x:Name='dos' GroupName='efecto' Content='[[2 colores|2 colours]]'/>
      <RadioButton x:Name='arcoiris' GroupName='efecto' Content='[[Arcoíris|Spectrum]]'/>
      <RadioButton x:Name='apagado' GroupName='efecto' Content='[[Apagado|Off]]'/>
    </UniformGrid>
    <StackPanel x:Name='zona1' Margin='0,0,0,16'>
      <TextBlock Text='[[Color|Colour]]' FontWeight='SemiBold' Margin='0,0,0,6'/>
      <StackPanel x:Name='paleta1' Orientation='Horizontal' Margin='-5,0,0,0'/>
    </StackPanel>
    <StackPanel x:Name='zona2' Margin='0,0,0,18'>
      <TextBlock Text='[[Segundo color|Second colour]]' FontWeight='SemiBold' Margin='0,0,0,6'/>
      <StackPanel x:Name='paleta2' Orientation='Horizontal' Margin='-5,0,0,0'/>
    </StackPanel>
    <DockPanel Margin='0,0,0,8'>
      <TextBlock x:Name='textoBrillo' DockPanel.Dock='Right' Foreground='#9AA3AD'/>
      <TextBlock Text='[[Brillo|Brightness]]' FontWeight='SemiBold'/>
    </DockPanel>
    <Slider x:Name='brillo' Minimum='0' Maximum='100' Value='100' SmallChange='5' LargeChange='10' IsMoveToPointEnabled='True' Margin='-5,0,-5,18'/>
      <CheckBox x:Name='avisoMayus' Content='[[Cambiar de color con Bloq Mayús activado|Change colour while Caps Lock is on]]' Foreground='#ECEFF2' Cursor='Hand' Margin='0,0,0,8'/>
      <StackPanel x:Name='paleta3' Orientation='Horizontal' Margin='-5,0,0,10'/>
      <CheckBox x:Name='avisoNum' Content='[[Cambiar de color con Bloq Num|Change colour with Num Lock]]' Foreground='#ECEFF2' Cursor='Hand' Margin='0,2,0,8'/>
      <DockPanel x:Name='zonaNum' Margin='-5,0,-6,0'>
        <UniformGrid Rows='1' DockPanel.Dock='Right' Width='264'>
          <RadioButton x:Name='numActivar' GroupName='num' Content='[[Al activarlo|When on]]'/>
          <RadioButton x:Name='numDesactivar' GroupName='num' Content='[[Al desactivarlo|When off]]'/>
        </UniformGrid>
        <StackPanel x:Name='paleta4' Orientation='Horizontal'/>
      </DockPanel>
      <Border Height='14'/>
    </StackPanel>
    <Grid x:Name='panelRaton' Visibility='Collapsed'>
    <Grid.ColumnDefinitions><ColumnDefinition/><ColumnDefinition Width='286'/></Grid.ColumnDefinitions>
    <StackPanel Grid.Column='1' Width='240' HorizontalAlignment='Right' VerticalAlignment='Top' Margin='0,4,0,0'>
      <Viewbox x:Name='dibujoRaton'/>
      <StackPanel x:Name='nombreRaton' Margin='0,26,0,8'/>
    </StackPanel>
    <StackPanel>
      <TextBlock Text='[[Botones|Buttons]]' FontWeight='SemiBold' Margin='0,0,0,8'/>
      <StackPanel x:Name='botonesRaton' Margin='0,0,0,14'/>
      <StackPanel x:Name='zonaDpi'>
        <DockPanel Margin='0,0,0,8'>
          <TextBlock x:Name='textoDpi' DockPanel.Dock='Right' Foreground='#9AA3AD'/>
          <TextBlock Text='[[Velocidad (niveles de DPI)|Speed (DPI levels)]]' FontWeight='SemiBold'/>
        </DockPanel>
        <UniformGrid x:Name='niveles' Rows='1' Margin='0,0,-6,10'/>
        <Slider x:Name='dpi' Minimum='200' Maximum='6400' SmallChange='100' LargeChange='100' TickFrequency='100' IsSnapToTickEnabled='True' IsMoveToPointEnabled='True' Margin='-5,0,-5,20'/>
      </StackPanel>
      <TextBlock Text='[[Respuesta (Hz)|Polling rate (Hz)]]' FontWeight='SemiBold' Margin='0,0,0,8'/>
      <UniformGrid Rows='1' Margin='0,0,-6,20'>
        <RadioButton x:Name='hz125' GroupName='hz' Content='125'/>
        <RadioButton x:Name='hz500' GroupName='hz' Content='500'/>
        <RadioButton x:Name='hz1000' GroupName='hz' Content='1000'/>
      </UniformGrid>
      <TextBlock Text='[[Luz del logo|Logo light]]' FontWeight='SemiBold' Margin='0,0,0,8'/>
      <UniformGrid Rows='1' Margin='0,0,-6,20'>
        <RadioButton x:Name='ratonFijo' GroupName='ratonLuz' Content='[[Fija|Static]]'/>
        <RadioButton x:Name='ratonRespira' GroupName='ratonLuz' Content='[[Respira|Breathing]]'/>
        <RadioButton x:Name='ratonApagado' GroupName='ratonLuz' Content='[[Apagada|Off]]'/>
      </UniformGrid>
      <DockPanel Margin='0,0,0,8'>
        <TextBlock x:Name='textoRatonBrillo' DockPanel.Dock='Right' Foreground='#9AA3AD'/>
        <TextBlock Text='[[Brillo|Brightness]]' FontWeight='SemiBold'/>
      </DockPanel>
      <Slider x:Name='ratonBrillo' Minimum='0' Maximum='100' SmallChange='5' LargeChange='10' IsMoveToPointEnabled='True' Margin='-5,0,-5,18'/>
    </StackPanel>
    <Canvas x:Name='lineas' Grid.ColumnSpan='2' IsHitTestVisible='False'/>
    </Grid>
    <StackPanel x:Name='panelAtajos' Visibility='Collapsed'>
      <Grid>
        <Grid.ColumnDefinitions><ColumnDefinition/><ColumnDefinition Width='Auto'/></Grid.ColumnDefinitions>
        <StackPanel VerticalAlignment='Center' Margin='0,0,28,0'>
          <TextBlock Text='[[Cuando pulse|When I press]]' FontWeight='SemiBold' Margin='0,0,0,8'/>
          <Button x:Name='atajoCuando' Style='{StaticResource ancho}'/>
        </StackPanel>
        <StackPanel x:Name='cajaTeclado' Grid.Column='1' Width='400'>
          <Viewbox x:Name='miniTeclado'/>
          <StackPanel x:Name='nombreMiniTeclado' Margin='0,14,0,0'/>
        </StackPanel>
        <StackPanel x:Name='cajaRaton' Grid.Column='1' Orientation='Horizontal' Visibility='Collapsed'>
          <StackPanel x:Name='nombreMiniRaton' VerticalAlignment='Center' Margin='0,8,26,0'/>
          <Viewbox x:Name='miniRaton' Height='180'/>
        </StackPanel>
      </Grid>
      <TextBlock Text='[[Hacer|Do]]' FontWeight='SemiBold' Margin='0,16,0,8'/>
      <UniformGrid Rows='1' Margin='0,0,-6,10'>
        <RadioButton x:Name='hacerTeclas' GroupName='hacer' Content='[[Teclas|Keys]]' IsChecked='True'/>
        <RadioButton x:Name='hacerAbrir' GroupName='hacer' Content='[[Abrir|Open]]'/>
        <RadioButton x:Name='hacerMultimedia' GroupName='hacer' Content='[[Multimedia|Media]]'/>
        <RadioButton x:Name='hacerMacro' GroupName='hacer' Content='Macro'/>
        <RadioButton x:Name='hacerNada' GroupName='hacer' Content='[[Nada|Nothing]]'/>
      </UniformGrid>
      <Button x:Name='atajoTeclas' Style='{StaticResource ancho}'/>
      <DockPanel x:Name='zonaAbrir'>
        <Button x:Name='buscar' DockPanel.Dock='Right' Style='{StaticResource otro}' Content='[[Buscar…|Browse…]]'/>
        <TextBox x:Name='ruta' Background='#0C0E10' Foreground='#ECEFF2' CaretBrush='#ECEFF2' BorderBrush='#3A424B' Padding='8,8' ToolTip='[[Una web (https://…) o la ruta de un programa|A web address (https://…) or the path to a program]]'/>
      </DockPanel>
      <UniformGrid x:Name='zonaMultimedia' Columns='3' Margin='0,0,-6,-6'/>
      <StackPanel x:Name='zonaMacro'>
        <TextBlock x:Name='sinPasos' Text='[[Graba teclas, añade texto o pon pausas. Se harán en este orden.|Record keys, add text or insert pauses. They run in this order.]]' Foreground='#9AA3AD' TextWrapping='Wrap' Margin='0,0,0,8'/>
        <ScrollViewer x:Name='verPasos' MaxHeight='110' VerticalScrollBarVisibility='Auto'><WrapPanel x:Name='pasosMacro'/></ScrollViewer>
        <DockPanel Margin='0,2,0,8'>
          <Button x:Name='grabar' Style='{StaticResource otro}' Content='[[Grabar teclas|Record keys]]' Margin='-6,0,14,0'/>
          <Button x:Name='anadirPausa' DockPanel.Dock='Right' Style='{StaticResource otro}' Content='[[Añadir pausa|Add pause]]'/>
          <TextBlock DockPanel.Dock='Right' Text='ms' VerticalAlignment='Center' Foreground='#9AA3AD' Margin='6,0,0,0'/>
          <TextBox x:Name='pausaMacro' Text='500' Width='62' HorizontalAlignment='Right' Background='#0C0E10' Foreground='#ECEFF2' CaretBrush='#ECEFF2' BorderBrush='#3A424B' Padding='8,6'/>
        </DockPanel>
        <DockPanel Margin='0,0,0,10'>
          <Button x:Name='anadirTexto' DockPanel.Dock='Right' Style='{StaticResource otro}' Content='[[Añadir texto|Add text]]'/>
          <TextBox x:Name='textoMacro' Background='#0C0E10' Foreground='#ECEFF2' CaretBrush='#ECEFF2' BorderBrush='#3A424B' Padding='8,6' ToolTip='[[Texto que escribirá la macro. Se guarda sin cifrar: no pongas contraseñas.|Text the macro will type. It is stored unencrypted: never put passwords here.]]'/>
        </DockPanel>
        <UniformGrid Rows='1' Margin='0,0,-6,0'>
          <RadioButton x:Name='macroUna' GroupName='macro' Content='[[Una vez|Once]]' IsChecked='True'/>
          <RadioButton x:Name='macroRepetir' GroupName='macro' Content='[[Repetir mientras pulso|Repeat while held]]'/>
        </UniformGrid>
      </StackPanel>
      <Button x:Name='anadir' Style='{StaticResource otro}' Content='[[Añadir atajo|Add shortcut]]' HorizontalAlignment='Left' Margin='-6,14,0,20'/>
      <TextBlock Text='[[Tus atajos|Your shortcuts]]' FontWeight='SemiBold' Margin='0,0,0,8'/>
      <TextBlock x:Name='sinAtajos' Text='[[Todavía no hay ninguno.|None yet.]]' Foreground='#9AA3AD' Margin='0,0,0,6'/>
      <ScrollViewer MaxHeight='150' VerticalScrollBarVisibility='Auto'><StackPanel x:Name='lista'/></ScrollViewer>
      <Border Height='14'/>
    </StackPanel>
    <StackPanel x:Name='panelOtros' Visibility='Collapsed'>
      <CheckBox x:Name='conWindows' Content='[[Iniciar con Windows|Start with Windows]]' Foreground='#ECEFF2' FontWeight='SemiBold' Cursor='Hand' Margin='0,4,0,6'/>
      <TextBlock Text='[[La app arranca oculta junto al reloj. Los atajos, las macros y los avisos de color de Bloq Mayús y Bloq Num solo funcionan mientras está en marcha.|The app starts hidden next to the clock. Shortcuts, macros and the Caps Lock and Num Lock colour alerts only work while it is running.]]' Foreground='#9AA3AD' TextWrapping='Wrap' Margin='21,0,0,20'/>
    </StackPanel>
    <TextBlock x:Name='estado' FontSize='12' TextWrapping='Wrap'/>
  </StackPanel>
  </ScrollViewer>
</Window>";
}
