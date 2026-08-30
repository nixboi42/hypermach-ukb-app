using Ukb.Core.Models;
using System.Runtime.InteropServices;

namespace Ukb.Core.Protocol;

public enum UkbFrameKind { Emergency, Pyro, SitTelemetry, SutStatus }

public sealed record UkbFrame(UkbFrameKind Kind, byte[] Bytes);

public static class UkbFrameCodec
{
    public const byte EmergencyHeader = 0xEE;
    public const byte PyroHeader = 0xDD;
    public const byte TelemetryHeader = UkbProtocol.DataHeader;
    public const byte StatusHeader = UkbProtocol.StatusHeader;

    public static PyroMeasurements ParsePyro(ReadOnlySpan<byte> frame)
    {
        Require(frame, 11, PyroHeader);
        return new(
            ReadUInt16(frame, 1) / 100d,
            ReadUInt16(frame, 3) / 100d,
            ReadUInt16(frame, 5) / 1000d,
            ReadUInt16(frame, 7) / 1000d);
    }

    public static TelemetrySample ParseSitTelemetry(ReadOnlySpan<byte> frame, double timeMilliseconds)
    {
        Require(frame, 36, TelemetryHeader);
        return new(
            timeMilliseconds,
            BigEndianCodec.ReadSingle(frame.Slice(1, 4)),
            BigEndianCodec.ReadSingle(frame.Slice(5, 4)),
            BigEndianCodec.ReadSingle(frame.Slice(21, 4)),
            BigEndianCodec.ReadSingle(frame.Slice(25, 4)),
            BigEndianCodec.ReadSingle(frame.Slice(29, 4)),
            BigEndianCodec.ReadSingle(frame.Slice(9, 4)),
            BigEndianCodec.ReadSingle(frame.Slice(13, 4)),
            BigEndianCodec.ReadSingle(frame.Slice(17, 4)));
    }

    public static byte[] EncodeScenario(ScenarioSample sample)
    {
        byte[] frame = new byte[36];
        frame[0] = TelemetryHeader;
        Write(frame, 1, sample.Altitude);
        Write(frame, 5, sample.Pressure);
        Write(frame, 9, sample.AccelerationX);
        Write(frame, 13, sample.AccelerationY);
        Write(frame, 17, sample.AccelerationZ);
        Write(frame, 21, sample.AngleX);
        Write(frame, 25, sample.AngleY);
        Write(frame, 29, sample.AngleZ);
        frame[33] = UkbProtocol.AdditiveChecksum(frame.AsSpan(0, 33));
        frame[34] = UkbProtocol.Footer1;
        frame[35] = UkbProtocol.Footer2;
        return frame;
    }

    public static string EmergencyMessage(byte code) => code switch
    {
        1 => "Pyro 1 Aşırı Voltaj Gerçekleşti",
        2 => "Pyro 2 Aşırı Voltaj Gerçekleşti",
        3 => "Aşırı Akım Gerçekleşti",
        4 => "Direnç Aşırı Voltaj Gerçekleşti",
        _ => $"Bilinmeyen EE hatası (Kod: 0x{code:X2})"
    };

    private static ushort ReadUInt16(ReadOnlySpan<byte> value, int offset) =>
        (ushort)((value[offset] << 8) | value[offset + 1]);

    private static void Write(Span<byte> target, int offset, double value) =>
        BigEndianCodec.WriteSingle((float)value).CopyTo(target[offset..]);

    private static void Require(ReadOnlySpan<byte> frame, int length, byte header)
    {
        if (frame.Length != length || frame[0] != header || frame[^2] != 0x0D || frame[^1] != 0x0A)
            throw new FormatException($"Invalid 0x{header:X2} frame.");
    }
}

public sealed class UkbStreamFramer
{
    private readonly bool _acceptTelemetry;
    private readonly bool _acceptStatus;
    private readonly List<byte> _buffer = [];

    public UkbStreamFramer(bool acceptTelemetry, bool acceptStatus)
    {
        _acceptTelemetry = acceptTelemetry;
        _acceptStatus = acceptStatus;
    }

    public IReadOnlyList<UkbFrame> Append(ReadOnlySpan<byte> input)
    {
        foreach (byte value in input) _buffer.Add(value);
        List<UkbFrame> frames = [];
        while (_buffer.Count > 0)
        {
            (UkbFrameKind kind, int length)? candidate = Header(_buffer[0]);
            if (candidate is null)
            {
                _buffer.RemoveAt(0);
                continue;
            }

            int length = candidate.Value.length;
            if (_buffer.Count < length) break;
            if (_buffer[length - 2] != UkbProtocol.Footer1 || _buffer[length - 1] != UkbProtocol.Footer2)
            {
                _buffer.RemoveAt(0);
                continue;
            }

            ReadOnlySpan<byte> candidateBytes = CollectionsMarshal.AsSpan(_buffer)[..length];
            if ((candidate.Value.kind == UkbFrameKind.SitTelemetry && !UkbProtocol.HasValidChecksum(candidateBytes, 33)) ||
                (candidate.Value.kind == UkbFrameKind.SutStatus && !UkbProtocol.HasValidChecksum(candidateBytes, 3)))
            {
                _buffer.RemoveAt(0);
                continue;
            }

            frames.Add(new(candidate.Value.kind, _buffer.GetRange(0, length).ToArray()));
            _buffer.RemoveRange(0, length);
        }
        return frames;
    }

    public void Reset() => _buffer.Clear();

    private (UkbFrameKind kind, int length)? Header(byte value) => value switch
    {
        UkbFrameCodec.EmergencyHeader => (UkbFrameKind.Emergency, 4),
        UkbFrameCodec.PyroHeader => (UkbFrameKind.Pyro, 11),
        UkbFrameCodec.TelemetryHeader when _acceptTelemetry => (UkbFrameKind.SitTelemetry, 36),
        UkbFrameCodec.StatusHeader when _acceptStatus => (UkbFrameKind.SutStatus, 6),
        _ => null
    };
}
