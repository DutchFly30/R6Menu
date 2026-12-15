using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;

namespace SiegeThrowback.Engine;

public sealed class ProcessMemory : IDisposable
{
    private const uint ProcessAllAccess = 0x1F0FFF;

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern nint OpenProcess(uint dwDesiredAccess, bool bInheritHandle, int dwProcessId);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CloseHandle(nint hObject);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool ReadProcessMemory(
        nint hProcess,
        ulong lpBaseAddress,
        [Out] byte[] lpBuffer,
        int dwSize,
        out nint lpNumberOfBytesRead);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool WriteProcessMemory(
        nint hProcess,
        ulong lpBaseAddress,
        byte[] lpBuffer,
        int dwSize,
        out nint lpNumberOfBytesWritten);

    public nint Handle { get; private set; }
    public int ProcessId { get; private set; }
    public ulong BaseAddress { get; private set; }
    public int ModuleSize { get; private set; }
    public bool IsAttached => Handle != nint.Zero && BaseAddress != 0;

    public bool Attach(string processName = "RainbowSix")
    {
        Detach();

        var processes = Process.GetProcessesByName(processName);
        if (processes.Length == 0)
            return false;

        Process target = processes[0];
        try
        {
            if (target.MainModule is null)
                return false;

            nint handle = OpenProcess(ProcessAllAccess, false, target.Id);
            if (handle == nint.Zero)
                return false;

            Handle = handle;
            ProcessId = target.Id;
            BaseAddress = (ulong)target.MainModule.BaseAddress.ToInt64();
            ModuleSize = target.MainModule.ModuleMemorySize;
            return true;
        }
        catch
        {
            Detach();
            return false;
        }
    }

    public bool IsProcessAlive()
    {
        if (!IsAttached) return false;
        try
        {
            using var proc = Process.GetProcessById(ProcessId);
            return !proc.HasExited;
        }
        catch
        {
            return false;
        }
    }

    public void Detach()
    {
        if (Handle != nint.Zero)
        {
            CloseHandle(Handle);
            Handle = nint.Zero;
        }
        ProcessId = 0;
        BaseAddress = 0;
        ModuleSize = 0;
    }

    public static bool IsValidPointer(ulong address) =>
        address > 0x10000 && address < 0x7FFFFFFFFFFF;

    public bool ReadInto(ulong address, byte[] buffer, int length)
    {
        if (!IsAttached || !IsValidPointer(address) || length <= 0 || length > buffer.Length)
            return false;

        return ReadProcessMemory(Handle, address, buffer, length, out nint bytesRead) && bytesRead.ToInt64() == length;
    }

    public byte[]? ReadBytes(ulong address, int length)
    {
        if (!IsAttached || !IsValidPointer(address) || length <= 0)
            return null;

        byte[] buffer = new byte[length];
        if (!ReadProcessMemory(Handle, address, buffer, length, out nint bytesRead) || bytesRead.ToInt64() != length)
            return null;

        return buffer;
    }

    public byte[]? ReadBytesTolerant(ulong address, int totalLength)
    {
        if (!IsAttached || !IsValidPointer(address) || totalLength <= 0)
            return null;

        byte[] result = new byte[totalLength];
        byte[] chunk = new byte[0x100];
        bool anyRead = false;

        for (int offset = 0; offset < totalLength; offset += 0x100)
        {
            int toRead = Math.Min(0x100, totalLength - offset);
            if (ReadProcessMemory(Handle, address + (ulong)offset, chunk, toRead, out nint read) && read.ToInt64() == toRead)
            {
                Buffer.BlockCopy(chunk, 0, result, offset, toRead);
                anyRead = true;
            }
        }

        return anyRead ? result : null;
    }

    public int ReadPtrArray(ulong listAddress, ulong[] destination, int count)
    {
        if (!IsAttached || !IsValidPointer(listAddress) || count <= 0)
            return 0;

        int clamped = Math.Min(count, destination.Length);
        byte[]? raw = ReadBytes(listAddress, clamped * 8);
        if (raw is null)
            return 0;

        for (int i = 0; i < clamped; i++)
            destination[i] = BitConverter.ToUInt64(raw, i * 8);

        return clamped;
    }

    public ulong Ptr(ulong address)
    {
        ulong val = Read<ulong>(address);
        return IsValidPointer(val) ? val : 0;
    }

    public float? Float(ulong address)
    {
        byte[]? b = ReadBytes(address, 4);
        return b is null ? null : BitConverter.ToSingle(b, 0);
    }

    public int? Int(ulong address)
    {
        byte[]? b = ReadBytes(address, 4);
        return b is null ? null : BitConverter.ToInt32(b, 0);
    }

    public byte? Byte(ulong address)
    {
        byte[]? b = ReadBytes(address, 1);
        return b is null ? null : b[0];
    }

    public Vector3? Vec3(ulong address)
    {
        byte[]? b = ReadBytes(address, 12);
        if (b is null) return null;
        return new Vector3(
            BitConverter.ToSingle(b, 0),
            BitConverter.ToSingle(b, 4),
            BitConverter.ToSingle(b, 8));
    }

    public unsafe T Read<T>(ulong address) where T : unmanaged
    {
        int size = sizeof(T);
        byte[]? bytes = ReadBytes(address, size);
        if (bytes is null)
            return default;

        fixed (byte* ptr = bytes)
        {
            return Unsafe.ReadUnaligned<T>(ptr);
        }
    }

    public unsafe bool Write<T>(ulong address, T value) where T : unmanaged
    {
        if (!IsAttached || !IsValidPointer(address))
            return false;

        int size = sizeof(T);
        byte[] buffer = new byte[size];
        fixed (byte* ptr = buffer)
        {
            Unsafe.WriteUnaligned(ptr, value);
        }

        return WriteProcessMemory(Handle, address, buffer, size, out nint written) && written.ToInt64() == size;
    }

    public string ReadAsciiString(ulong address, int maxLength = 32)
    {
        byte[]? data = ReadBytes(address, maxLength);
        if (data is null) return string.Empty;

        int end = Array.IndexOf(data, (byte)0);
        if (end < 0) end = data.Length;
        return Encoding.ASCII.GetString(data, 0, end);
    }

    public void Dispose() => Detach();
}