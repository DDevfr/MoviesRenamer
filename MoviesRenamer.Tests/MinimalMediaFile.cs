using System.Buffers.Binary;
using System.Text;

namespace MoviesRenamer.Tests;

/// <summary>
/// Construit de minuscules fichiers MKV et MP4 sans image ni son, qui ne contiennent que les
/// métadonnées de leurs pistes : assez pour que MediaInfo et TagLib les lisent réellement, sans
/// versionner de fichier vidéo dans le dépôt.
/// </summary>
internal static class MinimalMediaFile
{
    public static void WriteMkv(string path, params (string? Title, string? Language)[] tracks)
    {
        var header = Element("1A45DFA3", UInt("4286", 1), UInt("42F7", 1), UInt("42F2", 4), UInt("42F3", 8),
            Text("4282", "matroska"), UInt("4287", 4), UInt("4285", 2));
        var info = Element("1549A966", UInt("2AD7B1", 1000000), Float("4489", 1000), Text("4D80", "test"), Text("5741", "test"));
        var entries = new List<byte[]>
        {
            Element("AE", UInt("D7", 1), UInt("73C5", 1), UInt("83", 1), Text("86", "V_MPEG4/ISO/AVC"),
                Element("E0", UInt("B0", 1920), UInt("BA", 1080)))
        };

        for (var i = 0; i < tracks.Length; i++)
        {
            var parts = new List<byte[]> { UInt("D7", (uint)i + 2), UInt("73C5", (uint)i + 2), UInt("83", 2), Text("86", "A_AC3") };
            if (tracks[i].Language != null)
                parts.Add(Text("22B59C", tracks[i].Language!));
            if (!string.IsNullOrEmpty(tracks[i].Title))
                parts.Add(Text("536E", tracks[i].Title!));
            parts.Add(Element("E1", Float("B5", 48000), UInt("9F", 2)));
            entries.Add(Element("AE", [.. parts]));
        }

        var segment = Element("18538067", info, Element("1654AE6B", [.. entries]), Element("1F43B675", UInt("E7", 0)));
        File.WriteAllBytes(path, [.. header, .. segment]);
    }

    public static void WriteMp4(string path, params (string Language, bool Enabled)[] tracks)
    {
        var mvhd = Full("mvhd", 0, Be32(0, 0, 1000, 1000, 0x10000), Be16(0x0100, 0), new byte[8], IdentityMatrix(), new byte[24],
            Be32((uint)tracks.Length + 1));
        var traks = tracks.Select((track, i) => AudioTrak((uint)i + 1, track.Language, track.Enabled)).ToArray();
        var ftyp = Box("ftyp", Encoding.ASCII.GetBytes("isom"), [0, 0, 2, 0], Encoding.ASCII.GetBytes("isommp42"));

        File.WriteAllBytes(path, [.. ftyp, .. Box("moov", [mvhd, .. traks]), .. Box("mdat", new byte[16])]);
    }

    private static byte[] Element(string id, params byte[][] parts)
    {
        var payload = parts.SelectMany(part => part).ToArray();
        var size = new byte[8];
        BinaryPrimitives.WriteInt64BigEndian(size, payload.Length);
        size[0] = 1; // Taille EBML codée sur 8 octets
        return [.. Convert.FromHexString(id), .. size, .. payload];
    }

    private static byte[] UInt(string id, uint value) => Element(id, Be32(value));

    private static byte[] Text(string id, string value) => Element(id, Encoding.UTF8.GetBytes(value));

    private static byte[] Float(string id, float value)
    {
        var bytes = new byte[4];
        BinaryPrimitives.WriteSingleBigEndian(bytes, value);
        return Element(id, bytes);
    }

    private static byte[] Box(string kind, params byte[][] parts)
    {
        var payload = parts.SelectMany(part => part).ToArray();
        return [.. Be32((uint)payload.Length + 8), .. Encoding.ASCII.GetBytes(kind), .. payload];
    }

    private static byte[] Full(string kind, uint flags, params byte[][] parts) => Box(kind, [Be32(flags), .. parts]);

    private static byte[] Be32(params uint[] values)
    {
        var bytes = new byte[values.Length * 4];
        for (var i = 0; i < values.Length; i++)
            BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(i * 4), values[i]);
        return bytes;
    }

    private static byte[] Be16(params ushort[] values)
    {
        var bytes = new byte[values.Length * 2];
        for (var i = 0; i < values.Length; i++)
            BinaryPrimitives.WriteUInt16BigEndian(bytes.AsSpan(i * 2), values[i]);
        return bytes;
    }

    private static byte[] IdentityMatrix() => Be32(0x10000, 0, 0, 0, 0x10000, 0, 0, 0, 0x40000000);

    private static byte[] AudioTrak(uint id, string language, bool enabled)
    {
        var tkhd = Full("tkhd", enabled ? 3u : 2u, Be32(0, 0, id, 0, 1000), new byte[8], Be16(0, 1, 0x0100, 0), IdentityMatrix(), Be32(0, 0));
        var packedLanguage = (ushort)(((language[0] - 0x60) << 10) | ((language[1] - 0x60) << 5) | (language[2] - 0x60));
        var mdhd = Full("mdhd", 0, Be32(0, 0, 48000, 48000), Be16(packedLanguage, 0));
        var hdlr = Full("hdlr", 0, new byte[4], Encoding.ASCII.GetBytes("soun"), new byte[12], Encoding.ASCII.GetBytes("audio\0"));
        byte[] sampleEntry = [.. new byte[6], .. Be16(1), .. new byte[8], .. Be16(2, 16, 0, 0), .. Be32(48000u << 16)];
        var stbl = Box("stbl", Full("stsd", 0, Be32(1), Box("mp4a", sampleEntry)), Full("stts", 0, Be32(0)), Full("stsc", 0, Be32(0)),
            Full("stsz", 0, Be32(0, 0)), Full("stco", 0, Be32(0)));
        var dinf = Box("dinf", Full("dref", 0, Be32(1), Full("url ", 1)));

        return Box("trak", tkhd, Box("mdia", mdhd, hdlr, Box("minf", Full("smhd", 0, new byte[4]), dinf, stbl)));
    }
}
