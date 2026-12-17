// A typed request while the Team component is open goes to the integrated runtime, not the ask lane
// or the HiKlickey CLI. The original lanes stay in place for every other island component.

using HiKlickey.Core.Agents;
using HiKlickey.Core.Configuration;
using HiKlickey.Core.Platform;
using HiKlickey.Core.Providers;

namespace HiKlickey.Core.Companion;

public sealed partial class CompanionManager
{
    private CancellationTokenSource? teamRuntimeCancellation;
    private static readonly TimeSpan TeamReplyWait = TimeSpan.FromSeconds(90);

    /// <summary>The Team island's composer. The ask lane and the CLI agent are not started.</summary>
    public void SubmitTeamInstruction(string text)
    {
        var trimmedText = text.Trim();
        if (trimmedText.Length == 0) return;
        lastQuestionWasTyped = true;
        LastTranscript = trimmedText;
        AppLog.Write($"team: typed request ({trimmedText.Length} chars)");
        InterruptCurrentAnswer(includingAgentWork: true);
        var cancellation = new CancellationTokenSource();
        teamRuntimeCancellation = cancellation;
        _ = SendInstructionToTeamRuntimeAsync(trimmedText, cancellation);
    }

    private void CancelTeamRuntimeWait()
    {
        teamRuntimeCancellation?.Cancel();
        teamRuntimeCancellation = null;
    }

    private async Task SendInstructionToTeamRuntimeAsync(string text, CancellationTokenSource cancellation)
    {
        var cancellationToken = cancellation.Token;
        services.MainThread.Post(() =>
        {
            VoiceState = CompanionVoiceState.Processing;
            AgentActivityText = "looking at your screen…";
        });
        try
        {
            var client = HttpClients.Shared;
            var root = AgentRuntimeEndpoints.DefaultBase;
            var instruction = await InstructionWithScreenAsync(client, root, text, cancellationToken).ConfigureAwait(false);
            services.MainThread.Post(() => AgentActivityText = "sending to the team…");
            var listed = await AgentRuntimeConversation.ListBotsAsync(client, root, cancellationToken).ConfigureAwait(false);
            if (listed.Failure is not null)
            {
                FinishTeamTurn(text, listed.Failure, "error");
                return;
            }
            var bot = AgentRuntimeConversation.ChooseBot(listed.Bots);
            if (bot is null)
            {
                FinishTeamTurn(text, "the team has no agent yet. create one in the workspace, then ask again.", "error");
                return;
            }

            string? anchor = null;
            if (bot.Value.ThreadId is { } existingThread)
            {
                var before = await AgentRuntimeConversation.ReadMessagesAsync(client, root, existingThread, cancellationToken).ConfigureAwait(false);
                if (before.Page.Read) anchor = before.Page.LastMessageId;
            }

            var sent = await AgentRuntimeConversation.SendAsync(client, root, bot.Value.Id, instruction, cancellationToken).ConfigureAwait(false);
            if (!sent.Accepted)
            {
                FinishTeamTurn(text, sent.Failure ?? "the team did not accept that.", "error");
                return;
            }

            var threadId = sent.ThreadId ?? bot.Value.ThreadId;
            var after = sent.MessageId ?? anchor;
            if (threadId is null || (sent.MessageId is null && anchor is null))
            {
                FinishTeamTurn(text, "the team accepted it. open Team to read the reply.", "accepted");
                return;
            }

            services.MainThread.Post(() => AgentActivityText = "the team is working…");
            var deadline = DateTimeOffset.UtcNow + TeamReplyWait;
            while (DateTimeOffset.UtcNow < deadline)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var page = await AgentRuntimeConversation.ReadMessagesAsync(client, root, threadId, cancellationToken).ConfigureAwait(false);
                if (page.Page.Read && AgentRuntimeConversation.ReplyAfter(page.Body, after) is { } reply)
                {
                    FinishTeamTurn(text, reply.Text, "completed", threadId);
                    try { await SpeakWholeReplyAsync(reply.Text, cancellationToken).ConfigureAwait(false); }
                    catch (OperationCanceledException) { throw; }
                    catch (Exception error) { AppLog.Write($"team: could not speak the reply ({error.GetType().Name})"); }
                    services.MainThread.Post(() =>
                    {
                        if (cancellationToken.IsCancellationRequested) return;
                        VoiceState = CompanionVoiceState.Idle;
                        AgentActivityText = null;
                    });
                    return;
                }
                await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken).ConfigureAwait(false);
            }
            FinishTeamTurn(text, "the team accepted it and is still working. open Team to watch it.", "accepted", threadId);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception error)
        {
            AppLog.Write($"team: request failed ({error.GetType().Name})");
            FinishTeamTurn(text, "the team runtime could not take that request.", "error");
        }
        finally
        {
            services.MainThread.Post(() =>
            {
                if (teamRuntimeCancellation == cancellation) teamRuntimeCancellation = null;
            });
        }
    }

    /// <summary>
    /// One capture of the cursor's screen, uploaded only because this send asked for it.
    /// A capture or upload that fails leaves the words to go on their own.
    /// </summary>
    private async Task<string> InstructionWithScreenAsync(HttpClient client, Uri root, string text, CancellationToken cancellationToken)
    {
        CompanionScreenCapture? capture;
        try
        {
            capture = await services.ScreenCapture.CaptureCursorScreenAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception error)
        {
            AppLog.Write($"team: no screenshot ({error.GetType().Name})");
            return text;
        }
        if (capture is null)
        {
            AppLog.Write("team: no screenshot");
            return text;
        }

        var uploaded = await AgentRuntimeConversation.UploadImageAsync(client, root, capture.ImageData, capture.MimeType, cancellationToken).ConfigureAwait(false);
        if (!uploaded.Saved || uploaded.Path is null)
        {
            AppLog.Write($"team: screenshot not attached ({uploaded.Failure})");
            return text;
        }

        var (pointerX, pointerY) = capture.ScreenshotPoint(services.Screens.CursorPosition());
        string? windowTitle = null;
        string? appName = null;
        try
        {
            if (services.FrontmostApp.CurrentWithoutUrl() is { } front)
            {
                windowTitle = front.WindowTitle;
                appName = front.DisplayName ?? front.ProcessName;
            }
        }
        catch (Exception error)
        {
            AppLog.Write($"team: front window unread ({error.GetType().Name})");
        }

        AppLog.Write($"team: screen attached ({capture.ImageData.Length / 1024} KB)");
        return AgentRuntimeConversation.ComposeInstruction(
            text,
            uploaded.Path,
            AgentRuntimeConversation.ScreenNote(capture.ScreenshotWidthInPixels, capture.ScreenshotHeightInPixels, (int)pointerX, (int)pointerY, windowTitle, appName));
    }

    private void FinishTeamTurn(string request, string text, string status, string? threadId = null)
    {
        AppLog.Write($"team: {status} ({text.Length} chars)");
        services.MainThread.Post(() =>
        {
            var summary = new HiKlickeyAgentResultSummary(threadId ?? "", request.Length > 60 ? request[..60] : request, text, [], status, DateTimeOffset.Now);
            LastAgentResult = summary;
            ShowAgentResult(summary);
            RememberExchange(request, text);
            if (status != "completed")
            {
                VoiceState = CompanionVoiceState.Idle;
                AgentActivityText = null;
            }
        });
    }
}
