namespace LearnLuxembourgish.Shared.Services;

public sealed class MicrophonePermissionGuidanceService
{
    public string GetGuidanceMessage(bool isPermissionGranted, string? state = null)
    {
        if (isPermissionGranted)
        {
            return "Microphone access is available. You can continue with your recording.";
        }

        return state switch
        {
            "Denied" => "Microphone access is blocked. Please allow access in your device or browser settings and try again.",
            "Unavailable" => "Microphone access is unavailable on this device right now. Please try again later or use a different device.",
            _ => "Microphone access is required before you can record a pronunciation attempt. Please allow access and try again."
        };
    }

    public bool CanProceed(bool isPermissionGranted) => isPermissionGranted;
}
