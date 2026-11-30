using System.Windows.Forms;

internal static class AndroidFileManagerLauncher
{
    public static void Launch()
    {
        Exception? launchError = null;
        Thread uiThread = new(() =>
        {
            try
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new AndroidFileManagerForm());
            }
            catch (Exception ex)
            {
                launchError = ex;
            }
        })
        {
            IsBackground = false,
            Name = "Android file manager UI"
        };

        uiThread.SetApartmentState(ApartmentState.STA);
        uiThread.Start();
        uiThread.Join();

        if (launchError is not null)
            MessageBox.Show(launchError.Message, "Помилка файлового менеджера", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}
