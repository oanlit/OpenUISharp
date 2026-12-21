using System.Buffers.Binary;

namespace OpenUISharp.Avalonia.Media.Controls;

/// <summary>
/// Lightweight, zero-dependency audio waveform peak extractor.
/// Decodes real PCM samples for local RIFF/WAVE (.wav) files and provides deterministic fallback envelopes
/// for compressed or remote streams.
/// </summary>
public static class AudioWaveformAnalyzer
{
    /// <summary>
    /// Attempts to extract <paramref name="bucketCount"/> normalized peak amplitudes (<c>0.0..1.0</c>)
    /// from a local PCM WAV file. Returns <c>null</c> if the file is not an uncompressed PCM/IEEE-float WAV.
    /// </summary>
    public static double[]? TryExtractWavPeaks(string localPath, int bucketCount = 64)
    {
        if (bucketCount <= 0 || !File.Exists(localPath))
            return null;

        try
        {
            using var fs = File.OpenRead(localPath);
            Span<byte> header = stackalloc byte[12];
            if (fs.Read(header) < 12) return null;

            // "RIFF" ... "WAVE"
            if (header[0] != (byte)'R' || header[1] != (byte)'I' || header[2] != (byte)'F' || header[3] != (byte)'F' ||
                header[8] != (byte)'W' || header[9] != (byte)'A' || header[10] != (byte)'V' || header[11] != (byte)'E')
            {
                return null;
            }

            ushort audioFormat = 0;
            ushort channels = 0;
            ushort bitsPerSample = 0;
            long dataOffset = -1;
            int dataSize = 0;

            Span<byte> chunkHeader = stackalloc byte[8];
            Span<byte> fmt = stackalloc byte[16];
            while (fs.Read(chunkHeader) == 8)
            {
                var size = BinaryPrimitives.ReadInt32LittleEndian(chunkHeader[4..8]);
                if (size < 0) return null;

                var isFmt = chunkHeader[0] == (byte)'f' && chunkHeader[1] == (byte)'m' &&
                            chunkHeader[2] == (byte)'t' && chunkHeader[3] == (byte)' ';
                var isData = chunkHeader[0] == (byte)'d' && chunkHeader[1] == (byte)'a' &&
                             chunkHeader[2] == (byte)'t' && chunkHeader[3] == (byte)'a';

                if (isFmt && size >= 16)
                {
                    if (fs.Read(fmt) < 16) return null;
                    audioFormat = BinaryPrimitives.ReadUInt16LittleEndian(fmt[0..2]);
                    channels = BinaryPrimitives.ReadUInt16LittleEndian(fmt[2..4]);
                    bitsPerSample = BinaryPrimitives.ReadUInt16LittleEndian(fmt[14..16]);
                    if (size > 16) fs.Seek(size - 16, SeekOrigin.Current);
                }
                else if (isData)
                {
                    dataOffset = fs.Position;
                    dataSize = size;
                    break;
                }
                else
                {
                    fs.Seek(size + (size & 1), SeekOrigin.Current);
                }
            }

            if (dataOffset < 0 || dataSize <= 0 || channels == 0)
                return null;

            // Support PCM (1) 8/16/24/32-bit and IEEE float (3) 32-bit.
            if (audioFormat != 1 && audioFormat != 3)
                return null;

            var bytesPerSample = bitsPerSample / 8;
            if (bytesPerSample is not (1 or 2 or 3 or 4))
                return null;

            var frameSize = bytesPerSample * channels;
            var totalFrames = dataSize / frameSize;
            if (totalFrames <= 0)
                return null;

            var peaks = new double[bucketCount];
            var framesPerBucket = Math.Max(1, totalFrames / bucketCount);
            var sampleStepFrames = Math.Max(1, framesPerBucket / 64); // Sample up to 64 frames per bucket for speed
            var buf = new byte[frameSize];

            var maxPeak = 0.0;
            for (var b = 0; b < bucketCount; b++)
            {
                var startFrame = (long)b * totalFrames / bucketCount;
                var endFrame = Math.Min(totalFrames, (long)(b + 1) * totalFrames / bucketCount);
                var bucketPeak = 0.0;

                for (var f = startFrame; f < endFrame; f += sampleStepFrames)
                {
                    fs.Position = dataOffset + f * frameSize;
                    if (fs.Read(buf, 0, frameSize) < frameSize) break;

                    for (var ch = 0; ch < channels; ch++)
                    {
                        var offset = ch * bytesPerSample;
                        double amp = (audioFormat, bitsPerSample) switch
                        {
                            (1, 8) => Math.Abs((buf[offset] - 128) / 128.0),
                            (1, 16) => Math.Abs(BinaryPrimitives.ReadInt16LittleEndian(buf.AsSpan(offset, 2)) / 32768.0),
                            (1, 24) => Math.Abs(((buf[offset] | (buf[offset + 1] << 8) | ((sbyte)buf[offset + 2] << 16))) / 8388608.0),
                            (1, 32) => Math.Abs(BinaryPrimitives.ReadInt32LittleEndian(buf.AsSpan(offset, 4)) / 2147483648.0),
                            (3, 32) => Math.Abs(BitConverter.ToSingle(buf, offset)),
                            _ => 0.0
                        };
                        if (amp > bucketPeak) bucketPeak = amp;
                    }
                }

                peaks[b] = bucketPeak;
                if (bucketPeak > maxPeak) maxPeak = bucketPeak;
            }

            if (maxPeak > 1e-6)
            {
                for (var i = 0; i < peaks.Length; i++)
                    peaks[i] = Math.Clamp(peaks[i] / maxPeak, 0.08, 1.0);
            }
            else
            {
                Array.Fill(peaks, 0.12);
            }

            return peaks;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Generates a deterministic, organic-looking waveform envelope seeded by <paramref name="seedText"/>
    /// for streams or compressed formats where raw PCM peaks were not pre-scanned.
    /// </summary>
    public static double[] GenerateDeterministicEnvelope(string? seedText, int bucketCount = 64)
    {
        var count = Math.Max(8, bucketCount);
        var hash = 2166136261u;
        if (!string.IsNullOrEmpty(seedText))
        {
            foreach (var ch in seedText)
            {
                hash ^= ch;
                hash *= 16777619u;
            }
        }

        var phase1 = (hash & 0xFF) / 255.0 * Math.PI * 2.0;
        var phase2 = ((hash >> 8) & 0xFF) / 255.0 * Math.PI * 2.0;
        var phase3 = ((hash >> 16) & 0xFF) / 255.0 * Math.PI * 2.0;

        var result = new double[count];
        for (var i = 0; i < count; i++)
        {
            var t = (double)i / (count - 1);
            var env = Math.Sin(t * Math.PI) * 0.45 + 0.55; // Gentle fade at start/end
            var wave = 0.48
                + 0.24 * Math.Sin(i * 0.37 + phase1)
                + 0.16 * Math.Cos(i * 0.83 + phase2)
                + 0.12 * Math.Sin(i * 1.49 + phase3);
            result[i] = Math.Clamp(wave * env, 0.14, 0.98);
        }
        return result;
    }
}
