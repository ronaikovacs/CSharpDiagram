using Csd.Core.Contracts;

namespace Csd.Core.Tests;

public class VersionTests
{
    [Fact]
    public void CurrentFormatVersionIsSupported()
    {
        Assert.Contains(FormatVersion.Current, FormatVersion.Supported);
    }

    [Fact]
    public void ProtocolVersionIsSet()
    {
        Assert.False(string.IsNullOrWhiteSpace(ProtocolVersion.Current));
    }
}
