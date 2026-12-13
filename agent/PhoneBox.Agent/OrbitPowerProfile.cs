namespace PhoneBox.Agent;

/// <summary>Orbit Desk's local Mac power preference. Gaming is a graceful exit,
/// not a background profile; opening the app again resumes the last live profile.</summary>
public sealed record OrbitPowerProfile(bool Eco)
{
    internal const string FileName = "orbit-power-mode";
    internal static OrbitPowerProfile Load(string dir)
    {
        try { return new(File.ReadAllText(Path.Combine(dir, FileName)).Trim() == "eco"); }
        catch (IOException) { return new(false); }
        catch (UnauthorizedAccessException) { return new(false); }
    }

    internal static void Save(string dir, bool eco)
    {
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, FileName);
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temp, eco ? "eco\n" : "desk\n");
            File.Move(temp, path, overwrite: true);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }

    // Explicit user rules remain authoritative over the resource-saving profile.
    internal int SampleMilliseconds(AgentConfig? cfg, bool panelReading = true) =>
        !Eco || cfg?.Rules.Any(r => r.Enabled && (r.When is "cpu-above" or "cpu-temp-above")) == true
            ? 1000 : panelReading ? 5000 : 15000;
    internal bool TemperatureAllowed(AgentConfig? cfg) =>
        !Eco || cfg?.Rules.Any(r => r.Enabled && r.When == "cpu-temp-above") == true;
    internal int ProcessMilliseconds => Eco ? 10000 : 2000;
}
