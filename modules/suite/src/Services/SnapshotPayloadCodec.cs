using System;
using System.Buffers;
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.Sqlite;

namespace BlockLogger.Services;

// SQLite stores legacy JSON as TEXT and compressed payloads as BLOB in the same
// column. The version, decoded byte count and checksum precede the Brotli stream.
internal static class SnapshotPayloadCodec
{
    private const int MaxCharacters = 65_536;
    private const int MaxBytes = MaxCharacters * 4;
    private const int HeaderBytes = 16;
    private static ReadOnlySpan<byte> Magic => "BLZ1"u8;
    private static readonly UTF8Encoding Utf8 = new(false, true);

    public static object Encode(string json, bool enabled)
    {
        if (!enabled || json.Length is < 256 or > MaxCharacters) return json;

        byte[] input = Encoding.UTF8.GetBytes(json);
        int maximumStoredBytes = Math.Min(MaxCharacters, input.Length - Math.Max(32, input.Length / 10));
        byte[] scratch = ArrayPool<byte>.Shared.Rent(maximumStoredBytes);
        try
        {
            if (!BrotliEncoder.TryCompress(input, scratch.AsSpan(HeaderBytes, maximumStoredBytes - HeaderBytes),
                    out int compressedBytes, quality: 1, window: 16))
                return json;

            var payload = new byte[HeaderBytes + compressedBytes];
            Magic.CopyTo(payload);
            BinaryPrimitives.WriteInt32LittleEndian(payload.AsSpan(4), input.Length);
            Checksum(input, payload.AsSpan(8, 8));
            scratch.AsSpan(HeaderBytes, compressedBytes).CopyTo(payload.AsSpan(HeaderBytes));
            return payload;
        }
        finally { ArrayPool<byte>.Shared.Return(scratch); }
    }

    public static string Read(SqliteDataReader reader, int ordinal) => reader.GetValue(ordinal) switch
    {
        string text => text,
        byte[] bytes => Decode(bytes),
        _ => throw new InvalidDataException("Snapshot slot data is missing or has an unsupported format.")
    };

    private static string Decode(ReadOnlySpan<byte> payload)
    {
        if (payload.Length <= HeaderBytes || !payload[..4].SequenceEqual(Magic))
            throw new InvalidDataException("Compressed snapshot has an invalid header.");

        int length = BinaryPrimitives.ReadInt32LittleEndian(payload[4..]);
        if (length is < 1 or > MaxBytes || payload.Length >= length)
            throw new InvalidDataException("Compressed snapshot exceeds its size bounds.");

        var output = new byte[length];
        using var decoder = new BrotliDecoder();
        if (decoder.Decompress(payload[HeaderBytes..], output, out int consumed, out int written) != OperationStatus.Done
            || consumed != payload.Length - HeaderBytes || written != length)
            throw new InvalidDataException("Compressed snapshot is truncated or invalid.");

        Span<byte> checksum = stackalloc byte[8];
        Checksum(output, checksum);
        if (!checksum.SequenceEqual(payload.Slice(8, 8)))
            throw new InvalidDataException("Compressed snapshot failed its integrity check.");

        try
        {
            string json = Utf8.GetString(output);
            if (json.Length <= MaxCharacters) return json;
        }
        catch (DecoderFallbackException error)
        {
            throw new InvalidDataException("Compressed snapshot contains invalid UTF-8.", error);
        }
        throw new InvalidDataException("Compressed snapshot exceeds its decoded text limit.");
    }

    private static void Checksum(ReadOnlySpan<byte> input, Span<byte> checksum)
    {
        Span<byte> hash = stackalloc byte[32];
        SHA256.HashData(input, hash);
        hash[..checksum.Length].CopyTo(checksum);
    }
}
