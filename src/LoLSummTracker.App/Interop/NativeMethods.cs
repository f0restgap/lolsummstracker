using System.Runtime.InteropServices;

namespace LoLSummTracker.App.Interop;

internal static class NativeMethods
{
    public const int GwlExStyle = -20;
    public const int WsExToolWindow = 0x00000080;
    public const int WsExNoActivate = 0x08000000;

    public const int WmMouseActivate = 0x0021;
    public const int WmNcHitTest = 0x0084;

    public const int MaNoActivate = 3;

    public const int HtTransparent = -1;
    public const int HtClient = 1;
    public const int HtCaption = 2;

    [DllImport("user32.dll", SetLastError = true)]
    public static extern int GetWindowLong(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);
}
