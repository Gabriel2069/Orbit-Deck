using PhoneBox.Agent;
using Xunit;

public class OrbitPowerProfileTests
{
    [Fact]
    public void DefaultAndEcoRoundTrip()
    {
        var dir = Path.Combine(Path.GetTempPath(), "orbit-power-" + Guid.NewGuid().ToString("N"));
        try
        {
            Assert.False(OrbitPowerProfile.Load(dir).Eco);
            OrbitPowerProfile.Save(dir, true);
            Assert.True(OrbitPowerProfile.Load(dir).Eco);
            OrbitPowerProfile.Save(dir, false);
            Assert.False(OrbitPowerProfile.Load(dir).Eco);
            Assert.Single(Directory.GetFiles(dir));
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public void DeskRetainsOriginalCadenceAndEcoReducesIt()
    {
        var desk = new OrbitPowerProfile(false);
        var eco = new OrbitPowerProfile(true);
        Assert.Equal(1000, desk.SampleMilliseconds(null));
        Assert.Equal(2000, desk.ProcessMilliseconds);
        Assert.True(desk.TemperatureAllowed(null));
        Assert.Equal(5000, eco.SampleMilliseconds(null));
        Assert.Equal(10000, eco.ProcessMilliseconds);
        Assert.False(eco.TemperatureAllowed(null));
        Assert.Equal(15000, eco.SampleMilliseconds(null, panelReading: false));
        Assert.Equal(1000, desk.SampleMilliseconds(null, panelReading: false));
    }

    [Fact]
    public void EcoPreservesEnabledCpuRules()
    {
        var eco = new OrbitPowerProfile(true);
        var cfg = new AgentConfig();
        cfg.Rules.Add(new RuleConfig { Enabled = true, When = "cpu-above" });
        cfg.Rules.Add(new RuleConfig { Enabled = true, When = "cpu-temp-above" });
        Assert.Equal(1000, eco.SampleMilliseconds(cfg));
        Assert.True(eco.TemperatureAllowed(cfg));
        Assert.Equal(1000, eco.SampleMilliseconds(cfg, panelReading: false));
        foreach (var rule in cfg.Rules) rule.Enabled = false;
        Assert.Equal(5000, eco.SampleMilliseconds(cfg));
        Assert.False(eco.TemperatureAllowed(cfg));
    }
}
