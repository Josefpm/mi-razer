// Una macro: pasos que se ejecutan en orden (teclas, texto o pausa).
using System;
using System.Collections.Generic;

public class Paso
{
    public const int PausaMaxima = 10000;

    public Combo? Teclas;
    public string Texto;
    public int Pausa;                    // milisegundos

    public override string ToString()
    {
        if (Teclas != null) return Teclas.Value.ToString();
        return Texto != null ? Idioma.T("«", "“") + Texto + Idioma.T("»", "”") : Idioma.T("pausa ", "pause ") + Pausa + " ms";
    }

    public string Guardar()
    {
        if (Teclas != null) return "T:" + Teclas.Value.Guardar();
        return Texto != null ? "X:" + Uri.EscapeDataString(Texto) : "P:" + Pausa;
    }

    public static Paso Leer(string s)
    {
        string v = s.Substring(2);
        switch (s[0])
        {
            case 'T': return new Paso { Teclas = Combo.Leer(v) };
            case 'X': return new Paso { Texto = Uri.UnescapeDataString(v) };
            case 'P': return new Paso { Pausa = Math.Max(1, Math.Min(PausaMaxima, int.Parse(v))) };
            default: throw new FormatException();
        }
    }
}

public class Macro
{
    public readonly List<Paso> Pasos = new List<Paso>();
    public bool Repetir;                 // mientras se mantenga pulsado

    public override string ToString() { return "Macro: " + string.Join(", ", Pasos) + (Repetir ? Idioma.T(" (se repite)", " (repeats)") : ""); }

    public string Guardar()
    {
        string s = Repetir ? "1" : "0";
        foreach (Paso p in Pasos) s += ";" + p.Guardar();
        return s;
    }

    public static Macro Leer(string s)
    {
        string[] p = s.Split(';');
        Macro m = new Macro { Repetir = p[0] == "1" };
        for (int i = 1; i < p.Length; i++) m.Pasos.Add(Paso.Leer(p[i]));
        if (m.Pasos.Count == 0) throw new FormatException();
        return m;
    }
}
