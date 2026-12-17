//
//  AskCapturePresentation.cs
//  OpenClicky
//
//  What the island may show between the talk key going down and the first words.
//  The microphone session is the only capture: Listening and the level meter wait
//  until that session is open. Preparing (including the moment recording is flagged
//  before the session returns) stays a starting state.
//

namespace OpenClicky.Core.Companion;

/// <summary>Island voice, the starting label, and whether the level meter may move.</summary>
public readonly record struct AskCapturePresentation(CompanionVoiceState Voice, bool MicrophoneStarting, bool ShowsLevelMeter)
{
    /// <summary>
    /// <paramref name="isRecording"/> is raised before the recognition session finishes opening, so it
    /// counts as capture only once <paramref name="isPreparing"/> has cleared.
    /// </summary>
    public static AskCapturePresentation From(bool isPreparing, bool isRecording, bool isFinalizing)
    {
        if (isFinalizing) return new(CompanionVoiceState.Processing, false, false);
        var captureOpen = isRecording && !isPreparing;
        if (captureOpen) return new(CompanionVoiceState.Listening, false, true);
        if (isPreparing || isRecording) return new(CompanionVoiceState.Processing, true, false);
        return new(CompanionVoiceState.Idle, false, false);
    }
}
