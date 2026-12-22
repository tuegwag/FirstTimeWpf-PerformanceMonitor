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
//gets the performance data ready so it can be displayed on the page
    private void Timer_Tick(object? sender, EventArgs e)
    {
        float cpu = diagnostics.GetCpuUsage();
        float ram = diagnostics.GetAvailableRam();
        float ramUsage = diagnostics.GetRamUsagePercent();
        var network = diagnostics.GetNetworkSpeed();
        float gpu = diagnostics.GetGpuUsage();

        CpuText.Text = $"CPU Usage: {cpu:F1}%";
        RamText.Text = $"Available RAM: {ram:F0} MB ({ramUsage:F0}% used)";
        DownloadText.Text = $"Download: {network.download:F1} KB/s";
        UploadText.Text = $"Upload: {network.upload:F1} KB/s";
        GpuText.Text = $"GPU Usage: {gpu:F1}%";
    }
}