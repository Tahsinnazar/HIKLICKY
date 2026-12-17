using OpenClicky.Core.Companion;

namespace OpenClicky.Core.Tests.Companion;

public class AskCapturePresentationTests
{
    [Fact]
    public void IdleKeepsTheMeterOff()
    {
        var shown = AskCapturePresentation.From(isPreparing: false, isRecording: false, isFinalizing: false);
        Assert.Equal(CompanionVoiceState.Idle, shown.Voice);
        Assert.False(shown.MicrophoneStarting);
        Assert.False(shown.ShowsLevelMeter);
    }

    [Fact]
    public void TheKeyDownAcknowledgesBeforeTheMicrophoneOpens()
    {
        var shown = AskCapturePresentation.From(isPreparing: true, isRecording: false, isFinalizing: false);
        Assert.Equal(CompanionVoiceState.Processing, shown.Voice);
        Assert.True(shown.MicrophoneStarting);
        Assert.False(shown.ShowsLevelMeter);
    }

    [Fact]
    public void RecordingFlaggedBeforeTheSessionReturnsIsStillStarting()
    {
        // BuddyDictationManager raises IsRecording before StartRecognitionSessionAsync returns.
        var shown = AskCapturePresentation.From(isPreparing: true, isRecording: true, isFinalizing: false);
        Assert.True(shown.MicrophoneStarting);
        Assert.NotEqual(CompanionVoiceState.Listening, shown.Voice);
        Assert.False(shown.ShowsLevelMeter);
    }

    [Fact]
    public void ListeningAndTheMeterStartTogetherWhenCaptureIsOpen()
    {
        var shown = AskCapturePresentation.From(isPreparing: false, isRecording: true, isFinalizing: false);
        Assert.Equal(CompanionVoiceState.Listening, shown.Voice);
        Assert.False(shown.MicrophoneStarting);
        Assert.True(shown.ShowsLevelMeter);
    }

    [Fact]
    public void ReleasingBeforeTheSessionOpensReturnsToIdleWithTheMeterOff()
    {
        var starting = AskCapturePresentation.From(isPreparing: true, isRecording: true, isFinalizing: false);
        var released = AskCapturePresentation.From(isPreparing: false, isRecording: false, isFinalizing: false);
        Assert.True(starting.MicrophoneStarting);
        Assert.Equal(CompanionVoiceState.Idle, released.Voice);
        Assert.False(released.ShowsLevelMeter);
    }

    [Fact]
    public void FinalizingStopsTheMeterAndKeepsTheWordsPhase()
    {
        var shown = AskCapturePresentation.From(isPreparing: false, isRecording: false, isFinalizing: true);
        Assert.Equal(CompanionVoiceState.Processing, shown.Voice);
        Assert.False(shown.ShowsLevelMeter);
    }
}
