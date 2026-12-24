// Sfondo e testi originali delle 27 copertine (record[0x33C..0x454), zlib + base64), presi da un salvataggio al 100%.
using System.IO.Compression;

namespace Nfsu1;

internal static class MagazineLayouts
{
    public const int Offset = 0x33C, Length = 0x118;

    private static readonly byte[] All = Decode(
        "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");

    private static byte[] Decode(string text)
    {
        using var z = new ZLibStream(new MemoryStream(Convert.FromBase64String(text)), CompressionMode.Decompress);
        var o = new MemoryStream();
        z.CopyTo(o);
        return o.ToArray();
    }

    public static ReadOnlySpan<byte> Get(int cover) => All.AsSpan(cover * Length, Length);
}
