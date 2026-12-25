// Arranque, icono junto al reloj y ajustes guardados en "ajustes.txt", al lado del programa.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using Forms = System.Windows.Forms;
using Gdi = System.Drawing;

// Nombre que usa Windows al anclarla. No puede acabar en la versión: tomaría ".3" por una extensión y la recortaría.
[assembly: AssemblyTitle(Programa.Nombre + " " + Programa.Version + Programa.Coletilla)]
[assembly: AssemblyProduct(Programa.Nombre)]
[assembly: AssemblyVersion(Programa.Version)]

public class Ajustes
{
    public readonly List<Atajo> Atajos = new List<Atajo>();
    public bool AvisoMayus;
    public Color ColorMayus = Color.FromRgb(255, 0, 0);
    public bool AvisoNum, NumAlDesactivar;
    public Color ColorNum = Color.FromRgb(255, 180, 0);

    static string Archivo { get { return Path.Combine(Path.GetDirectoryName(typeof(Ajustes).Assembly.Location), "ajustes.txt"); } }

    public static Ajustes Leer(Action<string, bool> avisar)
    {
        Ajustes a = new Ajustes();
        try
        {
            if (!File.Exists(Archivo)) return a;
            foreach (string linea in File.ReadAllLines(Archivo))
            {
                string[] p = linea.Split('\t');
                try
                {
                    if (p[0] == "atajo") a.Atajos.Add(Atajo.Leer(p));
                    else if (p[0] == "mayus") { a.ColorMayus = (Color)ColorConverter.ConvertFromString(p[2]); a.AvisoMayus = p[1] == "1"; }
                    else if (p[0] == "num") { a.ColorNum = (Color)ColorConverter.ConvertFromString(p[2]); a.NumAlDesactivar = p[3] == "1"; a.AvisoNum = p[1] == "1"; }
                }
                catch (Exception) { avisar(Idioma.T("No entiendo esta línea de ajustes.txt: ", "I don't understand this line in ajustes.txt: ") + linea, false); }
            }
        }
        catch (Exception ex) { avisar(Idioma.T("No puedo leer los ajustes: ", "I can't read the settings: ") + ex.Message, false); }
        return a;
    }

    public void Guardar(Action<string, bool> avisar)
    {
        StringBuilder s = new StringBuilder();
        s.AppendLine("mayus\t" + (AvisoMayus ? 1 : 0) + "\t" + ColorMayus);
        s.AppendLine("num\t" + (AvisoNum ? 1 : 0) + "\t" + ColorNum + "\t" + (NumAlDesactivar ? 1 : 0));
        foreach (Atajo a in Atajos) s.AppendLine(a.Guardar());
        try { File.WriteAllText(Archivo, s.ToString(), Encoding.UTF8); }
        catch (Exception ex) { avisar(Idioma.T("No puedo guardar los ajustes: ", "I can't save the settings: ") + ex.Message, false); }
    }

    // ---------- Inicio con Windows ----------

    const string Clave = @"Software\Microsoft\Windows\CurrentVersion\Run", Nombre = "MiRazer", NombreViejo = "LuzCynosa";

    public static bool ConWindows
    {
        get { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(Clave)) return k != null && (k.GetValue(Nombre) ?? k.GetValue(NombreViejo)) != null; }
        set
        {
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(Clave))
            {
                k.DeleteValue(NombreViejo, false);   // la app se llamaba Luz Cynosa
                if (value) k.SetValue(Nombre, "\"" + typeof(Ajustes).Assembly.Location + "\" --fondo");
                else k.DeleteValue(Nombre, false);
            }
        }
    }
}

static class Programa
{
    // Único sitio donde se cambia la versión; compilar.ps1 la usa para el nombre del fichero.
    public const string Version = "1.2.0";
#if INGLES
    public const string Nombre = "My Razer", Coletilla = " - keyboard and mouse";
#else
    public const string Nombre = "Mi Razer", Coletilla = " - teclado y ratón";
#endif

    // Para gastar poca memoria hay dos modos y nunca coinciden: la ventana, y el fondo (--fondo),
    // que solo atiende los atajos y los avisos. Al pasar de uno a otro, un proceso nuevo releva al anterior.
    [STAThread]
    static void Main(string[] args)
    {
        Predicate<string> pide = delegate(string a) { return Array.IndexOf(args, a) >= 0; };
        bool fondo = pide("--fondo"), relevo = pide("--relevo"), primera;
        EventWaitHandle mostrar;
        int inicio = Environment.TickCount;
        while (true)
        {
            mostrar = new EventWaitHandle(false, EventResetMode.AutoReset, "LuzCynosa.Mostrar", out primera);
            if (primera) break;
            if (!relevo || Environment.TickCount - inicio > 5000)
            {
                if (!fondo) mostrar.Set();       // ya está abierta: solo se muestra su ventana
                return;
            }
            mostrar.Close();
            Thread.Sleep(30);
        }
        string siguiente = fondo ? EnFondo(mostrar, pide("--pausa"), pide("--aviso")) : ConVentana(mostrar, pide("--pausa"), !relevo);
        mostrar.Close();
        if (siguiente != null) Process.Start(new ProcessStartInfo(typeof(Programa).Assembly.Location, siguiente + " --relevo") { UseShellExecute = false });
    }

    // Los dos modos devuelven cómo arrancar el siguiente, o null para salir del todo.
    [MethodImpl(MethodImplOptions.NoInlining)]
    static string ConVentana(EventWaitHandle mostrar, bool pausado, bool avisar)
    {
        RenderOptions.ProcessRenderMode = System.Windows.Interop.RenderMode.SoftwareOnly;   // sin cargar el controlador de la gráfica
        Application wpf = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        App app = new App();
        bool salir = false;
        if (pausado) app.Pausar(true);
        Action abrir = delegate
        {
            app.Ventana.Show();
            app.Ventana.WindowState = WindowState.Normal;
            app.Ventana.Activate();
        };
        app.Ventana.Closed += delegate { wpf.Shutdown(); };
        wpf.SessionEnding += delegate { salir = true; };
        RegisteredWaitHandle espera = ThreadPool.RegisterWaitForSingleObject(mostrar, delegate { wpf.Dispatcher.BeginInvoke(abrir); }, null, -1, false);
        using (Bandeja(abrir, pausado, delegate(bool si) { pausado = si; app.Pausar(si); }, delegate { salir = true; app.Ventana.Close(); }))
        {
            abrir();
            wpf.Run();
        }
        espera.Unregister(null);
        app.Terminar();
        return salir ? null : "--fondo" + (pausado ? " --pausa" : "") + (avisar ? " --aviso" : "");
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static string EnFondo(EventWaitHandle mostrar, bool pausado, bool avisar)
    {
        DispatcherFrame bucle = new DispatcherFrame();
        Dispatcher hilo = Dispatcher.CurrentDispatcher;
        Action<string, bool> callar = delegate { };
        Ajustes ajustes = Ajustes.Leer(callar);
        Cola cola = new Cola(callar);
        Avisos avisos = new Avisos(ajustes, cola);
        Motor motor = new Motor();
        bool ventana = false, terminado = false;
        motor.Poner(ajustes.Atajos);
        if (pausado) motor.Pausar(true);
        DispatcherTimer vigilar = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
        vigilar.Tick += delegate { avisos.Vigilar(); };
        vigilar.IsEnabled = ajustes.AvisoMayus || ajustes.AvisoNum;

        Action terminar = delegate
        {
            if (terminado) return;
            terminado = true;
            vigilar.Stop(); avisos.Quitar(); cola.Terminar(); motor.Terminar();
            bucle.Continue = false;
        };
        Action abrir = delegate { if (!terminado) { ventana = true; terminar(); } };
        SessionEndingEventHandler alCerrarSesion = delegate { hilo.Invoke(terminar); };
        SystemEvents.SessionEnding += alCerrarSesion;
        RegisteredWaitHandle espera = ThreadPool.RegisterWaitForSingleObject(mostrar, delegate { hilo.BeginInvoke(abrir); }, null, -1, false);
        using (Forms.NotifyIcon icono = Bandeja(abrir, pausado, delegate(bool si) { pausado = si; motor.Pausar(si); }, terminar))
        {
            if (avisar) icono.ShowBalloonTip(4000, Nombre + Idioma.T(" sigue activa", " is still running"), Idioma.T("Se queda en los iconos junto al reloj. Para cerrarla del todo: clic derecho en el icono y «Salir».", "It stays in the icons next to the clock. To close it completely, right-click the icon and choose “Exit”."), Forms.ToolTipIcon.None);
            Dispatcher.PushFrame(bucle);
        }
        SystemEvents.SessionEnding -= alCerrarSesion;
        espera.Unregister(null);
        return ventana ? "--ventana" + (pausado ? " --pausa" : "") : null;
    }

    static Forms.NotifyIcon Bandeja(Action abrir, bool pausado, Action<bool> pausar, Action salir)
    {
        Forms.MenuItem pausa = new Forms.MenuItem(Idioma.T("Pausar atajos", "Pause shortcuts")) { Checked = pausado };
        pausa.Click += delegate { pausa.Checked = !pausa.Checked; pausar(pausa.Checked); };
        Forms.ContextMenu menu = new Forms.ContextMenu(new[] {
            new Forms.MenuItem(Idioma.T("Abrir ", "Open ") + Nombre + " " + Version, delegate { abrir(); }), pausa,
            new Forms.MenuItem(Idioma.T("Salir", "Exit"), delegate { salir(); }) });
        Forms.NotifyIcon icono = new Forms.NotifyIcon { Text = Nombre + " " + Version, Icon = Icono(), ContextMenu = menu, Visible = true };
        icono.MouseClick += delegate(object o, Forms.MouseEventArgs e) { if (e.Button == Forms.MouseButtons.Left) abrir(); };
        return icono;
    }
    static Gdi.Icon Icono()
    {
        using (Stream s = typeof(Programa).Assembly.GetManifestResourceStream("icono.ico"))
            return new Gdi.Icon(s, Forms.SystemInformation.SmallIconSize);
    }
}
