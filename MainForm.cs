using System.Numerics;

namespace MultithreadingHomework;

internal sealed class MainForm : Form
{
    private readonly GeneratorPanel primes = new("Прості числа", false);
    private readonly GeneratorPanel fibonacci = new("Числа Фібоначчі", true);

    public MainForm()
    {
        Text = "Багатопоточність та асинхронність";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(960, 550);
        MinimumSize = new Size(740, 420);
        Font = new Font("Segoe UI", 10);

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(12)
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(primes, 0, 0);
        layout.Controls.Add(fibonacci, 1, 0);
        Controls.Add(layout);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (!e.Cancel)
        {
            primes.Shutdown();
            fibonacci.Shutdown();
        }
    }
}

internal sealed class GeneratorPanel : GroupBox
{
    private readonly bool fibonacci;
    private readonly TextBox lower = new() { Width = 105 };
    private readonly TextBox upper = new() { Width = 105 };
    private readonly ListBox numbers = new() { Dock = DockStyle.Fill, HorizontalScrollbar = true };
    private readonly Label status = new() { AutoSize = true, Text = "Готово до запуску" };
    private readonly Button start = new() { Text = "Старт", AutoSize = true };
    private readonly Button stop = new() { Text = "Зупинити", AutoSize = true };
    private readonly Button pause = new() { Text = "Пауза", AutoSize = true };
    private readonly Button resume = new() { Text = "Продовжити", AutoSize = true };
    private readonly Button restart = new() { Text = "Рестарт", AutoSize = true };
    private NumberGenerator? generator;
    private int runId;
    private bool paused;

    public GeneratorPanel(string title, bool fibonacci)
    {
        this.fibonacci = fibonacci;
        Text = title;
        Dock = DockStyle.Fill;
        Padding = new Padding(10);
        lower.PlaceholderText = fibonacci ? "0" : "2";
        upper.PlaceholderText = "Без межі";

        var bounds = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
        bounds.Controls.AddRange(new Control[]
        {
            new Label { Text = "Від:", AutoSize = true, Margin = new Padding(3, 8, 3, 0) },
            lower,
            new Label { Text = "До:", AutoSize = true, Margin = new Padding(3, 8, 3, 0) },
            upper
        });
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
        buttons.Controls.AddRange(new Control[] { start, stop, pause, resume, restart });

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4 };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(bounds, 0, 0);
        layout.Controls.Add(buttons, 0, 1);
        layout.Controls.Add(numbers, 0, 2);
        layout.Controls.Add(status, 0, 3);
        Controls.Add(layout);

        start.Click += (_, _) => StartGeneration();
        restart.Click += (_, _) => StartGeneration();
        stop.Click += (_, _) => { Shutdown(); status.Text = "Зупинено"; UpdateButtons(); };
        pause.Click += (_, _) =>
        {
            generator?.Pause();
            paused = true;
            status.Text = "Призупинено";
            UpdateButtons();
        };
        resume.Click += (_, _) =>
        {
            generator?.Resume();
            paused = false;
            status.Text = "Генерування";
            UpdateButtons();
        };
        UpdateButtons();
    }

    /*
    Завдання 5
    Додайте до четвертого завдання можливість повного рестарту потоків із новими межами.
    */
    private void StartGeneration()
    {
        BigInteger min = fibonacci ? 0 : 2;
        if (!string.IsNullOrWhiteSpace(lower.Text) && !BigInteger.TryParse(lower.Text, out min))
        {
            MessageBox.Show("Введіть цілу нижню межу.");
            return;
        }

        BigInteger? max = null;
        if (!string.IsNullOrWhiteSpace(upper.Text))
        {
            if (!BigInteger.TryParse(upper.Text, out BigInteger value))
            {
                MessageBox.Show("Введіть цілу верхню межу.");
                return;
            }
            max = value;
        }

        if (max.HasValue && max.Value < min)
        {
            MessageBox.Show("Перевірте межі діапазону (від ≤ до).");
            return;
        }

        Shutdown();
        numbers.Items.Clear();
        int id = runId;
        generator = new NumberGenerator(fibonacci, min, max,
            number => Post(id, () =>
            {
                numbers.Items.Add(number.ToString());
                numbers.TopIndex = numbers.Items.Count - 1;
            }),
            () => Post(id, () =>
            {
                status.Text = "Завершено";
                paused = false;
                UpdateButtons();
            }));
        status.Text = "Генерування";
        generator.Start();
        UpdateButtons();
    }

    private void Post(int id, Action update)
    {
        if (!IsHandleCreated || IsDisposed) return;
        try
        {
            BeginInvoke(new Action(() =>
            {
                if (id == runId && !IsDisposed)
                    update();
            }));
        }
        catch (InvalidOperationException)
        {
        }
    }

    public void Shutdown()
    {
        runId++;
        generator?.Dispose();
        generator = null;
        paused = false;
    }

    private void UpdateButtons()
    {
        bool running = generator?.IsRunning == true && status.Text != "Завершено";
        start.Enabled = !running;
        stop.Enabled = running;
        pause.Enabled = running && !paused;
        resume.Enabled = running && paused;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) Shutdown();
        base.Dispose(disposing);
    }
}
