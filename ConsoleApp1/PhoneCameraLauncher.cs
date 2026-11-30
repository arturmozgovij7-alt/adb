using System.Windows.Forms;

internal static class PhoneCameraLauncher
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
                Application.Run(new PhoneCameraForm());
            }
            catch (Exception exception)
            {
                launchError = exception;
            }
        })
        {
            IsBackground = false,
            Name = "Phone camera UI"
        };

        uiThread.SetApartmentState(ApartmentState.STA);
        uiThread.Start();
        uiThread.Join();

        if (launchError is not null)
            MessageBox.Show(launchError.Message, "Помилка камери", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}

internal sealed class PhoneCameraForm : Form
{
    private readonly Label _statusLabel;

    public PhoneCameraForm()
    {
        Text = "Phone Control — Камера телефона";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(440, 230);
        BackColor = Color.FromArgb(25, 28, 36);
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 10F);

        Label title = new()
        {
            Text = "Перегляд камери телефона",
            Font = new Font("Segoe UI Semibold", 16F),
            ForeColor = Color.White,
            AutoSize = true,
            Location = new Point(24, 20)
        };

        Label description = new()
        {
            Text = "Виберіть камеру. Відео відкриється в окремому вікні Scrcpy.",
            AutoSize = false,
            Size = new Size(390, 42),
            Location = new Point(26, 62),
            ForeColor = Color.Gainsboro
        };

        Button rearButton = CreateCameraButton("Основна камера", new Point(26, 115));
        rearButton.Click += (_, _) => StartPreview("back");

        Button frontButton = CreateCameraButton("Фронтальна камера", new Point(224, 115));
        frontButton.Click += (_, _) => StartPreview("front");

        _statusLabel = new Label
        {
            Text = "Потрібні підключення USB та дозволене USB debugging.",
            AutoSize = false,
            Size = new Size(390, 38),
            Location = new Point(26, 178),
            ForeColor = Color.Silver
        };

        Controls.AddRange([title, description, rearButton, frontButton, _statusLabel]);
    }

    private static Button CreateCameraButton(string text, Point location) => new()
    {
        Text = text,
        Location = location,
        Size = new Size(185, 44),
        FlatStyle = FlatStyle.Flat,
        BackColor = Color.FromArgb(54, 91, 150),
        ForeColor = Color.White,
        Cursor = Cursors.Hand
    };

    private void StartPreview(string facing)
    {
        if (!ScrcpyLauncher.LaunchCamera(facing, out string message))
        {
            _statusLabel.Text = message;
            _statusLabel.ForeColor = Color.OrangeRed;
            return;
        }

        _statusLabel.Text = message;
        _statusLabel.ForeColor = Color.LightGreen;
    }
}
