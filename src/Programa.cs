// Arranque, icono junto al reloj y ajustes guardados en "ajustes.txt", al lado del programa.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Media;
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
    public const string Version = "1.1.0";
#if INGLES
    public const string Nombre = "My Razer", Coletilla = " - keyboard and mouse";
#else
    public const string Nombre = "Mi Razer", Coletilla = " - teclado y ratón";
#endif

    [STAThread]
    static void Main(string[] args)
    {
        // Si ya está abierta, solo se muestra su ventana.
        bool primera;
        EventWaitHandle mostrar = new EventWaitHandle(false, EventResetMode.AutoReset, "LuzCynosa.Mostrar", out primera);
        if (!primera) { mostrar.Set(); return; }

        Application wpf = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        App app = new App();
        bool fondo = Array.IndexOf(args, "--fondo") >= 0;

        Action abrir = delegate
        {
            app.Ventana.Show();
            app.Ventana.WindowState = WindowState.Normal;
            app.Ventana.Activate();
        };
        Forms.ContextMenuStrip menu = new Forms.ContextMenuStrip();
        menu.Items.Add(Idioma.T("Abrir ", "Open ") + Nombre + " " + Version, null, delegate { abrir(); });
        Forms.ToolStripMenuItem pausa = new Forms.ToolStripMenuItem(Idioma.T("Pausar atajos", "Pause shortcuts")) { CheckOnClick = true };
        pausa.CheckedChanged += delegate { app.Pausar(pausa.Checked); };
        menu.Items.Add(pausa);
        menu.Items.Add(Idioma.T("Salir", "Exit"), null, delegate { app.Saliendo = true; app.Ventana.Close(); wpf.Shutdown(); });

        using (Forms.NotifyIcon icono = new Forms.NotifyIcon { Text = Nombre + " " + Version, Icon = Icono(), ContextMenuStrip = menu, Visible = true })
        {
            icono.MouseClick += delegate(object o, Forms.MouseEventArgs e) { if (e.Button == Forms.MouseButtons.Left) abrir(); };
            app.AlOcultar = delegate { icono.ShowBalloonTip(4000, Nombre + Idioma.T(" sigue activa", " is still running"), Idioma.T("Se queda en los iconos junto al reloj. Para cerrarla del todo: clic derecho en el icono y «Salir».", "It stays in the icons next to the clock. To close it completely, right-click the icon and choose “Exit”."), Forms.ToolTipIcon.None); };
            app.OcultarAlCerrar = true;
            app.Ventana.Closed += delegate { wpf.Shutdown(); };
            wpf.SessionEnding += delegate { app.Saliendo = true; };
            ThreadPool.RegisterWaitForSingleObject(mostrar, delegate { wpf.Dispatcher.BeginInvoke(abrir); }, null, -1, false);
            if (!fondo) abrir();
            wpf.Run();
            icono.Visible = false;
        }
        app.Terminar();
        GC.KeepAlive(mostrar);
    }

    static Gdi.Icon Icono()
    {
        using (Stream s = typeof(Programa).Assembly.GetManifestResourceStream("icono.ico"))
            return new Gdi.Icon(s, Forms.SystemInformation.SmallIconSize);
    }
}
