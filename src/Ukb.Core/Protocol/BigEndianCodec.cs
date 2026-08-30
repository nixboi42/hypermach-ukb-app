using System.Buffers.Binary;

namespace Ukb.Core.Protocol;

public static class BigEndianCodec
{
    public static float ReadSingle(ReadOnlySpan<byte> source)
    {
        if (source.Length < sizeof(int)) throw new ArgumentException("Four bytes are required.", nameof(source));
        return BitConverter.Int32BitsToSingle(BinaryPrimitives.ReadInt32BigEndian(source));
    }

    public static byte[] WriteSingle(float value)
    {
        byte[] result = new byte[sizeof(int)];
        BinaryPrimitives.WriteInt32BigEndian(result, BitConverter.SingleToInt32Bits(value));
        return result;
    }
}
