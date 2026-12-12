using System.Diagnostics;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;

namespace Escritorio;

/// <summary>
/// Los widgets «carpeta» (como las carpetas del celular): una cuadrícula de íconos con las aplicaciones
/// abiertas ahora, o solo las que el usuario eligió. Un clic trae la ventana al frente (o abre el programa
/// si está cerrado). Lee las ventanas cada 2 s, solo si hay una carpeta en pantalla.
/// </summary>
internal sealed class Carpeta : IDisposable
{
    // Procesos con ventana que no son «aplicaciones» para el usuario.
    static readonly HashSet<string> Excluidos = new(StringComparer.OrdinalIgnoreCase)
    {
        "Escritorio", "ApplicationFrameHost", "TextInputHost", "LockApp", "ShellExperienceHost",
        "StartMenuExperienceHost", "SearchHost", "SearchApp", "SystemSettingsBroker",
    };
    static readonly HashSet<string> ClasesDelEscritorio = new(StringComparer.Ordinal) { "Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd" };

    sealed class Grupo
    {
        public string Ruta = "";
        public string Aumid = "";
        public List<IntPtr> Ventanas = new();
        public bool Activa;
    }

    readonly Aplicacion app;
    readonly System.Windows.Forms.Timer reloj = new() { Interval = 2000 };
    readonly Dictionary<string, string> iconos = new(StringComparer.OrdinalIgnoreCase);   // ruta → data URL
    readonly Dictionary<string, string> nombres = new(StringComparer.OrdinalIgnoreCase);  // ruta → nombre para mostrar
    readonly Dictionary<string, string> ultimo = new();                                   // widget → lo último que se le mandó (sin íconos)
    readonly Dictionary<string, HashSet<string>> iconosEnviados = new();                  // widget → íconos que ya tiene
    readonly HashSet<string> buscadas = new(StringComparer.OrdinalIgnoreCase);             // rutas perdidas que ya se intentó encontrar

    public Carpeta(Aplicacion app)
    {
        this.app = app;
        reloj.Tick += (_, _) => Actualizar();
    }

    public void Activar(bool activo)
    {
        if (activo)
            reloj.Start();
        else
        {
            reloj.Stop();
            ultimo.Clear();
            iconosEnviados.Clear();
            buscadas.Clear();
        }
    }

    public void Dispose() => reloj.Dispose();

    /// <summary>El widget se abrió: se le manda todo, íconos incluidos.</summary>
    public void Pedir(VentanaWidget ventana)
    {
        ultimo.Remove(ventana.Id);
        iconosEnviados.Remove(ventana.Id);
        Enviar(ventana, Listar());
    }

    void Actualizar()
    {
        var ventanas = app.WidgetsDe("carpeta");
        if (ventanas.Count == 0)
            return;
        var grupos = Listar();
        foreach (var ventana in ventanas)
            Enviar(ventana, grupos);
    }

    CarpetaEstado EstadoDe(string id)
    {
        if (!app.Estado.Carpetas.TryGetValue(id, out var estado))
            app.Estado.Carpetas[id] = estado = new CarpetaEstado();
        return estado;
    }

    /// <summary>Una orden del widget: abrir, fijar, quitar o modo.</summary>
    public void Accion(VentanaWidget ventana, JsonElement orden)
    {
        var accion = Texto(orden, "accion");
        var programa = Texto(orden, "programa");
        var estado = EstadoDe(ventana.Id);
        var grupos = Listar();
        bool cambio = false;
        try
        {
            switch (accion)
            {
                case "abrir":
                    Abrir(programa, grupos, estado);
                    break;
                case "fijar":
                    if (grupos.TryGetValue(Carpetas.Clave(programa), out var g))
                        cambio = Carpetas.Fijar(estado, Abierta(Carpetas.Clave(programa), g));
                    break;
                case "quitar":
                    cambio = Carpetas.Quitar(estado, programa);
                    break;
                case "modo":
                    if (orden.TryGetProperty("todas", out var todas) && todas.ValueKind is JsonValueKind.True or JsonValueKind.False)
                    {
                        estado.Todas = todas.ValueKind == JsonValueKind.True;
                        cambio = true;
                    }
                    break;
            }
        }
        catch (Exception error)
        {
            Registro.Error($"No se pudo ejecutar «{accion}» en la carpeta", error);
        }
        if (cambio)
            app.GuardarEstado();
        ultimo.Remove(ventana.Id);
        Enviar(ventana, grupos);
    }

    void Enviar(VentanaWidget ventana, Dictionary<string, Grupo> grupos)
    {
        var estado = EstadoDe(ventana.Id);
        var abiertas = grupos.Select(p => Abierta(p.Key, p.Value)).ToList();
        if (PonerAlDia(estado, abiertas))
            app.GuardarEstado();
        var (items, disponibles) = Carpetas.Combinar(estado, abiertas);

        object Forma(ItemCarpeta i, bool conIcono) => new { programa = i.Programa, nombre = i.Nombre, abierta = i.Abierta, ventanas = i.Ventanas, activa = i.Activa, fijada = i.Fijada, icono = conIcono ? Icono(i.Ruta) : null };
        var resumen = JsonSerializer.Serialize(new { estado.Todas, items = items.Select(i => Forma(i, false)), disponibles = disponibles.Select(i => Forma(i, false)) });
        if (ultimo.TryGetValue(ventana.Id, out var previo) && previo == resumen)
            return;
        ultimo[ventana.Id] = resumen;

        // Cada ícono viaja una sola vez por widget; la página los guarda por programa.
        if (!iconosEnviados.TryGetValue(ventana.Id, out var enviados))
            iconosEnviados[ventana.Id] = enviados = new(StringComparer.OrdinalIgnoreCase);
        object ConIcono(ItemCarpeta i) => Forma(i, enviados.Add(Carpetas.Clave(i.Programa)));
        var json = JsonSerializer.Serialize(new
        {
            tipo = "carpeta",
            todas = estado.Todas,
            items = items.Select(ConIcono).ToList(),
            disponibles = disponibles.Select(ConIcono).ToList(),
        });
        ventana.Enviar(json);
    }

    AppAbierta Abierta(string clave, Grupo grupo) =>
        new(clave, Nombre(grupo.Ruta, clave), grupo.Ruta, grupo.Ventanas.Count, grupo.Activa, grupo.Aumid);

    // --- Rutas que cambian con las actualizaciones ---

    /// <summary>
    /// Las elegidas abiertas toman la ruta de lo que corre ahora; las cerradas cuya ruta ya no existe
    /// (el programa se actualizó y borró la carpeta anterior) se buscan donde quedó la versión nueva.
    /// </summary>
    bool PonerAlDia(CarpetaEstado estado, List<AppAbierta> abiertas)
    {
        bool cambio = Carpetas.Refrescar(estado, abiertas);
        foreach (var fija in estado.Apps)
            cambio |= Encontrar(fija);
        return cambio;
    }

    /// <summary>Busca la versión actual de una elegida que se movió. Devuelve si cambió algo.</summary>
    bool Encontrar(AppCarpeta fija)
    {
        var paquete = Carpetas.PaqueteDe(fija.Ruta);
        if ((File.Exists(fija.Ruta) && (paquete is null || fija.Aumid.Length > 0)) || !buscadas.Add(fija.Ruta))
            return false;
        bool cambio = false;
        try
        {
            if (paquete is { } p)
            {
                // Apps de la Tienda: la carpeta lleva la versión; el paquete instalado dice dónde está ahora.
                var instalado = new Windows.Management.Deployment.PackageManager().FindPackagesForUser("", p.Familia).FirstOrDefault();
                if (instalado is not null)
                {
                    var nueva = Path.Combine(instalado.InstalledLocation.Path, p.Relativa);
                    if (File.Exists(nueva) && !string.Equals(nueva, fija.Ruta, StringComparison.OrdinalIgnoreCase))
                    {
                        fija.Ruta = nueva;
                        cambio = true;
                    }
                    if (fija.Aumid.Length == 0 && instalado.GetAppListEntries().FirstOrDefault() is { } entrada)
                    {
                        fija.Aumid = entrada.AppUserModelId;
                        cambio = true;
                    }
                }
            }
            else if (Carpetas.SquirrelDe(fija.Ruta) is { } sq && Directory.Exists(sq.Raiz))
            {
                // Discord, Slack…: cada actualización va a una carpeta «app-x.y.z» nueva y borra la anterior.
                var carpeta = Carpetas.VersionMasNueva(Directory.GetDirectories(sq.Raiz, "app-*"));
                var nueva = carpeta is null ? null : Path.Combine(carpeta, sq.Archivo);
                if (nueva is not null && File.Exists(nueva))
                {
                    fija.Ruta = nueva;
                    cambio = true;
                }
            }
        }
        catch (Exception error)
        {
            Registro.Info($"No se encontró la versión actual de {fija.Programa}: {error.GetType().Name}");
        }
        if (cambio)
            Registro.Info($"Carpeta: {fija.Programa} ahora está en {fija.Ruta}");
        return cambio;
    }

    // --- Abrir o traer al frente ---

    void Abrir(string? programa, Dictionary<string, Grupo> grupos, CarpetaEstado estado)
    {
        var clave = Carpetas.Clave(programa);
        if (grupos.TryGetValue(clave, out var grupo))
        {
            // Con varias ventanas, un segundo clic pasa a la siguiente.
            var destino = grupo.Activa && grupo.Ventanas.Count > 1 ? grupo.Ventanas[^1] : grupo.Ventanas[0];
            Traer(destino);
            return;
        }
        var fija = estado.Apps.FirstOrDefault(a => Carpetas.Clave(a.Programa) == clave);
        if (fija is not null && Encontrar(fija))
            app.GuardarEstado();
        try
        {
            if (fija is not null && fija.Aumid.Length > 0)
            {
                // Las apps de la Tienda no se pueden lanzar desde su .exe (acceso denegado): se abren por su id.
                Process.Start(new ProcessStartInfo("explorer.exe", $"shell:AppsFolder\\{fija.Aumid}") { UseShellExecute = true });
                return;
            }
            if (fija is not null && File.Exists(fija.Ruta))
            {
                Process.Start(new ProcessStartInfo(fija.Ruta) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(fija.Ruta)! });
                return;
            }
        }
        catch (System.ComponentModel.Win32Exception error)
        {
            Registro.Error($"No se pudo abrir {programa}", error);
        }
        app.Avisar($"No se pudo abrir «{fija?.Nombre ?? programa}». Ábralo una vez por su cuenta y la carpeta recordará dónde está.");
    }

    static void Traer(IntPtr hwnd)
    {
        if (Win32.IsIconic(hwnd))
            Win32.ShowWindow(hwnd, Win32.SW_RESTORE);
        if (Nativo.SetForegroundWindow(hwnd))
            return;
        // Windows no deja pasar al frente a quien no tiene el foco: se comparte la entrada con quien lo tiene.
        var actual = Nativo.GetForegroundWindow();
        uint hiloActual = Win32.GetWindowThreadProcessId(actual, out _);
        uint hiloPropio = Nativo.GetCurrentThreadId();
        Nativo.AttachThreadInput(hiloPropio, hiloActual, true);
        Nativo.SetForegroundWindow(hwnd);
        Nativo.AttachThreadInput(hiloPropio, hiloActual, false);
    }

    // --- Lectura de ventanas ---

    /// <summary>Las aplicaciones con ventana ahora, por programa. Dentro de cada una, la ventana de más arriba primero.</summary>
    Dictionary<string, Grupo> Listar()
    {
        var grupos = new Dictionary<string, Grupo>(StringComparer.OrdinalIgnoreCase);
        var primero = Win32.GetAncestor(Nativo.GetForegroundWindow(), Win32.GA_ROOT);
        int propio = Environment.ProcessId;
        var clase = new StringBuilder(64);
        Win32.EnumWindows((hwnd, _) =>
        {
            if (!Organizador.EsVentanaPrincipal(hwnd))
                return true;
            Win32.GetWindowThreadProcessId(hwnd, out var pid);
            if (pid == propio)
                return true;
            clase.Clear();
            Nativo.GetClassName(hwnd, clase, clase.Capacity);
            if (ClasesDelEscritorio.Contains(clase.ToString()))
                return true;
            var ruta = RutaDe(pid);
            if (ruta is null)
                return true;
            var clave = Carpetas.Clave(Path.GetFileName(ruta));
            if (clave.Length == 0 || Excluidos.Contains(clave))
                return true;
            if (!grupos.TryGetValue(clave, out var grupo))
                grupos[clave] = grupo = new Grupo { Ruta = ruta, Aumid = AumidDe(pid) };
            grupo.Ventanas.Add(hwnd);
            grupo.Activa |= hwnd == primero;
            return true;
        }, IntPtr.Zero);
        return grupos;
    }

    static string? RutaDe(uint pid)
    {
        var proceso = Nativo.OpenProcess(0x1000 /* PROCESS_QUERY_LIMITED_INFORMATION */, false, pid);
        if (proceso == IntPtr.Zero)
            return null;
        try
        {
            var texto = new StringBuilder(1024);
            int largo = texto.Capacity;
            return Nativo.QueryFullProcessImageName(proceso, 0, texto, ref largo) ? texto.ToString() : null;
        }
        finally
        {
            Nativo.CloseHandle(proceso);
        }
    }

    /// <summary>El id de app (AUMID) si el proceso es una app empaquetada (Tienda/MSIX); vacío si no.</summary>
    static string AumidDe(uint pid)
    {
        var proceso = Nativo.OpenProcess(0x1000 /* PROCESS_QUERY_LIMITED_INFORMATION */, false, pid);
        if (proceso == IntPtr.Zero)
            return "";
        try
        {
            var texto = new StringBuilder(256);
            uint largo = (uint)texto.Capacity;
            return Nativo.GetApplicationUserModelId(proceso, ref largo, texto) == 0 ? texto.ToString() : "";
        }
        finally
        {
            Nativo.CloseHandle(proceso);
        }
    }

    string Nombre(string ruta, string clave)
    {
        if (nombres.TryGetValue(ruta, out var guardado))
            return guardado;
        string? descripcion = null;
        try
        {
            descripcion = FileVersionInfo.GetVersionInfo(ruta).FileDescription;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
        }
        return nombres[ruta] = Medios.NombreDePrograma(clave, descripcion);
    }

    /// <summary>El ícono del programa como data URL PNG de 48 px (en caché); null si no se pudo leer.</summary>
    string? Icono(string ruta)
    {
        if (string.IsNullOrEmpty(ruta))
            return null;
        if (iconos.TryGetValue(ruta, out var guardado))
            return guardado.Length == 0 ? null : guardado;
        string datos = "";
        try
        {
            if (File.Exists(ruta) && Icon.ExtractAssociatedIcon(ruta) is { } icono)
            {
                using (icono)
                using (var origen = icono.ToBitmap())
                using (var mapa = new Bitmap(origen, new System.Drawing.Size(48, 48)))
                using (var salida = new MemoryStream())
                {
                    mapa.Save(salida, ImageFormat.Png);
                    datos = "data:image/png;base64," + Convert.ToBase64String(salida.ToArray());
                }
            }
        }
        catch (Exception error)
        {
            Registro.Info($"Sin ícono para {Path.GetFileName(ruta)}: {error.GetType().Name}");
        }
        iconos[ruta] = datos;
        return datos.Length == 0 ? null : datos;
    }

    static string? Texto(JsonElement objeto, string clave) =>
        objeto.TryGetProperty(clave, out var valor) && valor.ValueKind == JsonValueKind.String ? valor.GetString() : null;

    static class Nativo
    {
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hwnd);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr hwnd, StringBuilder texto, int maximo);
        [DllImport("user32.dll")] public static extern bool AttachThreadInput(uint desde, uint hasta, bool unir);
        [DllImport("kernel32.dll")] public static extern uint GetCurrentThreadId();
        [DllImport("kernel32.dll", SetLastError = true)] public static extern IntPtr OpenProcess(uint acceso, bool heredar, uint pid);
        [DllImport("kernel32.dll", SetLastError = true)] public static extern bool CloseHandle(IntPtr identificador);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern bool QueryFullProcessImageName(IntPtr proceso, uint banderas, StringBuilder ruta, ref int largo);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetApplicationUserModelId(IntPtr proceso, ref uint largo, StringBuilder aumid);
    }
}
