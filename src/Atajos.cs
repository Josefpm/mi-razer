// Atajos: detecta teclas y botones del ratón y los cambia por otra acción.
// No guarda ni registra lo que se escribe: solo compara cada pulsación con la lista de atajos.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;

[Flags]
public enum Mods { Ninguno = 0, Ctrl = 1, Mayus = 2, Alt = 4, Win = 8, AltGr = 16 }

public enum Accion { Teclas, Abrir, Multimedia, Nada, Macro }

// Una tecla o botón del ratón (código virtual de Windows) con sus modificadores.
public struct Combo
{
    public int Vk; public Mods Mods; public bool Extendida;

    public bool EsRaton { get { return Vk == 4 || Vk == 5 || Vk == 6; } }

    public override string ToString()
    {
        string s = "";
        if ((Mods & Mods.Ctrl) != 0) s += "Ctrl + ";
        if ((Mods & Mods.Win) != 0) s += "Win + ";
        if ((Mods & Mods.Alt) != 0) s += "Alt + ";
        if ((Mods & Mods.AltGr) != 0) s += "AltGr + ";
        if ((Mods & Mods.Mayus) != 0) s += Idioma.T("Mayús + ", "Shift + ");
        return s + Nombre();
    }

    string Nombre()
    {
        switch (Vk)
        {
            case 4: return Idioma.T("Botón central del ratón", "Middle mouse button");
            case 5: return Idioma.T("Botón lateral atrás", "Back side button");
            case 6: return Idioma.T("Botón lateral adelante", "Forward side button");
            case 0x14: return Idioma.T("Bloq Mayús", "Caps Lock");
            case 0xA0: return Idioma.T("Mayús izquierda", "Left Shift");
            case 0xA1: return Idioma.T("Mayús derecha", "Right Shift");
            case 0xA2: return Idioma.T("Ctrl izquierdo", "Left Ctrl");
            case 0xA3: return Idioma.T("Ctrl derecho", "Right Ctrl");
            case 0xA4: return "Alt";
            case 0xA5: return "AltGr";
            case 0x5B: case 0x5C: return "Windows";
        }
        if (Vk >= 0x70 && Vk <= 0x87) return "F" + (Vk - 0x6F);
        StringBuilder b = new StringBuilder(64);
        uint sc = MapVirtualKey((uint)Vk, 0);
        if (sc != 0 && GetKeyNameText((int)(sc << 16 | (Extendida ? 1u << 24 : 0)), b, 64) > 0) return b.ToString();
        return ((System.Windows.Forms.Keys)Vk).ToString();
    }

    public string Guardar() { return Vk + "," + (int)Mods + "," + (Extendida ? 1 : 0); }

    public static Combo Leer(string s)
    {
        string[] p = s.Split(',');
        return new Combo { Vk = int.Parse(p[0]), Mods = (Mods)int.Parse(p[1]), Extendida = p[2] == "1" };
    }

    [DllImport("user32.dll")] static extern uint MapVirtualKey(uint c, uint t);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetKeyNameText(int l, StringBuilder b, int n);
}

public class Atajo
{
    public Combo Cuando;
    public Accion Accion;
    public Combo Teclas;                 // Teclas y Multimedia
    public string Ruta = "";             // Abrir
    public Macro Macro;

    public static readonly int[] MultimediaVk = { 0xAF, 0xAE, 0xAD, 0xB3, 0xB0, 0xB1 };
    public static readonly string[] MultimediaNombre = { Idioma.T("Subir volumen", "Volume up"), Idioma.T("Bajar volumen", "Volume down"), Idioma.T("Silenciar", "Mute"), Idioma.T("Reproducir o pausar", "Play or pause"), Idioma.T("Canción siguiente", "Next track"), Idioma.T("Canción anterior", "Previous track") };

    public string Que()
    {
        switch (Accion)
        {
            case Accion.Teclas: return Teclas.ToString();
            case Accion.Abrir: return Idioma.T("Abrir ", "Open ") + Ruta;
            case Accion.Multimedia: return MultimediaNombre[Array.IndexOf(MultimediaVk, Teclas.Vk)];
            case Accion.Macro: return Macro.ToString();
            default: return Idioma.T("No hace nada", "Does nothing");
        }
    }

    public string Guardar()
    {
        return "atajo\t" + Cuando.Guardar() + "\t" + Accion + "\t" + (Accion == Accion.Abrir ? Ruta : Accion == Accion.Macro ? Macro.Guardar() : Teclas.Guardar());
    }

    public static Atajo Leer(string[] p)
    {
        Atajo a = new Atajo { Cuando = Combo.Leer(p[1]), Accion = (Accion)Enum.Parse(typeof(Accion), p[2]) };
        if (a.Accion == Accion.Abrir) a.Ruta = p[3]; else if (a.Accion == Accion.Macro) a.Macro = Macro.Leer(p[3]); else a.Teclas = Combo.Leer(p[3]);
        if (a.Accion == Accion.Multimedia && Array.IndexOf(MultimediaVk, a.Teclas.Vk) < 0) throw new FormatException();
        return a;
    }
}

// Los ganchos viven en su propio hilo para que la ventana nunca retrase el teclado o el ratón.
public class Motor
{
    static readonly IntPtr Marca = new IntPtr(0x4C5A4359);    // distingue lo que enviamos nosotros
    static readonly int[] TeclasMod = { 0xA2, 0xA3, 0xA0, 0xA1, 0xA4, 0xA5, 0x5B, 0x5C };

    class Pulsado { public Atajo Atajo; public bool Mantener; public int Ultima; public Ejecucion Macro; }
    class Ejecucion { public volatile bool Parar, Soltada; }

    readonly Dispatcher hilo;
    readonly Gancho alTeclado, alRaton;  // referencias vivas: Windows las llama desde fuera
    readonly Dictionary<int, Pulsado> pulsados = new Dictionary<int, Pulsado>();
    readonly Dictionary<Atajo, Ejecucion> macros = new Dictionary<Atajo, Ejecucion>();   // las que están en marcha
    readonly HashSet<int> tragar = new HashSet<int>();
    List<Atajo> lista = new List<Atajo>(), atajos = new List<Atajo>();   // atajos: los que están en marcha
    bool pausado;
    IntPtr ganchoTeclado, ganchoRaton;
    Action<Combo> captura;
    bool capturarMods, continua;
    int modSolo;

    public Action<string> AlFallar = delegate { };

    public Motor()
    {
        alTeclado = Teclado; alRaton = Raton;
        Dispatcher d = null;
        ManualResetEvent listo = new ManualResetEvent(false);
        Thread t = new Thread(delegate() { d = Dispatcher.CurrentDispatcher; listo.Set(); Dispatcher.Run(); });
        t.IsBackground = true; t.Priority = ThreadPriority.AboveNormal;
        t.Start(); listo.WaitOne();
        hilo = d;
    }

    public void Poner(IEnumerable<Atajo> nuevos)
    {
        List<Atajo> copia = new List<Atajo>(nuevos);
        hilo.Invoke(new Action(delegate { lista = copia; Activar(); }));
    }

    public void Pausar(bool si) { hilo.Invoke(new Action(delegate { pausado = si; Activar(); })); }

    void Activar() { SoltarTodo(); atajos = pausado ? new List<Atajo>() : lista; Ganchos(); }
    // Espera la siguiente tecla o botón (o todas, si seguir, hasta cancelar). alCapturar se llama desde el hilo del motor.
    public void Capturar(bool admitirModSolo, bool seguir, Action<Combo> alCapturar)
    {
        hilo.Invoke(new Action(delegate { captura = alCapturar; capturarMods = admitirModSolo; continua = seguir; modSolo = 0; Ganchos(); }));
    }

    public void CancelarCaptura() { hilo.Invoke(new Action(delegate { captura = null; Ganchos(); })); }

    public void Terminar()
    {
        hilo.Invoke(new Action(delegate { captura = null; pausado = true; Activar(); }));
        hilo.InvokeShutdown();
    }

    // Cada gancho solo se instala si hace falta.
    void Ganchos()
    {
        bool t = captura != null, r = captura != null;
        foreach (Atajo a in atajos) if (a.Cuando.EsRaton) r = true; else t = true;
        Ajustar(ref ganchoTeclado, t || tragar.Count > 0, 13, alTeclado);
        Ajustar(ref ganchoRaton, r || tragar.Count > 0, 14, alRaton);
    }

    void Ajustar(ref IntPtr gancho, bool hace, int tipo, Gancho f)
    {
        if (hace && gancho == IntPtr.Zero)
        {
            gancho = SetWindowsHookEx(tipo, f, GetModuleHandle(null), 0);
            if (gancho == IntPtr.Zero) AlFallar(Idioma.T("Windows no deja activar los atajos (error ", "Windows won't let me turn shortcuts on (error ") + Marshal.GetLastWin32Error() + ").");
        }
        else if (!hace && gancho != IntPtr.Zero) { UnhookWindowsHookEx(gancho); gancho = IntPtr.Zero; }
    }

    IntPtr Teclado(int n, IntPtr w, IntPtr l)
    {
        if (n >= 0)
        {
            KBD k = (KBD)Marshal.PtrToStructure(l, typeof(KBD));
            int m = w.ToInt32();
            if (k.Extra != Marca && Evento(k.Vk, m == 0x100 || m == 0x104, (k.Flags & 1) != 0)) return new IntPtr(1);
        }
        return CallNextHookEx(IntPtr.Zero, n, w, l);
    }

    IntPtr Raton(int n, IntPtr w, IntPtr l)
    {
        int m = w.ToInt32();
        if (n >= 0 && (m == 0x207 || m == 0x208 || m == 0x20B || m == 0x20C))
        {
            MOUSE k = (MOUSE)Marshal.PtrToStructure(l, typeof(MOUSE));
            int vk = m < 0x20B ? 4 : 4 + (k.Datos >> 16);
            if (k.Extra != Marca && Evento(vk, m == 0x207 || m == 0x20B, false)) return new IntPtr(1);
        }
        return CallNextHookEx(IntPtr.Zero, n, w, l);
    }

    // Devuelve true si la pulsación no debe llegar a los demás programas.
    bool Evento(int vk, bool baja, bool ext)
    {
        if (captura != null && Capturando(vk, baja, ext)) return true;
        if (tragar.Contains(vk))
        {
            if (!baja) { tragar.Remove(vk); Despues(Ganchos); }
            return true;
        }
        Pulsado p;
        bool activo = pulsados.TryGetValue(vk, out p);
        if (!baja)
        {
            if (!activo) return false;
            pulsados.Remove(vk);
            if (p.Macro != null) p.Macro.Soltada = true;
            if (p.Mantener) Despues(delegate { Enviar(p.Atajo.Teclas, false); });
            return true;
        }
        if (activo && Environment.TickCount - p.Ultima < 1200)
        {
            p.Ultima = Environment.TickCount;                 // repetición por mantener pulsado
            if ((p.Atajo.Accion == Accion.Teclas || p.Atajo.Accion == Accion.Multimedia)) Lanzar(p, ModsPulsados());
            return true;
        }
        Mods mods = ModsPulsados();
        Atajo a = Buscar(vk, mods);
        if (a == null) return false;
        // Sin modificadores, el cambio imita a la tecla nueva mientras se mantiene pulsada.
        p = new Pulsado { Atajo = a, Mantener = a.Accion == Accion.Teclas && a.Cuando.Mods == Mods.Ninguno, Ultima = Environment.TickCount };
        pulsados[vk] = p;
        Lanzar(p, mods);
        return true;
    }

    Atajo Buscar(int vk, Mods mods)
    {
        Atajo suelta = null;
        foreach (Atajo a in atajos)
        {
            if (a.Cuando.Vk != vk) continue;
            if (a.Cuando.Mods == mods) return a;
            if (a.Cuando.Mods == Mods.Ninguno && a.Accion == Accion.Teclas) suelta = a;
        }
        return suelta;
    }

    bool Capturando(int vk, bool baja, bool ext)
    {
        bool esMod = Array.IndexOf(TeclasMod, vk) >= 0;
        if (esMod)
        {
            if (baja) { if (vk != 0xA2 || modSolo == 0) modSolo = vk; }
            else if (capturarMods && modSolo == vk) Capturada(new Combo { Vk = vk, Extendida = ext });
            return false;                // los modificadores pasan, para no dejarlos a medias
        }
        if (!baja) return false;
        if (tragar.Contains(vk)) return true;                 // repetición por mantener pulsado
        Mods m = ModsPulsados();
        tragar.Add(vk);                  // también hay que tragarse su subida
        if ((m & (Mods.Alt | Mods.Win)) != 0) Despues(delegate { Mandar(Neutra()); });
        Capturada(new Combo { Vk = vk, Mods = m, Extendida = ext });
        return true;
    }

    void Capturada(Combo c) { Action<Combo> f = captura; if (!continua) captura = null; Despues(delegate { f(c); Ganchos(); }); }

    void Lanzar(Pulsado p, Mods mods)
    {
        Atajo a = p.Atajo;
        bool menu = (mods & (Mods.Alt | Mods.Win)) != 0;
        switch (a.Accion)
        {
            case Accion.Teclas:
                if (p.Mantener) Despues(delegate { Enviar(a.Teclas, true); });
                else Despues(delegate { Tocar(a.Teclas); });
                return;
            case Accion.Multimedia:
                Despues(delegate { Tocar(a.Teclas); });
                return;
            case Accion.Macro:
                LanzarMacro(p);
                break;
            case Accion.Abrir:
                Task.Factory.StartNew(delegate
                {
                    try { Process.Start(new ProcessStartInfo(a.Ruta) { UseShellExecute = true }); }
                    catch (Exception ex) { AlFallar(Idioma.T("No puedo abrir ", "I can't open ") + a.Ruta + ": " + ex.Message); }
                });
                break;
        }
        if (menu) Despues(delegate { Mandar(Neutra()); });
    }

    // Pulsar otra vez el atajo mientras la macro está en marcha la detiene.
    void LanzarMacro(Pulsado p)
    {
        Atajo a = p.Atajo;
        Ejecucion e;
        if (macros.TryGetValue(a, out e)) { e.Parar = true; return; }
        e = p.Macro = macros[a] = new Ejecucion();
        Task.Factory.StartNew(delegate
        {
            do
            {
                foreach (Paso paso in a.Macro.Pasos)
                {
                    if (e.Parar) break;
                    if (paso.Teclas != null) TocarDespacio(paso.Teclas.Value);
                    else if (paso.Texto != null) Escribir(paso.Texto, e);
                    else Esperar(paso.Pausa, e);
                    Esperar(20, e);
                }
                Esperar(20, e);
            }
            while (a.Macro.Repetir && !e.Soltada && !e.Parar);
            Despues(delegate { Ejecucion x; if (macros.TryGetValue(a, out x) && x == e) macros.Remove(a); });
        }, TaskCreationOptions.LongRunning);
    }

    static void Esperar(int ms, Ejecucion e)
    {
        Stopwatch s = Stopwatch.StartNew();
        while (!e.Parar && s.ElapsedMilliseconds < ms) Thread.Sleep((int)Math.Max(1, Math.Min(20, ms - s.ElapsedMilliseconds)));
    }

    // Algunos juegos no ven una tecla que baja y sube en el mismo instante.
    static void TocarDespacio(Combo c)
    {
        if (ModsPulsados() != Mods.Ninguno) { Tocar(c); return; }
        Enviar(c, true); Thread.Sleep(20); Enviar(c, false);
    }

    static void Escribir(string texto, Ejecucion e)
    {
        foreach (char c in texto)
        {
            if (e.Parar) return;
            INPUT baja = new INPUT { Tipo = 1 };
            baja.U.Tecla.Scan = c; baja.U.Tecla.Flags = 4; baja.U.Tecla.Extra = Marca;     // carácter tal cual, sin depender del teclado
            INPUT sube = baja; sube.U.Tecla.Flags = 6;
            Rodear(new List<INPUT> { baja, sube });
            Thread.Sleep(2);
        }
    }
    void Despues(Action a) { hilo.BeginInvoke(DispatcherPriority.Send, a); }

    void SoltarTodo()
    {
        foreach (Ejecucion e in macros.Values) e.Parar = true;
        if (macros.Count > 0) Thread.Sleep(40);               // que ninguna tecla se quede a medias
        macros.Clear();
        foreach (KeyValuePair<int, Pulsado> p in pulsados)
        {
            if (p.Value.Mantener) Enviar(p.Value.Atajo.Teclas, false);
            tragar.Add(p.Key);           // aún la tiene el dedo encima
        }
        pulsados.Clear();
    }

    // ---------- Modificadores ----------

    static bool Abajo(int vk) { return (GetAsyncKeyState(vk) & 0x8000) != 0; }

    static Mods ModsPulsados()
    {
        // En teclado español, AltGr llega como Ctrl izquierdo + Alt derecho.
        bool altGr = Abajo(0xA5);
        Mods m = Mods.Ninguno;
        if (Abajo(0xA3) || (!altGr && Abajo(0xA2))) m |= Mods.Ctrl;
        if (Abajo(0xA0) || Abajo(0xA1)) m |= Mods.Mayus;
        if (Abajo(0xA4)) m |= Mods.Alt;
        if (Abajo(0x5B) || Abajo(0x5C)) m |= Mods.Win;
        if (altGr) m |= Mods.AltGr;
        return m;
    }

    static List<int> TeclasDe(Mods m)
    {
        List<int> l = new List<int>();
        if ((m & Mods.Ctrl) != 0) l.Add(0xA2);
        if ((m & Mods.Win) != 0) l.Add(0x5B);
        if ((m & Mods.Alt) != 0) l.Add(0xA4);
        if ((m & Mods.AltGr) != 0) l.Add(0xA5);
        if ((m & Mods.Mayus) != 0) l.Add(0xA0);
        return l;
    }

    // ---------- Envío ----------

    // Mantener o soltar una combinación, sin tocar lo que ya esté pulsado.
    static void Enviar(Combo c, bool baja)
    {
        List<INPUT> l = new List<INPUT>();
        List<int> mods = TeclasDe(c.Mods);
        if (baja) { foreach (int m in mods) l.Add(Tecla(m, true, false)); l.Add(Entrada(c, true)); }
        else { l.Add(Entrada(c, false)); mods.Reverse(); foreach (int m in mods) l.Add(Tecla(m, false, false)); }
        Mandar(l);
    }

    // Pulsar y soltar, apartando un instante los modificadores que el dedo mantiene.
    static void Tocar(Combo c)
    {
        List<INPUT> l = new List<INPUT>();
        List<int> mods = TeclasDe(c.Mods);
        foreach (int m in mods) l.Add(Tecla(m, true, false));
        l.Add(Entrada(c, true)); l.Add(Entrada(c, false));
        mods.Reverse();
        foreach (int m in mods) l.Add(Tecla(m, false, false));
        Rodear(l);
    }

    static void Rodear(List<INPUT> envio)
    {
        List<INPUT> l = new List<INPUT>();
        List<int> dedo = new List<int>();
        foreach (int m in TeclasMod) if (Abajo(m)) dedo.Add(m);
        if (dedo.Count > 0) l.AddRange(Neutra());
        foreach (int m in dedo) l.Add(Tecla(m, false, false));
        l.AddRange(envio);
        foreach (int m in dedo) l.Add(Tecla(m, true, false));
        if (dedo.Count > 0) l.AddRange(Neutra());
        Mandar(l);
    }

    // Tecla sin uso: evita que soltar Alt o Win abra el menú del programa o Inicio.
    static List<INPUT> Neutra() { return new List<INPUT> { Tecla(0xE8, true, false), Tecla(0xE8, false, false) }; }

    static INPUT Entrada(Combo c, bool baja)
    {
        if (!c.EsRaton) return Tecla(c.Vk, baja, c.Extendida);
        INPUT i = new INPUT { Tipo = 0 };
        i.U.Raton.Extra = Marca;
        if (c.Vk == 4) i.U.Raton.Flags = baja ? 0x20 : 0x40;
        else { i.U.Raton.Flags = baja ? 0x80 : 0x100; i.U.Raton.Datos = c.Vk - 4; }
        return i;
    }

    static INPUT Tecla(int vk, bool baja, bool ext)
    {
        if (vk == 0xA3 || vk == 0xA5 || vk == 0x5B || vk == 0x5C || (vk >= 0xAD && vk <= 0xB3)) ext = true;
        INPUT i = new INPUT { Tipo = 1 };
        i.U.Tecla.Vk = (ushort)vk;
        i.U.Tecla.Scan = (ushort)MapVirtualKey((uint)vk, 0);
        i.U.Tecla.Flags = (ext ? 1 : 0) | (baja ? 0 : 2);
        i.U.Tecla.Extra = Marca;
        return i;
    }

    static void Mandar(List<INPUT> l) { SendInput((uint)l.Count, l.ToArray(), Marshal.SizeOf(typeof(INPUT))); }

    delegate IntPtr Gancho(int n, IntPtr w, IntPtr l);
    [StructLayout(LayoutKind.Sequential)] struct KBD { public int Vk, Scan, Flags, Tiempo; public IntPtr Extra; }
    [StructLayout(LayoutKind.Sequential)] struct MOUSE { public int X, Y, Datos, Flags, Tiempo; public IntPtr Extra; }
    [StructLayout(LayoutKind.Sequential)] struct MI { public int X, Y, Datos, Flags, Tiempo; public IntPtr Extra; }
    [StructLayout(LayoutKind.Sequential)] struct KI { public ushort Vk, Scan; public int Flags, Tiempo; public IntPtr Extra; }
    [StructLayout(LayoutKind.Explicit)] struct Union { [FieldOffset(0)] public MI Raton; [FieldOffset(0)] public KI Tecla; }
    [StructLayout(LayoutKind.Sequential)] struct INPUT { public int Tipo; public Union U; }
    [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SetWindowsHookEx(int t, Gancho f, IntPtr m, uint h);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int n, IntPtr w, IntPtr l);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string n);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vk);
    [DllImport("user32.dll")] static extern uint MapVirtualKey(uint c, uint t);
    [DllImport("user32.dll", SetLastError = true)] static extern uint SendInput(uint n, INPUT[] i, int t);
}
