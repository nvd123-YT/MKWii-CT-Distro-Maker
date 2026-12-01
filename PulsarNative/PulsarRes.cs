namespace Pulsar_Pack_Creator;

public static class PulsarRes
{
    private static string PathFor(string name) => Path.Combine(AppContext.BaseDirectory, "Resources", name);

    public static string BMG => File.ReadAllText(PathFor("BMG.txt"));
    public static byte[] Code => File.ReadAllBytes(PathFor("Code.pul"));
    public static byte[] CommonAssets => File.ReadAllBytes(PathFor("CommonAssets.szs"));
    public static byte[] Loader => File.ReadAllBytes(PathFor("Loader.pul"));
    public static string MAP => File.ReadAllText(PathFor("MAP.txt"));
    public static byte[] RaceAssets => File.ReadAllBytes(PathFor("RaceAssets.szs"));
    public static byte[] UIAssets => File.ReadAllBytes(PathFor("UIAssets.szs"));
    public static string XML => File.ReadAllText(PathFor("Base.xml"));
    public static string Versions => File.ReadAllText(PathFor("versions.txt"));
}