
using System;
using System.Management;
using System.Runtime.InteropServices;
using System.Net.NetworkInformation;
using System.Diagnostics;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace MyFirstWpfApp;

public class Diagnostics
{
    private ulong _previousIdle;
    private ulong _previousTotal;

    [StructLayout(LayoutKind.Sequential)]
    private struct FILETIME
    {
        public uint Low;
        public uint High;

        public ulong ToUInt64()
        {
            return ((ulong)High << 32) | Low;
        }
    }

//fetch data
    [DllImport("kernel32.dll")]
    private static extern bool GetSystemTimes(
        out FILETIME idle,
        out FILETIME kernel,
        out FILETIME user
    );

    [StructLayout(LayoutKind.Sequential)]
    private struct MEMORYSTATUSEX
    {
        public uint dwLength;
        public uint dwMemoryLoad;
        public ulong ullTotalPhys;
        public ulong ullAvailPhys;
        public ulong ullTotalPageFile;
        public ulong ullAvailPageFile;
        public ulong ullTotalVirtual;
        public ulong ullAvailVirtual;
        public ulong ullAvailExtendedVirtual;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(
        ref MEMORYSTATUSEX lpBuffer
    );

//calculate cpu data
    public float GetCpuUsage()
    {
        if (!GetSystemTimes(out FILETIME idle, out FILETIME kernel, out FILETIME user))
            return 0;

        ulong idleTime = idle.ToUInt64();
        ulong totalTime = kernel.ToUInt64() + user.ToUInt64();

        if (_previousTotal == 0)
        {
            _previousIdle = idleTime;
            _previousTotal = totalTime;
            return 0;
        }

        ulong idleDelta = idleTime - _previousIdle;
        ulong totalDelta = totalTime - _previousTotal;

        _previousIdle = idleTime;
        _previousTotal = totalTime;

        if (totalDelta == 0)
            return 0;

        return (float)(100.0 * (1.0 - (double)idleDelta / totalDelta));
    }

//calculate ram data
    public float GetAvailableRam()
    {
        MEMORYSTATUSEX memory = new MEMORYSTATUSEX();
        memory.dwLength = (uint)Marshal.SizeOf<MEMORYSTATUSEX>();

        if (!GlobalMemoryStatusEx(ref memory))
            return 0;

        return memory.ullAvailPhys / (1024f * 1024f);
    }

//calculate ram percentage
    public float GetRamUsagePercent()
    {
        MEMORYSTATUSEX memory = new MEMORYSTATUSEX();
        memory.dwLength = (uint)Marshal.SizeOf<MEMORYSTATUSEX>();

        if (!GlobalMemoryStatusEx(ref memory))
            return 0;

        return memory.dwMemoryLoad;
    }

    //fetch and calculate network stats
    private long _previousRecieved;
    private long _previousSent;
    private DateTime _previousNetworkTime = DateTime.Now;

    public (double download, double upload) GetNetworkSpeed()
    {
        long recieved = 0;
        long sent = 0;

        foreach (var adapter in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (adapter.OperationalStatus != OperationalStatus.Up ||
                adapter.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                continue;

            var stats = adapter.GetIPv4Statistics();

            recieved += stats.BytesReceived;
            sent += stats.BytesSent;
        }

        var now = DateTime.Now;
        double seconds = (now - _previousNetworkTime).TotalSeconds;

        if (seconds <= 0) return (0, 0);

        double download = (recieved - _previousRecieved) / seconds / 1024.0;
        double upload = (sent - _previousSent) / seconds / 1024.0;

        _previousRecieved = recieved;
        _previousSent = sent;
        _previousNetworkTime = now;

        return (download, upload);
    }

//fetching disk stats
//     public (double read, double write, double activity, double response)
//         GetDiskStats()
//     {
//         using var searcher = new ManagementObjectSearcher(
//             @"SELECT DiskReadBytesPersec,
//                  DiskWriteBytesPersec,
//                  PercentDiskTime,
//                  AvgDisksecPerTransfer
//           FROM Win32_PerfFormattedData_PerfDisk_PhysicalDisk
//           WHERE Name = '_Total'");
//
// //calculating disk stats        
//         foreach (var item in searcher.Get())
//         {
//             double read = Convert.ToDouble(item["DiskReadBytesPersec"]) / 1024.0;
//             double write = Convert.ToDouble(item["DiskWriteBytesPersec"]) / 1024.0;
//             double activity = Convert.ToDouble(item["PercentDiskTime"]);
//             double response = Convert.ToDouble(item["AvgDisksecPerTransfer"]) * 1000;
//
//             return (read, write, activity, response);
//         }
//
//         return (0, 0, 0, 0);
    // }
    
    //fetching gpu data
    private readonly Dictionary<string, PerformanceCounter> _gpuCounters = new();

    public float GetGpuUsage()
    {
        try
        {
            var category = new PerformanceCounterCategory("GPU Engine");
            var instances = category.GetInstanceNames();

            // removes the counters for instances that dont exist anymore
            foreach (var oldInstance in _gpuCounters.Keys
                         .Except(instances).ToList())
            {
                _gpuCounters[oldInstance].Dispose();
                _gpuCounters.Remove(oldInstance);
            }

            // create new counters.
            foreach (var instance in instances)
            {
                if (!_gpuCounters.ContainsKey(instance))
                {
                    _gpuCounters[instance] = new PerformanceCounter(
                        "GPU Engine",
                        "Utilization Percentage",
                        instance,
                        true
                    );
                }
            }

            var engineUsage = new Dictionary<string, float>();

            foreach (var pair in _gpuCounters)
            {
                float usage = pair.Value.NextValue();

                // Remove the process ID to group readings
                // belonging to the same physical GPU engine.
                //stole this part from the internet
                string engine = Regex.Replace(
                    pair.Key,
                    @"^pid_\d+_",
                    ""
                );

                engine = Regex.Replace(engine, @"#\d+$", "");

                if (!engineUsage.ContainsKey(engine))
                    engineUsage[engine] = 0;

                engineUsage[engine] += usage;
            }

            return Math.Clamp(
                engineUsage.Values.DefaultIfEmpty(0).Max(),
                0,
                100
            );
        }
        catch (InvalidOperationException)
        {
            return 0;
        }
    }
}

