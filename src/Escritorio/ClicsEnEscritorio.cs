using System.Runtime.InteropServices;
using System.Text;

namespace Escritorio;

/// <summary>
/// Avisa cuando se hace triple clic sobre el fondo del escritorio de Windows. Usa un gancho de ratón
/// de bajo nivel (WH_MOUSE_LL) en un hilo propio, para que el ratón nunca espere al hilo de la
/// interfaz; el gancho solo mira el clic y sigue, y el aviso se entrega con <see cref="Aplicacion.EnUI"/>.
/// </summary>
internal sealed class ClicsEnEscritorio : IDisposable
{
    const int WH_MOUSE_LL = 14;
    const int WM_LBUTTONDOWN = 0x0201;
    const int WM_RBUTTONDOWN = 0x0204;
    const int WM_MBUTTONDOWN = 0x0207;
    const uint WM_QUIT = 0x0012;

    [StructLayout(LayoutKind.Sequential)]
    struct MSLLHOOKSTRUCT
    {
        public Win32.POINT pt;
        public uint mouseData, flags, time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct MSG
    {
        public IntPtr hwnd;
        public uint message;
        public IntPtr wParam, lParam;
        public uint time;
        public Win32.POINT pt;
    }

    delegate IntPtr LowLevelMouseProc(int codigo, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SetWindowsHookExW(int tipo, LowLevelMouseProc funcion, IntPtr modulo, uint hilo);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr gancho);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr gancho, int codigo, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")] static extern int GetMessageW(out MSG mensaje, IntPtr hwnd, uint minimo, uint maximo);
    [DllImport("user32.dll")] static extern bool PostThreadMessageW(uint hilo, uint mensaje, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Win32.POINT punto);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassNameW(IntPtr hwnd, StringBuilder clase, int maximo);
    [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandleW(string? modulo);

    readonly Aplicacion app;
    readonly Action alTripleClic;
    readonly LowLevelMouseProc funcion;  // referencia viva: si el recolector se la lleva, Windows llama a basura
    readonly ContadorDeClics contador = new(3, (uint)SystemInformation.DoubleClickTime,
        Math.Max(SystemInformation.DoubleClickSize.Width, SystemInformation.DoubleClickSize.Height));
    Thread? hilo;
    uint idHilo;
    IntPtr gancho;

    public ClicsEnEscritorio(Aplicacion app, Action alTripleClic)
    {
        this.app = app;
        this.alTripleClic = alTripleClic;
        funcion = AlRaton;
    }

    public bool Activo => hilo is not null;

    /// <summary>Pone o quita el gancho según la configuración.</summary>
    public void Activar(bool activo)
    {
        if (activo && hilo is null)
            Iniciar();
        else if (!activo && hilo is not null)
            Detener();
    }

    void Iniciar()
    {
        using var listo = new ManualResetEventSlim();
        hilo = new Thread(() =>
        {
            idHilo = GetCurrentThreadId();
            gancho = SetWindowsHookExW(WH_MOUSE_LL, funcion, GetModuleHandleW(null), 0);
            if (gancho == IntPtr.Zero)
                Registro.Error($"No se pudo vigilar el triple clic en el escritorio (error {Marshal.GetLastWin32Error()})");
            listo.Set();
            if (gancho == IntPtr.Zero)
                return;
            // Un gancho de bajo nivel necesita que su hilo reciba mensajes.
            while (GetMessageW(out _, IntPtr.Zero, 0, 0) > 0)
            {
            }
            UnhookWindowsHookEx(gancho);
            gancho = IntPtr.Zero;
        })
        { IsBackground = true, Name = "Escritorio.TripleClic" };
        hilo.Start();
        listo.Wait(2000);
    }

    void Detener()
    {
        if (idHilo != 0)
            PostThreadMessageW(idHilo, WM_QUIT, IntPtr.Zero, IntPtr.Zero);
        hilo?.Join(1000);
        hilo = null;
        idHilo = 0;
    }

    IntPtr AlRaton(int codigo, IntPtr wParam, IntPtr lParam)
    {
        if (codigo >= 0)
        {
            int mensaje = (int)wParam;
            if (mensaje == WM_LBUTTONDOWN)
            {
                var datos = Marshal.PtrToStructure<MSLLHOOKSTRUCT>(lParam);
                if (!EsFondoDelEscritorio(datos.pt))
                    contador.Reiniciar();
                else if (contador.Registrar(datos.time, datos.pt.X, datos.pt.Y))
                    app.EnUI(alTripleClic);
            }
            else if (mensaje is WM_RBUTTONDOWN or WM_MBUTTONDOWN)
            {
                contador.Reiniciar();
            }
        }
        return CallNextHookEx(gancho, codigo, wParam, lParam);
    }

    /// <summary>El escritorio de Windows es «Progman» o un «WorkerW» (con o sin íconos, y con fondo animado).</summary>
    static bool EsFondoDelEscritorio(Win32.POINT punto)
    {
        var hwnd = WindowFromPoint(punto);
        if (hwnd == IntPtr.Zero)
            return false;
        var raiz = Win32.GetAncestor(hwnd, Win32.GA_ROOT);
        var clase = new StringBuilder(32);
        GetClassNameW(raiz == IntPtr.Zero ? hwnd : raiz, clase, clase.Capacity);
        return clase.ToString() is "Progman" or "WorkerW";
    }

    public void Dispose() => Detener();
}
