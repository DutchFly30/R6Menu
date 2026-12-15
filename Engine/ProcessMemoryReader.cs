using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;

namespace SiegeThrowback.Engine;

public interface IMemoryReader : IDisposable
{
    bool IsAttached { get; }
    nuint ModuleBase { get; }
    bool TryAttach(string processName);
    void Detach();
    bool TryRead<T>(nuint address, out T value) where T : unmanaged;
    nuint ReadPointerChain(nuint baseAddress, params uint[] offsets);
    bool TryReadAsciiString(nuint address, int maxLength, out string value);
}

public sealed class ProcessMemoryReader : IMemoryReader
{
    private const uint ProcessVmRead = 0x0010;
    private const uint ProcessQueryInformation = 0x0400;

    private nint _processHandle;
    private Process? _process;

    public bool IsAttached => _processHandle != nint.Zero && _process is { HasExited: false };
    public nuint ModuleBase { get; private set; }

    public bool TryAttach(string processName)
    {
        if (IsAttached) return true;
        Detach();

        var candidates = Process.GetProcessesByName(processName);
        if (candidates.Length == 0) return false;

        var target = candidates[0];
        nint handle = OpenProcess(ProcessVmRead | ProcessQueryInformation, false, target.Id);
        if (handle == nint.Zero)
        {
            target.Dispose();
            return false;
        }

        try
        {
            var mainModule = target.MainModule;
            if (mainModule is null)
            {
                CloseHandle(handle);
                target.Dispose();
                return false;
            }

            _process = target;
            _processHandle = handle;
            ModuleBase = (nuint)(long)mainModule.BaseAddress;
            return true;
        }
        catch
        {
            CloseHandle(handle);
            target.Dispose();
            return false;
        }
    }

    public void Detach()
    {
        if (_processHandle != nint.Zero)
        {
            CloseHandle(_processHandle);
            _processHandle = nint.Zero;
        }

        _process?.Dispose();
        _process = null;
        ModuleBase = 0;
    }

    public unsafe bool TryRead<T>(nuint address, out T value) where T : unmanaged
    {
        value = default;
        if (!IsAttached || address < 0x10000 || address > 0x7FFFFFFFFFFF) return false;

        int size = Unsafe.SizeOf<T>();
        fixed (T* ptr = &value)
        {
            return ReadProcessMemory(_processHandle, address, ptr, (nuint)size, out nuint bytesRead) &&
                   bytesRead == (nuint)size;
        }
    }

    public nuint ReadPointerChain(nuint baseAddress, params uint[] offsets)
    {
        nuint current = baseAddress;
        foreach (uint offset in offsets)
        {
            if (!TryRead(current + offset, out nuint next) || next < 0x10000 || next > 0x7FFFFFFFFFFF)
            {
                return 0;
            }
            current = next;
        }
        return current;
    }

    public unsafe bool TryReadAsciiString(nuint address, int maxLength, out string value)
    {
        value = string.Empty;
        if (!IsAttached || address < 0x10000 || address > 0x7FFFFFFFFFFF || maxLength <= 0)
            return false;

        byte[] buffer = new byte[Math.Min(maxLength, 128)];
        fixed (byte* ptr = buffer)
        {
            if (!ReadProcessMemory(_processHandle, address, ptr, (nuint)buffer.Length, out nuint bytesRead) || bytesRead == 0)
                return false;

            int len = Array.IndexOf(buffer, (byte)0, 0, (int)bytesRead);
            if (len < 0) len = (int)bytesRead;
            value = Encoding.ASCII.GetString(buffer, 0, len).Trim();
            return value.Length > 0;
        }
    }

    public void Dispose() => Detach();

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern nint OpenProcess(uint dwDesiredAccess, bool bInheritHandle, int dwProcessId);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern unsafe bool ReadProcessMemory(
        nint hProcess,
        nuint lpBaseAddress,
        void* lpBuffer,
        nuint nSize,
        out nuint lpNumberOfBytesRead);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseHandle(nint hObject);
}