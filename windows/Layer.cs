using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Snowstar {
    // A per-pixel alpha window, never a child of the editor or a focus target.
    internal sealed class Layer : Form {
        [StructLayout(LayoutKind.Sequential,Pack=1)]
        struct Blend { public byte Operation,Flags,Alpha,Format; }
        [DllImport("user32.dll",SetLastError=true)] static extern bool UpdateLayeredWindow(IntPtr hwnd,IntPtr screen,ref Point dest,ref Size sz,IntPtr source,ref Point origin,uint key,ref Blend mix,uint flags);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
        [DllImport("user32.dll",SetLastError=true)] static extern bool SetWindowPos(IntPtr window,IntPtr after,int x,int y,int w,int h,uint flags);
        readonly bool pass;
        protected override bool ShowWithoutActivation {get {return true;}}
        protected override CreateParams CreateParams {
            get {
                var cp=base.CreateParams;
                cp.ExStyle|=0x80000|0x80|0x08000000|(pass?0x20:0);
                return cp;
            }
        }
        protected override void WndProc(ref Message m) {
            if(m.Msg==0x21){m.Result=new IntPtr(3);return;} // MA_NOACTIVATE
            base.WndProc(ref m);
        }
        internal Layer(bool passThrough) {
            pass=passThrough;
            FormBorderStyle=FormBorderStyle.None;
            ShowInTaskbar=false;
            StartPosition=FormStartPosition.Manual;
            AutoScaleMode=AutoScaleMode.None;
            TopMost=true;
            Cursor=Cursors.Hand;
            Text=pass?"Snowstar Snow":"Snowstar";
        }
        public void Present(Bitmap bitmap,Point dest) {
            IntPtr dc=CreateCompatibleDC(IntPtr.Zero), dib=bitmap.GetHbitmap(Color.FromArgb(0)), saved=SelectObject(dc,dib);
            try {
                var size=bitmap.Size;
                var from=Point.Empty;
                var blend=new Blend{Alpha=255,Format=1};
                if(!UpdateLayeredWindow(Handle,IntPtr.Zero,ref dest,ref size,dc,ref from,0,ref blend,2))
                    throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
                if(!Visible) {
                    Show();
                    // Some foreground apps keep a topmost surface of their own.
                    // Establish our Z order after the non-activating first show.
                    SetWindowPos(Handle,new IntPtr(-1),0,0,0,0,0x0013);
                }
            } finally {
                SelectObject(dc,saved);
                DeleteObject(dib);
                DeleteDC(dc);
            }
        }
    }
}
