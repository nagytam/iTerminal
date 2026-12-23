using System.Buffers.Binary;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace iTerminal.Application.Services.SystemInfo;

/// <summary>
/// macOS reads, the way Activity Monitor and <c>top</c> take them: the processor model and the memory size through
/// <c>sysctlbyname</c>, the processor ticks and the free pages through <c>host_statistics</c> and <c>host_statistics64</c>. No
/// program is started. The graphics cards, the batteries and the disk counters need IOKit, which is not called here: their lists are
/// empty, and the system information dialog shows them as absent. The batteries come from <c>pmset -g batt</c>, the report macOS
/// itself prints, read at most once every few seconds.
/// </summary>
public sealed class MacOsSystemProbes : SystemProbesBase
{
    /// <summary>The host's port: one send right for the run, not one more per read.</summary>
    private static readonly Lazy<uint> Host = new(MachHostSelf);

    private const int HostCpuLoadInfo = 3;
    private const int HostVmInfo64 = 4;

    /// <summary>CPU_STATE_IDLE in <c>host_cpu_load_info.cpu_ticks</c>; the four states are user, system, idle and nice.</summary>
    private const int CpuStateIdle = 2;
    private const int CpuStates = 4;

    /// <summary>HOST_CPU_LOAD_INFO_COUNT: four 32-bit counters.</summary>
    private const uint HostCpuLoadInfoCount = 4;

    /// <summary>HOST_VM_INFO64_COUNT: <c>vm_statistics64</c> is 152 bytes, 38 words.</summary>
    private const uint HostVmInfo64Count = 38;

    /// <summary>The offsets of <c>free_count</c> and <c>inactive_count</c> (both 32-bit) in <c>vm_statistics64</c>. Free already counts the speculative pages.</summary>
    private const int FreeCountOffset = 0;
    private const int InactiveCountOffset = 8;

    public override string CpuModel()
    {
        var brand = SysctlString("machdep.cpu.brand_string")
            ?? throw new InvalidOperationException("The processor model is not known to sysctl.");
        return brand;
    }

    public override CpuTicks ReadCpuTicks()
    {
        var buffer = new byte[HostCpuLoadInfoCount * sizeof(uint)];
        uint count = HostCpuLoadInfoCount;
        if (HostStatistics(Host.Value, HostCpuLoadInfo, buffer, ref count) != 0)
        {
            throw new InvalidOperationException("The processor counters cannot be read (host_statistics).");
        }

        ulong total = 0;
        ulong idle = 0;
        for (int state = 0; state < CpuStates; state++)
        {
            ulong ticks = BinaryPrimitives.ReadUInt32LittleEndian(buffer.AsSpan(state * sizeof(uint)));
            total += ticks;
            if (state == CpuStateIdle)
            {
                idle = ticks;
            }
        }

        return new CpuTicks(idle, total);
    }

    public override MemoryReading ReadMemory()
    {
        ulong total = SysctlNumber("hw.memsize")
            ?? throw new InvalidOperationException("The memory size is not known to sysctl.");
        ulong pageSize = SysctlNumber("hw.pagesize") ?? 4096;

        var buffer = new byte[HostVmInfo64Count * sizeof(uint)];
        uint count = HostVmInfo64Count;
        if (HostStatistics64(Host.Value, HostVmInfo64, buffer, ref count) != 0)
        {
            throw new InvalidOperationException("The memory figures cannot be read (host_statistics64).");
        }

        ulong freePages = BinaryPrimitives.ReadUInt32LittleEndian(buffer.AsSpan(FreeCountOffset));
        ulong inactivePages = BinaryPrimitives.ReadUInt32LittleEndian(buffer.AsSpan(InactiveCountOffset));
        return new MemoryReading(total, Math.Min(total, (freePages + inactivePages) * pageSize));
    }

    public override IReadOnlyList<GpuReading> ReadGpus() => [];

    public override double? ReadGpuLoadPercent() => null;

    /// <summary>How long one <c>pmset</c> report serves the reads that follow it: the dialog asks for every battery field each refresh.</summary>
    private static readonly TimeSpan PowerReportLifetime = TimeSpan.FromSeconds(5);

    private static readonly Lock PowerLock = new();
    private static DateTime _powerReadAt = DateTime.MinValue;
    private static IReadOnlyDictionary<string, BatteryReading> _batteries = new Dictionary<string, BatteryReading>();

    public override IReadOnlyList<string> BatteryNames() => Batteries().Keys.ToList();

    public override BatteryReading? ReadBattery(string name) => Batteries().TryGetValue(name, out BatteryReading? reading) ? reading : null;

    private static IReadOnlyDictionary<string, BatteryReading> Batteries()
    {
        lock (PowerLock)
        {
            if (DateTime.UtcNow - _powerReadAt < PowerReportLifetime)
            {
                return _batteries;
            }

            _batteries = MacOsPowerParsers.ParseBatteries(PmsetBatteryReport());
            _powerReadAt = DateTime.UtcNow;
            return _batteries;
        }
    }

    /// <summary>The text of <c>pmset -g batt</c>; empty when the tool is missing, hangs or fails, which reads as no battery.</summary>
    private static string PmsetBatteryReport()
    {
        try
        {
            using Process process = new()
            {
                StartInfo = new ProcessStartInfo("/usr/bin/pmset", "-g batt")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                },
            };
            process.Start();
            _ = process.StandardError.ReadToEndAsync();
            string report = process.StandardOutput.ReadToEnd();
            return process.WaitForExit(TimeSpan.FromSeconds(3)) && process.ExitCode == 0 ? report : string.Empty;
        }
        catch (Exception exception) when (exception is System.ComponentModel.Win32Exception or InvalidOperationException or IOException)
        {
            return string.Empty;
        }
    }

    public override IReadOnlyList<string> DiskNames() => [];

    public override DiskCounters ReadDisk(string name) =>
        throw new InvalidOperationException($"{name} has no counters here: the disk figures are not read on macOS.");

    /// <summary>A numeric sysctl: an <c>int</c> or a 64-bit value, whichever the kernel answers with.</summary>
    private static ulong? SysctlNumber(string name)
    {
        var buffer = new byte[8];
        nuint length = (nuint)buffer.Length;
        if (Sysctlbyname(name, buffer, ref length, IntPtr.Zero, 0) != 0)
        {
            return null;
        }

        return length switch
        {
            4 => BinaryPrimitives.ReadUInt32LittleEndian(buffer),
            8 => BinaryPrimitives.ReadUInt64LittleEndian(buffer),
            _ => null,
        };
    }

    /// <summary>A string sysctl, read up to its terminating zero.</summary>
    private static string? SysctlString(string name)
    {
        var buffer = new byte[256];
        nuint length = (nuint)buffer.Length;
        if (Sysctlbyname(name, buffer, ref length, IntPtr.Zero, 0) != 0 || length == 0)
        {
            return null;
        }

        int end = Array.IndexOf(buffer, (byte)0, 0, (int)length);
        var text = Encoding.UTF8.GetString(buffer, 0, end < 0 ? (int)length : end).Trim();
        return text.Length == 0 ? null : text;
    }

    [DllImport("libc", EntryPoint = "sysctlbyname", SetLastError = true)]
    private static extern int Sysctlbyname([MarshalAs(UnmanagedType.LPUTF8Str)] string name, byte[] oldValue, ref nuint oldLength, IntPtr newValue, nuint newLength);

    [DllImport("libc", EntryPoint = "mach_host_self")]
    private static extern uint MachHostSelf();

    [DllImport("libc", EntryPoint = "host_statistics", SetLastError = true)]
    private static extern int HostStatistics(uint host, int flavor, byte[] info, ref uint count);

    [DllImport("libc", EntryPoint = "host_statistics64", SetLastError = true)]
    private static extern int HostStatistics64(uint host, int flavor, byte[] info, ref uint count);
}
