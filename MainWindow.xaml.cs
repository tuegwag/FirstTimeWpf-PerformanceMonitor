using System;
using System.Windows;
using System.Windows.Threading;
using System.Management;
using System.Net.NetworkInformation;
namespace MyFirstWpfApp;

public partial class MainWindow : Window
{
    private Diagnostics diagnostics = new Diagnostics();
    private DispatcherTimer timer = new DispatcherTimer();

    public MainWindow()
    {
        InitializeComponent();
        LoadHardwareInfo();
        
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
    
    private void LoadHardwareInfo()
{
    try
    {
        // CPU information
        using (var searcher = new ManagementObjectSearcher(
                   "SELECT Name, NumberOfCores, NumberOfLogicalProcessors FROM Win32_Processor"))
        {
            foreach (ManagementObject cpu in searcher.Get())
            {
                CpuSpecText.Text =
                    $"{cpu["Name"]}\n" +
                    $"{cpu["NumberOfCores"]} cores · " +
                    $"{cpu["NumberOfLogicalProcessors"]} threads";

                cpu.Dispose();
                break;
            }
        }

        // RAM information
        using (var searcher = new ManagementObjectSearcher(
                   "SELECT TotalPhysicalMemory FROM Win32_ComputerSystem"))
        {
            foreach (ManagementObject memory in searcher.Get())
            {
                double ramBytes = Convert.ToDouble(
                    memory["TotalPhysicalMemory"]);

                double ramGb = ramBytes / (1024 * 1024 * 1024);

                RamSpecText.Text = $"{ramGb:F1} GB installed";

                memory.Dispose();
                break;
            }
        }

        // GPU information
        using (var searcher = new ManagementObjectSearcher(
                   "SELECT Name FROM Win32_VideoController"))
        {
            foreach (ManagementObject gpu in searcher.Get())
            {
                GpuSpecText.Text = gpu["Name"]?.ToString()
                                   ?? "Unknown graphics";

                gpu.Dispose();
                break;
            }
        }

        // Network adapter information
        var adapter = NetworkInterface.GetAllNetworkInterfaces()
            .FirstOrDefault(n =>
                n.OperationalStatus == OperationalStatus.Up &&
                (n.NetworkInterfaceType == NetworkInterfaceType.Ethernet ||
                 n.NetworkInterfaceType == NetworkInterfaceType.Wireless80211));

        string adapterName = adapter?.Name ?? "Unknown adapter";

        DownloadSpecText.Text = adapterName;
        UploadSpecText.Text = adapterName;
    }
    catch (Exception ex)
    {
        CpuSpecText.Text = "Hardware information unavailable";
        RamSpecText.Text = "Hardware information unavailable";
        GpuSpecText.Text = "Hardware information unavailable";
        DownloadSpecText.Text = "Adapter information unavailable";
        UploadSpecText.Text = "Adapter information unavailable";

        System.Diagnostics.Debug.WriteLine(ex.Message);
    }
}
}