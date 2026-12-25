// Agrupa los cambios rápidos (arrastrar un control) y los envía en segundo plano, en orden.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Threading;

public class Cola
{
    readonly DispatcherTimer espera = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) };
    readonly Dictionary<string, Action> cambios = new Dictionary<string, Action>();
    readonly Action<string, bool> avisar;
    Task tarea = Task.FromResult(0);

    public Cola(Action<string, bool> avisar)
    {
        this.avisar = avisar;
        espera.Tick += delegate { Enviar(); };
    }

    public bool Pendiente { get { return cambios.Count > 0 || !tarea.IsCompleted; } }

    public void Avisar(string texto, bool bien) { avisar(texto, bien); }

    // Si ya había un cambio con la misma clave sin enviar, solo cuenta el último.
    public void Poner(string clave, Action accion)
    {
        cambios[clave] = accion;
        espera.Stop(); espera.Start();
    }

    void Enviar()
    {
        espera.Stop();
        if (cambios.Count == 0) return;
        List<Action> lote = new List<Action>(cambios.Values);
        cambios.Clear();
        tarea = tarea.ContinueWith(delegate
        {
            string error = null;
            foreach (Action a in lote)
                try { a(); } catch (Exception ex) { error = ex.Message; }
            espera.Dispatcher.BeginInvoke(new Action(delegate { avisar(error ?? Idioma.T("Guardado en el dispositivo", "Saved on the device"), error == null); }));
        });
    }

    // Al cerrar no se pierde el último cambio.
    public void Terminar() { Enviar(); tarea.Wait(2000); }
}
