// Code authored by Dean Edis (DeanTheCoder).
// Anyone is free to copy, modify, use, compile, or distribute this software,
// for any purpose. The software is provided as is, without warranty of any kind.

using System.IO;
using System.IO.Compression;
using Newtonsoft.Json;

namespace G33kShell.Desktop.Console.Screensavers.GoldenAxe;

/// <summary>
/// Reads the bundled Brotli JSON assets and the original loose JSON format.
/// </summary>
internal static class ArcadeJson
{
    internal static bool Exists(string path) => File.Exists(path + ".br") || File.Exists(path);

    internal static T Read<T>(string path)
    {
        var packed = path + ".br";
        using Stream stream = File.Exists(packed)
            ? new BrotliStream(File.OpenRead(packed), CompressionMode.Decompress)
            : File.OpenRead(path);
        using var text = new StreamReader(stream);
        using var reader = new JsonTextReader(text);
        return JsonSerializer.CreateDefault().Deserialize<T>(reader);
    }
}
