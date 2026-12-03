using System;
using System.Windows;
using System.Windows.Threading;

namespace MyFirstWpfApp;

public partial class MainWindow : Window
{
    private Diagnostics diagnostics = new Diagnostics();
    private DispatcherTimer timer = new DispatcherTimer();

    public MainWindow()
    {
        InitializeComponent();

        timer.Interval = TimeSpan.FromSeconds(1);
        timer.Tick += Timer_Tick;
        timer.Start();
    }

    private void Timer_Tick(object? sender, EventArgs e)
    {
        float cpu = diagnostics.GetCpuUsage();
        float ram = diagnostics.GetAvailableRam();
        float ramUsage = diagnostics.GetRamUsagePercent();
        var network = diagnostics.GetNetworkSpeed();

        CpuText.Text = $"CPU Usage: {cpu:F1}%";
        RamText.Text = $"Available RAM: {ram:F0} MB ({ramUsage:F0}% used)";
        DownloadText.Text = $"Download: {network.download:F2} Mbps";
        UploadText.Text = $"Upload: {network.upload:F2} Mbps";
    }
}