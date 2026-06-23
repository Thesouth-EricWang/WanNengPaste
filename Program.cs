using WanNengPaste.Services;

namespace WanNengPaste;

static class Program
{
    private const string MutexName = "WanNengPaste_SingleInstance";

    [STAThread]
    static void Main()
    {
        using var mutex = new Mutex(true, MutexName, out bool createdNew);
        if (!createdNew)
        {
            MessageBox.Show("万能粘贴已在运行中，请查看系统托盘图标。", "万能粘贴", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        var configService = new ConfigService();
        var config = configService.Load();

        var historyService = new HistoryService();
        historyService.Load(config.MaxHistoryCount);

        var mainForm = new MainForm(configService, historyService, config);
        Application.Run(mainForm);
    }
}