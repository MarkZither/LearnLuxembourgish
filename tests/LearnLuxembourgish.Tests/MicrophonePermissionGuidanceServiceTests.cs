using LearnLuxembourgish.Shared.Services;

namespace LearnLuxembourgish.Tests;

public class MicrophonePermissionGuidanceServiceTests
{
    [Fact]
    public void GetGuidanceMessage_ReturnsGrantedMessage_WhenPermissionGranted()
    {
        var service = new MicrophonePermissionGuidanceService();
        var message = service.GetGuidanceMessage(true);
        Assert.Contains("available", message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void GetGuidanceMessage_ReturnsDeniedMessage_WhenStateIsDenied()
    {
        var service = new MicrophonePermissionGuidanceService();
        var message = service.GetGuidanceMessage(false, "Denied");
        Assert.Contains("blocked", message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void GetGuidanceMessage_ReturnsUnavailableMessage_WhenStateIsUnavailable()
    {
        var service = new MicrophonePermissionGuidanceService();
        var message = service.GetGuidanceMessage(false, "Unavailable");
        Assert.Contains("unavailable", message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void GetGuidanceMessage_ReturnsDefaultMessage_WhenStateIsUnknown()
    {
        var service = new MicrophonePermissionGuidanceService();
        var message = service.GetGuidanceMessage(false);
        Assert.Contains("required", message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void CanProceed_ReturnsTrue_WhenPermissionGranted()
    {
        var service = new MicrophonePermissionGuidanceService();
        Assert.True(service.CanProceed(true));
    }

    [Fact]
    public void CanProceed_ReturnsFalse_WhenPermissionNotGranted()
    {
        var service = new MicrophonePermissionGuidanceService();
        Assert.False(service.CanProceed(false));
    }
}
