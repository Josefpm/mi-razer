// Comunicación directa por USB HID con dispositivos Razer.
// Protocolo según la documentación del proyecto OpenRazer.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32.SafeHandles;

public class Dispositivo
{
    // Cynosa Lite: una sola zona de luz. DeathAdder Essential (2021): luz en el logo.
    public static readonly Dispositivo Teclado = new Dispositivo(Idioma.T("Teclado", "Keyboard"), 0x023F, 0x05);
    public static readonly Dispositivo Raton = new Dispositivo(Idioma.T("Ratón", "Mouse"), 0x0098, 0x04);

    const int Vid = 0x1532;
    const int TamInforme = 91;           // 1 byte de id de informe + 90 de datos
    const byte Guardar = 0x01;           // el dispositivo lo recuerda en su memoria
    const byte SinGuardar = 0x00;        // valor en uso ahora mismo

    readonly string nombre;
    readonly int pid;
    readonly byte led;
    readonly object cerrojo = new object();

    Dispositivo(string nombre, int pid, byte led) { this.nombre = nombre; this.pid = pid; this.led = led; }

    // ---------- Luz ----------

    public void Apagado() { Efecto(0x06, 0x00); }

    public void Espectro() { Efecto(0x06, 0x03); }

    public void Fijo(byte r, byte g, byte b) { Efecto(0x09, 0x01, 0, 0, 1, r, g, b); }

    public void Respiracion(byte r, byte g, byte b) { Efecto(0x09, 0x02, 1, 0, 1, r, g, b); }

    public void Respiracion2(byte r, byte g, byte b, byte r2, byte g2, byte b2)
    {
        Efecto(0x0C, 0x02, 2, 0, 2, r, g, b, r2, g2, b2);
    }

    public void PonerBrillo(byte valor) { Enviar(0x3F, 0x0F, 0x04, 0x03, Guardar, led, valor); }

    public byte LeerBrillo() { return Enviar(0x3F, 0x0F, 0x84, 0x03, Guardar, led)[2]; }

    // Devuelve [efecto, modo, velocidad, nºcolores, r, g, b, r2, g2, b2]
    public byte[] LeerEfecto()
    {
        byte[] a = Enviar(0x3F, 0x0F, 0x82, 0x0C, Guardar, led);
        byte[] e = new byte[10];
        Array.Copy(a, 2, e, 0, 10);
        return e;
    }

    // Color en directo, sin tocar el que está guardado (solo teclado: su única zona).
    public void ColorTemporal(byte r, byte g, byte b)
    {
        Enviar(0x3F, 0x0F, 0x03, 0x08, 0, 0, 0, 0, 0, r, g, b);
        Enviar(0x3F, 0x0F, 0x02, 0x0C, 0, 0, 0x08);
    }

    // Vuelve al efecto guardado.
    public void Restaurar()
    {
        byte[] e = LeerEfecto();
        byte[] resto = new byte[e.Length - 1];
        Array.Copy(e, 1, resto, 0, resto.Length);
        Efecto((byte)(6 + 3 * Math.Min((int)e[3], 2)), e[0], resto);
    }

    void Efecto(byte tam, byte efecto, params byte[] resto)
    {
        byte[] args = new byte[3 + resto.Length];
        args[0] = Guardar; args[1] = led; args[2] = efecto;
        Array.Copy(resto, 0, args, 3, resto.Length);
        Enviar(0x3F, 0x0F, 0x02, tam, args);
    }

    // ---------- Ratón ----------

    public int LeerDpi()
    {
        byte[] a = Enviar(0xFF, 0x04, 0x85, 0x07, SinGuardar);
        return a[1] << 8 | a[2];
    }

    public void PonerDpi(int dpi)
    {
        dpi = Math.Max(200, Math.Min(6400, dpi));
        byte alto = (byte)(dpi >> 8), bajo = (byte)dpi;
        Enviar(0xFF, 0x04, 0x05, 0x07, Guardar, alto, bajo, alto, bajo, 0, 0);
    }

    // Respuesta en bruto: [_, nivel activo, nº niveles, {nº, xAlto, xBajo, yAlto, yBajo, 0, 0}...]
    public byte[] LeerNiveles() { return Enviar(0xFF, 0x04, 0x86, 0x26, Guardar); }

    public void PonerNiveles(byte[] datos)
    {
        byte[] args = new byte[0x26];
        Array.Copy(datos, args, args.Length);
        args[0] = Guardar;
        Enviar(0xFF, 0x04, 0x06, 0x26, args);
    }

    public int LeerHz()
    {
        byte v = Enviar(0xFF, 0x00, 0x85, 0x01)[0];
        return v == 0 ? 0 : 1000 / v;
    }

    public void PonerHz(int hz) { Enviar(0xFF, 0x00, 0x05, 0x01, (byte)(1000 / hz)); }

    // ---------- Transporte ----------

    // Envía una orden y devuelve los argumentos de la respuesta.
    byte[] Enviar(byte transaccion, byte clase, byte orden, byte tam, params byte[] args)
    {
        byte[] p = new byte[TamInforme];
        p[2] = transaccion;
        p[6] = tam; p[7] = clase; p[8] = orden;
        Array.Copy(args, 0, p, 9, args.Length);
        byte crc = 0;
        for (int i = 3; i < 89; i++) crc ^= p[i];
        p[89] = crc;

        lock (cerrojo)
        using (SafeFileHandle h = Abrir())
        {
            for (int intento = 0; intento < 5; intento++)
            {
                if (!HidD_SetFeature(h, p, p.Length)) throw new Win32Exception();
                for (int lectura = 0; lectura < 10; lectura++)
                {
                    Thread.Sleep(5);
                    byte[] r = new byte[TamInforme];
                    if (!HidD_GetFeature(h, r, r.Length)) throw new Win32Exception();
                    // Otro programa (Synapse) puede haber mandado algo a la vez.
                    if (r[7] != clase || r[8] != orden) break;
                    if (r[1] == 0x02)
                    {
                        byte[] datos = new byte[80];
                        Array.Copy(r, 9, datos, 0, 80);
                        return datos;
                    }
                    if (r[1] == 0x03 || r[1] == 0x05)
                        throw new InvalidOperationException(nombre + Idioma.T(": orden rechazada (estado ", ": command rejected (status ") + r[1] + ").");
                    if (r[1] == 0x04) break;
                }
                Thread.Sleep(30);
            }
        }
        throw new TimeoutException(nombre + Idioma.T(": no responde.", ": not responding."));
    }

    SafeFileHandle Abrir()
    {
        foreach (string ruta in Rutas())
        {
            SafeFileHandle h = CreateFile(ruta, 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
            if (h.IsInvalid) continue;
            IntPtr pre;
            if (HidD_GetPreparsedData(h, out pre))
            {
                HIDP_CAPS caps;
                HidP_GetCaps(pre, out caps);
                HidD_FreePreparsedData(pre);
                if (caps.FeatureReportByteLength == TamInforme) return h;
            }
            h.Dispose();
        }
        throw new InvalidOperationException(nombre + Idioma.T(": no lo encuentro. ¿Está conectado?", ": not found. Is it plugged in?"));
    }

    List<string> Rutas()
    {
        List<string> lista = new List<string>();
        string filtro = string.Format("vid_{0:x4}&pid_{1:x4}", Vid, pid);
        Guid guid;
        HidD_GetHidGuid(out guid);
        IntPtr set = SetupDiGetClassDevs(ref guid, null, IntPtr.Zero, 0x12); // presentes + interfaces
        try
        {
            SP_DEVICE_INTERFACE_DATA d = new SP_DEVICE_INTERFACE_DATA();
            d.cbSize = Marshal.SizeOf(typeof(SP_DEVICE_INTERFACE_DATA));
            for (int i = 0; SetupDiEnumDeviceInterfaces(set, IntPtr.Zero, ref guid, i, ref d); i++)
            {
                int n;
                SetupDiGetDeviceInterfaceDetail(set, ref d, IntPtr.Zero, 0, out n, IntPtr.Zero);
                IntPtr buf = Marshal.AllocHGlobal(n);
                try
                {
                    Marshal.WriteInt32(buf, IntPtr.Size == 8 ? 8 : 6);
                    if (SetupDiGetDeviceInterfaceDetail(set, ref d, buf, n, out n, IntPtr.Zero))
                    {
                        string ruta = Marshal.PtrToStringUni(new IntPtr(buf.ToInt64() + 4));
                        if (ruta.ToLowerInvariant().Contains(filtro)) lista.Add(ruta);
                    }
                }
                finally { Marshal.FreeHGlobal(buf); }
            }
        }
        finally { SetupDiDestroyDeviceInfoList(set); }
        return lista;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct SP_DEVICE_INTERFACE_DATA { public int cbSize; public Guid Clase; public int Flags; public IntPtr Reservado; }

    [StructLayout(LayoutKind.Sequential)]
    struct HIDP_CAPS
    {
        public ushort Usage, UsagePage, InputReportByteLength, OutputReportByteLength, FeatureReportByteLength;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 27)] public ushort[] Resto;
    }

    [DllImport("hid.dll")] static extern void HidD_GetHidGuid(out Guid g);
    [DllImport("hid.dll", SetLastError = true)] static extern bool HidD_SetFeature(SafeFileHandle h, byte[] b, int n);
    [DllImport("hid.dll", SetLastError = true)] static extern bool HidD_GetFeature(SafeFileHandle h, byte[] b, int n);
    [DllImport("hid.dll")] static extern bool HidD_GetPreparsedData(SafeFileHandle h, out IntPtr p);
    [DllImport("hid.dll")] static extern bool HidD_FreePreparsedData(IntPtr p);
    [DllImport("hid.dll")] static extern int HidP_GetCaps(IntPtr p, out HIDP_CAPS c);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern SafeFileHandle CreateFile(string f, uint acceso, uint comparte, IntPtr sa, uint modo, uint flags, IntPtr t);
    [DllImport("setupapi.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr SetupDiGetClassDevs(ref Guid g, string e, IntPtr w, int f);
    [DllImport("setupapi.dll")]
    static extern bool SetupDiEnumDeviceInterfaces(IntPtr s, IntPtr d, ref Guid g, int i, ref SP_DEVICE_INTERFACE_DATA o);
    [DllImport("setupapi.dll", CharSet = CharSet.Unicode)]
    static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr s, ref SP_DEVICE_INTERFACE_DATA d, IntPtr b, int n, out int req, IntPtr i);
    [DllImport("setupapi.dll")] static extern bool SetupDiDestroyDeviceInfoList(IntPtr s);
}
