using System.IO.Compression;
using System.Text;

internal static class ApkManifestReader
{
    private const ushort XmlChunkType = 0x0003;
    private const ushort StringPoolChunkType = 0x0001;
    private const ushort StartElementChunkType = 0x0102;
    private const byte StringValueType = 0x03;
    private const uint Utf8Flag = 0x00000100;

    public static string ReadPackageName(string apkPath)
    {
        using ZipArchive archive = ZipFile.OpenRead(apkPath);
        ZipArchiveEntry entry = archive.GetEntry("AndroidManifest.xml")
            ?? throw new InvalidDataException("APK не містить AndroidManifest.xml.");
        using Stream stream = entry.Open();
        using MemoryStream buffer = new();
        stream.CopyTo(buffer);
        byte[] xml = buffer.ToArray();

        List<string> strings = ReadStringPool(xml);
        string? packageName = ReadPackageAttribute(xml, strings);
        if (string.IsNullOrWhiteSpace(packageName))
            throw new InvalidDataException("Не вдалося прочитати назву пакета з AndroidManifest.xml.");

        return packageName;
    }

    private static List<string> ReadStringPool(byte[] xml)
    {
        (int offset, int documentEnd) = GetXmlChunkBounds(xml);
        while (offset + 8 <= documentEnd)
        {
            ushort type = ReadUInt16(xml, offset);
            ushort headerSize = ReadUInt16(xml, offset + 2);
            uint chunkSize = ReadUInt32(xml, offset + 4);
            if (chunkSize < headerSize || chunkSize > documentEnd - offset)
                throw new InvalidDataException("Некоректний Android binary manifest.");

            if (type == StringPoolChunkType)
            {
                if (headerSize < 28 || chunkSize < headerSize)
                    throw new InvalidDataException("Некоректна таблиця рядків в AndroidManifest.xml.");

                uint stringCount = ReadUInt32(xml, offset + 8);
                uint flags = ReadUInt32(xml, offset + 16);
                uint stringsStart = ReadUInt32(xml, offset + 20);
                if (stringCount > int.MaxValue || stringsStart >= chunkSize)
                    throw new InvalidDataException("Некоректна таблиця рядків в AndroidManifest.xml.");

                int count = (int)stringCount;
                int offsetsStart = checked(offset + headerSize);
                int stringsDataStart = checked(offset + (int)stringsStart);
                List<string> strings = new(count);

                for (int i = 0; i < count; i++)
                {
                    int itemOffset = checked(offsetsStart + i * 4);
                    EnsureRange(xml, itemOffset, 4);
                    uint relativeOffset = ReadUInt32(xml, itemOffset);
                    int stringOffset = checked(stringsDataStart + (int)relativeOffset);
                    strings.Add((flags & Utf8Flag) != 0
                        ? ReadUtf8String(xml, stringOffset)
                        : ReadUtf16String(xml, stringOffset));
                }

                return strings;
            }

            offset = checked(offset + (int)chunkSize);
        }

        throw new InvalidDataException("В AndroidManifest.xml немає таблиці рядків.");
    }

    private static string? ReadPackageAttribute(byte[] xml, IReadOnlyList<string> strings)
    {
        (int offset, int documentEnd) = GetXmlChunkBounds(xml);
        while (offset + 8 <= documentEnd)
        {
            ushort type = ReadUInt16(xml, offset);
            ushort headerSize = ReadUInt16(xml, offset + 2);
            uint chunkSize = ReadUInt32(xml, offset + 4);
            if (chunkSize < headerSize || chunkSize > documentEnd - offset)
                throw new InvalidDataException("Некоректний Android binary manifest.");

            if (type == StartElementChunkType && chunkSize >= 36)
            {
                int elementNameIndex = checked((int)ReadUInt32(xml, offset + 20));
                if (GetString(strings, elementNameIndex) == "manifest")
                {
                    ushort attributeStart = ReadUInt16(xml, offset + 24);
                    ushort attributeSize = ReadUInt16(xml, offset + 26);
                    ushort attributeCount = ReadUInt16(xml, offset + 28);
                    if (attributeSize < 20)
                        throw new InvalidDataException("Некоректні атрибути AndroidManifest.xml.");

                    int attributesOffset = checked(offset + 16 + attributeStart);
                    for (int i = 0; i < attributeCount; i++)
                    {
                        int attributeOffset = checked(attributesOffset + i * attributeSize);
                        EnsureRange(xml, attributeOffset, 20);
                        int nameIndex = checked((int)ReadUInt32(xml, attributeOffset + 4));
                        if (GetString(strings, nameIndex) != "package")
                            continue;

                        int rawValueIndex = unchecked((int)ReadUInt32(xml, attributeOffset + 8));
                        if (rawValueIndex >= 0)
                            return GetString(strings, rawValueIndex);

                        byte valueType = xml[attributeOffset + 15];
                        int valueIndex = unchecked((int)ReadUInt32(xml, attributeOffset + 16));
                        if (valueType == StringValueType)
                            return GetString(strings, valueIndex);
                    }
                }
            }

            offset = checked(offset + (int)chunkSize);
        }

        return null;
    }

    private static (int ChunkStart, int DocumentEnd) GetXmlChunkBounds(byte[] xml)
    {
        if (xml.Length < 8 || ReadUInt16(xml, 0) != XmlChunkType)
            throw new InvalidDataException("AndroidManifest.xml не є binary XML.");

        int headerSize = ReadUInt16(xml, 2);
        uint chunkSize = ReadUInt32(xml, 4);
        if (headerSize < 8 || chunkSize < headerSize || chunkSize > xml.Length)
            throw new InvalidDataException("Некоректний заголовок AndroidManifest.xml.");

        return (headerSize, checked((int)chunkSize));
    }

    private static string ReadUtf8String(byte[] data, int offset)
    {
        _ = ReadLength8(data, ref offset);
        int byteLength = ReadLength8(data, ref offset);
        EnsureRange(data, offset, byteLength);
        return Encoding.UTF8.GetString(data, offset, byteLength);
    }

    private static string ReadUtf16String(byte[] data, int offset)
    {
        int characterLength = ReadLength16(data, ref offset);
        int byteLength = checked(characterLength * 2);
        EnsureRange(data, offset, byteLength);
        return Encoding.Unicode.GetString(data, offset, byteLength);
    }

    private static int ReadLength8(byte[] data, ref int offset)
    {
        EnsureRange(data, offset, 1);
        int first = data[offset++];
        if ((first & 0x80) == 0)
            return first;

        EnsureRange(data, offset, 1);
        return ((first & 0x7f) << 8) | data[offset++];
    }

    private static int ReadLength16(byte[] data, ref int offset)
    {
        int first = ReadUInt16(data, offset);
        offset += 2;
        if ((first & 0x8000) == 0)
            return first;

        int second = ReadUInt16(data, offset);
        offset += 2;
        return ((first & 0x7fff) << 16) | second;
    }

    private static string? GetString(IReadOnlyList<string> strings, int index) =>
        index >= 0 && index < strings.Count ? strings[index] : null;

    private static ushort ReadUInt16(byte[] data, int offset)
    {
        EnsureRange(data, offset, 2);
        return (ushort)(data[offset] | (data[offset + 1] << 8));
    }

    private static uint ReadUInt32(byte[] data, int offset)
    {
        EnsureRange(data, offset, 4);
        return (uint)(data[offset] | (data[offset + 1] << 8) | (data[offset + 2] << 16) | (data[offset + 3] << 24));
    }

    private static void EnsureRange(byte[] data, int offset, int length)
    {
        if (offset < 0 || length < 0 || offset > data.Length - length)
            throw new InvalidDataException("Некоректні дані AndroidManifest.xml в APK.");
    }
}
