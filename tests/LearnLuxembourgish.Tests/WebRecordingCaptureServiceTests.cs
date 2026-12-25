extern alias LearnLuxembourgishWeb;

using LearnLuxembourgishWeb::LearnLuxembourgish.Web.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.JSInterop;
using Moq;

namespace LearnLuxembourgish.Tests;

public sealed class WebRecordingCaptureServiceTests
{
    [Fact]
    public async Task StartAndStopRecording_UseOneSessionAndReturnWavStream()
    {
        var wavBytes = new byte[] { 0x52, 0x49, 0x46, 0x46, 0x00 };
        var (service, module) = CreateService();
        var startSessionKey = string.Empty;
        var stopSessionKey = string.Empty;

        module
            .Setup(reference => reference.InvokeAsync<bool>(
                "startRecording",
                It.IsAny<CancellationToken>(),
                It.IsAny<object?[]?>()))
            .Callback<string, CancellationToken, object?[]?>((_, _, arguments) =>
                startSessionKey = Assert.IsType<string>(arguments![0]))
            .Returns(ValueTask.FromResult(true));
        var streamReference = new Mock<IJSStreamReference>();
        streamReference
            .Setup(reference => reference.OpenReadStreamAsync(
                It.IsAny<long>(),
                It.IsAny<CancellationToken>()))
            .Returns(ValueTask.FromResult<Stream>(new MemoryStream(wavBytes)));

        module
            .Setup(reference => reference.InvokeAsync<IJSStreamReference?>(
                "stopRecording",
                It.IsAny<CancellationToken>(),
                It.IsAny<object?[]?>()))
            .Callback<string, CancellationToken, object?[]?>((_, _, arguments) =>
                stopSessionKey = Assert.IsType<string>(arguments![0]))
            .Returns(ValueTask.FromResult<IJSStreamReference?>(streamReference.Object));

        var started = await service.StartRecordingAsync();
        var stream = await service.StopRecordingAsync();

        Assert.True(started);
        Assert.Equal(startSessionKey, stopSessionKey);
        Assert.NotNull(stream);
        await using (stream)
        {
            using var copy = new MemoryStream();
            await stream.CopyToAsync(copy);
            Assert.Equal(wavBytes, copy.ToArray());
        }
    }

    [Fact]
    public async Task JavaScriptCaptureFailure_PropagatesFailedStartState()
    {
        var (service, module) = CreateService();
        module
            .Setup(reference => reference.InvokeAsync<bool>(
                "startRecording",
                It.IsAny<CancellationToken>(),
                It.IsAny<object?[]?>()))
            .ThrowsAsync(new JSException("Permission denied."));

        var started = await service.StartRecordingAsync();

        Assert.False(started);
    }

    [Theory]
    [InlineData("granted", true)]
    [InlineData("denied", false)]
    [InlineData("prompt", false)]
    [InlineData("unavailable", false)]
    public async Task PermissionState_OnlyReportsGrantedStateAsAvailable(string state, bool expected)
    {
        var (service, module) = CreateService();
        module
            .Setup(reference => reference.InvokeAsync<string?>(
                "getMicrophonePermissionState",
                It.IsAny<CancellationToken>(),
                It.IsAny<object?[]?>()))
            .Returns(ValueTask.FromResult<string?>(state));

        var granted = await service.IsPermissionGrantedAsync();

        Assert.Equal(expected, granted);
    }

    [Fact]
    public async Task DisposeAsync_ReleasesTheIsolatedBrowserSession()
    {
        var (service, module) = CreateService();
        module
            .Setup(reference => reference.InvokeAsync<bool>(
                "isRecording",
                It.IsAny<CancellationToken>(),
                It.IsAny<object?[]?>()))
            .Returns(ValueTask.FromResult(false));
        await service.IsRecordingAsync();

        await service.DisposeAsync();

        Assert.Contains(module.Invocations, invocation =>
            invocation.Method.Name == nameof(IJSObjectReference.InvokeAsync)
            && invocation.Arguments[0] is string identifier
            && identifier == "disposeSession");
        module.Verify(reference => reference.DisposeAsync(), Times.Once);
    }

    private static (WebRecordingCaptureService Service, Mock<IJSObjectReference> Module) CreateService()
    {
        var jsRuntime = new Mock<IJSRuntime>();
        var module = new Mock<IJSObjectReference>();
        jsRuntime
            .Setup(runtime => runtime.InvokeAsync<IJSObjectReference>(
                "import",
                It.IsAny<CancellationToken>(),
                It.IsAny<object?[]?>()))
            .Returns(ValueTask.FromResult(module.Object));

        return (
            new WebRecordingCaptureService(
                jsRuntime.Object,
                NullLogger<WebRecordingCaptureService>.Instance),
            module);
    }
}
