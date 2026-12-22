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

        CpuText.Text = $"CPU Usage: {cpu:F1}%";
        RamText.Text = $"Available RAM: {ram:F0} MB ({ramUsage:F0}% used)";
        DownloadText.Text = $"Download: {network.download:F1} KB/s";
        UploadText.Text = $"Upload: {network.upload:F1} KB/s";

        // var disk = diagnostics.GetDiskStats();
        //
        // DiskReadText.Text = $"Disk Read: {disk.read:F1} KB/s";
        // DiskWriteText.Text = $"Disk Write: {disk.write:F1} KB/s";
        // DiskActivityText.Text = $"Disk Activity: {disk.activity:F2} %";
        // DiskResponseText.Text = $"Response Time: {disk.response:F2} ms";
        
        float gpu = diagnostics.GetGpuUsage();

        GpuText.Text = $"GPU Usage: {gpu:F1}%";
    }
}