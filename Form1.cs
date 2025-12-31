using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using AlibreX;

namespace AlibrePythonShell
{
    public partial class Form1 : Form
    {
        private readonly IADSession _rootIn;

        // Win32 API for dark title bar
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private const int DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1 = 19;
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;

        public Form1(IADSession _rootInv)
        {
            InitializeComponent();
            this.ShowIcon = false;
            _rootIn = _rootInv;

            // Apply dark title bar
            ApplyDarkTitleBar();

            // Set dark background color
            this.BackColor = System.Drawing.Color.FromArgb(30, 30, 30);
       
            mainUserControl1.SetSession(_rootInv);
        }

        private void ApplyDarkTitleBar()
        {
            if (Environment.OSVersion.Version.Major >= 10)
            {
                int attribute = DWMWA_USE_IMMERSIVE_DARK_MODE;
                int useImmersiveDarkMode = 1;

                // Try the newer attribute first
                if (DwmSetWindowAttribute(this.Handle, attribute, ref useImmersiveDarkMode, sizeof(int)) != 0)
                {
                    // Fall back to the older attribute for Windows 10 versions before 20H1
                    attribute = DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1;
                    DwmSetWindowAttribute(this.Handle, attribute, ref useImmersiveDarkMode, sizeof(int));
                }
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            // Reapply dark title bar when handle is created
            ApplyDarkTitleBar();
        }

        private void elementHost1_ChildChanged(object sender, System.Windows.Forms.Integration.ChildChangedEventArgs e)
        {
        }
    }
}
