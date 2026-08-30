namespace Ukb.Core.Protocol;

public static class UkbProtocol
{
    public const int SerialBaudRate = 115200;
    public const int DataBits = 8;
    public const int SutCadenceMilliseconds = 100;
    public const byte CommandHeader = 0xAA;
    public const byte SitStartCode = 0x20;
    public const byte SutStartCode = 0x22;
    public const byte StopCode = 0x24;
    public const byte DataHeader = 0xAB;
    public const byte StatusHeader = 0xAA;
    public const byte Footer1 = 0x0D;
    public const byte Footer2 = 0x0A;

    public static byte AdditiveChecksum(ReadOnlySpan<byte> bytes)
    {
        byte checksum = 0;
        foreach (byte value in bytes) checksum = unchecked((byte)(checksum + value));
        return checksum;
    }

    public static bool HasValidChecksum(ReadOnlySpan<byte> frame, int checksumOffset) => checksumOffset >= 0 && checksumOffset < frame.Length && AdditiveChecksum(frame[..checksumOffset]) == frame[checksumOffset];
}
