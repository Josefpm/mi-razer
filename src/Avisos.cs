// Cambia el color del teclado con Bloq Mayús y Bloq Num. Lo usan la ventana y el modo de fondo.
using System;
using System.Runtime.InteropServices;
using System.Windows.Media;

public class Avisos
{
    readonly Ajustes ajustes;
    readonly Cola cola;
    Color? puesto;                       // color de aviso puesto ahora mismo

    public Avisos(Ajustes ajustes, Cola cola) { this.ajustes = ajustes; this.cola = cola; }

    [DllImport("user32.dll")] static extern short GetKeyState(int vk);

    public static bool Activada(int vk) { return (GetKeyState(vk) & 1) != 0; }

    // Devuelve el color que toca, si toca alguno. Si coinciden los dos avisos, manda Bloq Mayús.
    public Color? Vigilar()
    {
        Color? c = null;
        if (ajustes.AvisoMayus && Activada(0x14)) c = ajustes.ColorMayus;
        else if (ajustes.AvisoNum && Activada(0x90) != ajustes.NumAlDesactivar) c = ajustes.ColorNum;
        if (Nullable.Equals(c, puesto)) return c;
        puesto = c;
        cola.Poner("aviso", delegate
        {
            if (c != null) Dispositivo.Teclado.ColorTemporal(c.Value.R, c.Value.G, c.Value.B); else Dispositivo.Teclado.Restaurar();
        });
        return c;
    }

    // Otro cambio ha pisado el color de aviso: se volverá a poner si toca.
    public void Olvidar() { puesto = null; }

    public void Quitar() { if (puesto != null) cola.Poner("aviso", delegate { Dispositivo.Teclado.Restaurar(); }); }
}