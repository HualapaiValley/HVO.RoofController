using HVO.RoofControllerV4.Client;
using HVO.RoofControllerV4.Common.Models;
using HVO.RoofControllerV4.Web.Sessions;

namespace HVO.RoofControllerV4.Web.Roof;

/// <summary>How much a notice matters: it colours the notice.</summary>
public enum WebRoofNoticeLevel
{
    Info,
    Warning,
    Danger
}

/// <summary>Something the page tells the person: the answer to a command, or what the status feed reported.</summary>
public sealed record WebRoofNotice(string Text, WebRoofNoticeLevel Level, DateTimeOffset At);

/// <summary>What one page shows of the roof, at one moment. A new view replaces it on every change.</summary>
public sealed record WebRoofView
{
    /// <summary>The view before the page's live connection started the console: nothing is offered yet.</summary>
    public static WebRoofView NotStarted { get; } = new()
    {
        OpenBlock = WebRoofConsole.NotStarted,
        CloseBlock = WebRoofConsole.NotStarted,
        ClearFaultBlock = WebRoofConsole.NotStarted
    };

    /// <summary>False until the page's live connection has started the console (never while prerendering).</summary>
    public bool IsStarted { get; init; }

    /// <summary>True while the page has the person's open session.</summary>
    public bool HasSession { get; init; }

    /// <summary>
    /// What Stop does once the person's session has ended (<see cref="WebStopTexts.AfterSessionEnds"/>): it still works
    /// with the web UI's Stop key, and may be refused without it.
    /// </summary>
    public string StopAfterSessionEnds { get; init; } = WebStopTexts.AfterSessionEnds(stopOutlastsSessions: false);

    /// <summary>True when the person's role allows Open, Close and Clear fault (the controller still decides).</summary>
    public bool CanOperate { get; init; }

    /// <summary>The newest status, or null before the first.</summary>
    public RoofStatusResponse? Status { get; init; }

    public RoofStatusFeedState FeedState { get; init; }

    /// <summary>"live", "STALE", "connecting", "reconnecting", "refused" or "not connected".</summary>
    public string FeedLabel { get; init; } = "not connected";

    /// <summary>
    /// When the status shown may have stopped being the roof's: the feed went quiet or dropped, or the status is a single
    /// read while the feed is not live. Null while the status is live, and before the first.
    /// </summary>
    public DateTimeOffset? StaleSince { get; init; }

    /// <summary>True when there is no status, or the one shown is only the last known state.</summary>
    public bool IsStale => Status is null || StaleSince is not null;

    /// <summary>Why the status is missing or stale, or null while it is live.</summary>
    public string? FeedBanner { get; init; }

    /// <summary>True when the controller refused the session's status feed.</summary>
    public bool FeedRefused { get; init; }

    /// <summary>The command on its way ("Sending Open…"), or null.</summary>
    public string? Busy { get; init; }

    public bool CommandInFlight => Busy is not null;

    /// <summary>Why Open is not offered; null when it is.</summary>
    public string? OpenBlock { get; init; }

    /// <summary>Why Close is not offered; null when it is.</summary>
    public string? CloseBlock { get; init; }

    /// <summary>Why Clear fault is not offered; null when it is.</summary>
    public string? ClearFaultBlock { get; init; }

    /// <summary>True while this page renews the operator lease of a motion it started.</summary>
    public bool HoldsLease { get; init; }

    /// <summary>
    /// The safety override question the page asks before it sends Open, while the conditions are not Safe and the
    /// controller's interlock asks for an override (Warn mode); null when it asks nothing. Open is sent with the override
    /// only once the person confirms (<see cref="WebRoofConsole.OpenWithSafetyOverrideAsync"/>).
    /// </summary>
    public RoofSafetyOverrideQuestion? SafetyQuestion { get; init; }

    /// <summary>The newest notices, newest first.</summary>
    public IReadOnlyList<WebRoofNotice> Notices { get; init; } = [];

    /// <summary>The Alpaca command state (#220), or null without a status or from a controller that does not report it.</summary>
    public WebAlpacaView? Alpaca { get; init; }

    /// <summary>
    /// What this person is told about their operator lease, on every page: that they stepped away by granting an override
    /// (<see cref="RoofAlpacaText.DescribeSteppedAway"/>), the warning in its last minute before it idles out, or
    /// <see cref="RoofAlpacaText.MayNowMove"/> once it did; null otherwise.
    /// </summary>
    public string? AlpacaLeaseNotice { get; init; }
}

/// <summary>
/// The Alpaca command state as one page shows it (#220): which commands the controller accepts, the human Stop hold, the
/// operator lease, override grants, alerts and warnings, and what this person may do about them (the controller still
/// decides). In the words every client shares (<see cref="RoofAlpacaText"/>).
/// </summary>
public sealed record WebAlpacaView
{
    /// <summary>The controller's state, as the newest status carried it.</summary>
    public RoofAlpacaStatus State { get; init; } = new();

    /// <summary>"Alpaca commands are off", "Alpaca may close the roof (never open it)".</summary>
    public string Mode { get; init; } = string.Empty;

    /// <summary>True while commands are off and there is no grant, alert or warning: the panel is the mode alone.</summary>
    public bool Compact { get; init; }

    /// <summary>The human Stop hold while it is set and commands are on; null otherwise.</summary>
    public string? Hold { get; init; }

    /// <summary>Who holds the operator lease while commands are on; null when nobody does, or commands are off.</summary>
    public string? Lease { get; init; }

    /// <summary>True when "Allow Alpaca again" is offered: the hold is shown and the person is an operator.</summary>
    public bool CanClearHold { get; init; }

    /// <summary>True when the person may revoke a grant (an operator).</summary>
    public bool CanRevoke { get; init; }

    /// <summary>The grants in force, in words, each with its kind.</summary>
    public IReadOnlyList<WebAlpacaGrantView> Grants { get; init; } = [];

    /// <summary>The alerts, newest first.</summary>
    public IReadOnlyList<WebAlpacaAlertView> Alerts { get; init; } = [];

    /// <summary>The grant question asked before an override is granted; null when none is asked.</summary>
    public WebAlpacaGrantQuestion? Question { get; init; }

    /// <summary>The Alpaca request on its way ("Sending Allow Alpaca again…"), or null.</summary>
    public string? Busy { get; init; }
}

/// <summary>A grant in force, as a page shows it.</summary>
public sealed record WebAlpacaGrantView(RoofAlpacaCommandKind Kind, string Text);

/// <summary>An alert, as a page shows it, with what the person may do about it.</summary>
/// <param name="Id">The alert's identifier.</param>
/// <param name="Text">The alert in words (<see cref="RoofAlpacaText.DescribeAlert"/>).</param>
/// <param name="Acknowledgement">Who acknowledged it, or null while nobody has.</param>
/// <param name="CanAcknowledge">True when Acknowledge is offered: it is not acknowledged and the page has a session.</param>
/// <param name="CanGrant">
/// True when the grant control is shown, "Allow this Close once" or "Allow this Open once" (<see cref="GrantLabel"/>):
/// <see cref="RoofAlpacaText.CanGrantFrom"/>, and the person's role. It is disabled while <see cref="GrantUnavailable"/>
/// says why.
/// </param>
public sealed record WebAlpacaAlertView(string Id, string Text, string? Acknowledgement, bool CanAcknowledge, bool CanGrant)
{
    /// <summary>The refused command a grant from this alert allows once: Close or Open (#220, phase 4).</summary>
    public RoofAlpacaCommandKind GrantKind { get; init; } = RoofAlpacaCommandKind.Close;

    /// <summary>The grant control's label for <see cref="GrantKind"/> (<see cref="RoofAlpacaText.GrantLabel"/>).</summary>
    public string GrantLabel => RoofAlpacaText.GrantLabel(GrantKind);

    /// <summary>
    /// Why no grant can be made from this alert now, shown beside the disabled grant control (an Open's while the safety
    /// interlock is Block, <see cref="RoofAlpacaText.GrantUnavailable"/>); null while it may be.
    /// </summary>
    public string? GrantUnavailable { get; init; }
}

/// <summary>
/// The question a page asks before it grants an override for one Alpaca command of <see cref="Kind"/>, the refused
/// command's: what it lifts (exactly the alert's reasons), for whom, for how long, and that nothing else is bypassed
/// (<see cref="RoofAlpacaText.DescribeGrantQuestion"/>).
/// </summary>
public sealed record WebAlpacaGrantQuestion(string AlertId, IReadOnlyList<string> ReasonKeys, IReadOnlyList<string> Lines)
{
    /// <summary>The refused command the grant allows once: Close or Open.</summary>
    public RoofAlpacaCommandKind Kind { get; init; } = RoofAlpacaCommandKind.Close;

    /// <summary>"Allow one Alpaca Close?", "Allow one Alpaca Open?".</summary>
    public string Title => RoofAlpacaText.GrantQuestionTitleFor(Kind);

    /// <summary>The answer that grants it: "Allow one Close", "Allow one Open".</summary>
    public string ConfirmLabel => RoofAlpacaText.GrantConfirmLabelFor(Kind);
}

/// <summary>
/// The roof, for one live page (a Blazor circuit): the person's status feed, Open, Close, Clear fault and a status read,
/// with the rules and words every client shares (<see cref="RoofCommandRules"/>, <see cref="RoofStatusText"/>). Stop is
/// not here: the page's Stop form posts it (<see cref="WebStopEndpoint"/>) so it works without the live connection.
/// </summary>
/// <remarks>
/// <para>A motion started here holds the operator lease: this page renews it while the roof moves, and stops renewing
/// when the roof stops, when Stop is sent from any of the person's pages, when the session ends, and as soon as the
/// page's connection goes down. The controller then stops the roof when the lease runs out, so a roof is never kept moving
/// for a browser that has gone.</para>
/// <para>A status is shown as current only while the hub delivers it. Motion is not offered on a stale status: the roof
/// could not be watched. Stop wins: an Open or Close accepted after a Stop was sent is stopped again.</para>
/// <para>The Alpaca command state (#220): an operator's live page holds the session's operator lease
/// (<see cref="WebOperatorLease"/>) while it is open, and what the person does here keeps it
/// (<see cref="NoteInput"/>); the page clears the human Stop hold, grants an override for one Alpaca Close or Open (the
/// refused command's) only after the person confirms its question (Stop withdraws it), with the person stepping away
/// from the lease until their next click or key (<see cref="WebOperatorLease.GrantAsync"/>), revokes grants and
/// acknowledges alerts. An Open grant the controller says cannot be made now (Block mode) is not asked.</para>
/// <para>Thread-safe. <see cref="Changed"/> is raised on any thread; a component marshals it with
/// <c>InvokeAsync</c>.</para>
/// </remarks>
public sealed class WebRoofConsole : IDisposable
{
    /// <summary>How many notices a page keeps.</summary>
    public const int NoticeLimit = 5;

    /// <summary>A block reason for a page with no session (it has been signed out).</summary>
    public const string NoSession = "you are signed out";

    /// <summary>A block reason for a page whose live connection has not started the console yet.</summary>
    public const string NotStarted = "the page is still connecting";

    /// <summary>Said when the page's connection came back after it dropped the operator lease.</summary>
    public const string LeaseDroppedOnDisconnect =
        "The connection dropped, so this page stopped renewing the operator lease. If the roof is still moving, it stops when the lease runs out.";

    /// <summary>How soon a lease renewal that failed is tried again, while the roof moves.</summary>
    public static TimeSpan LeaseRetryDelay { get; } = TimeSpan.FromSeconds(1);

    private readonly WebSessionAccessor _sessions;
    private readonly WebCircuitMonitor _circuit;
    private readonly TimeProvider _time;
    private readonly ILogger<WebRoofConsole> _logger;
    private readonly string _stopAfterSessionEnds;
    private readonly Lock _gate = new();
    private readonly CancellationTokenSource _closing = new();
    private readonly ITimer _leaseTimer;
    private readonly List<WebRoofNotice> _notices = [];
    private Task? _starting;
    private bool _started;
    private WebSession? _session;
    private WebStatusFeedHold? _hold;
    private RoofStatusResponse? _status;
    private DateTimeOffset? _statusTakenAt;
    private string? _busy;
    private bool _refreshing;
    private bool _holdsLease;
    private bool _renewing;
    private DateTimeOffset? _leaseDue;
    private bool _leaseDroppedOnDisconnect;
    private PendingQuestion? _safetyQuestion;
    private WebOperatorLease? _operatorLease;
    private IDisposable? _operatorLeaseHold;
    private PendingGrant? _grantQuestion;
    private string? _alpacaBusy;
    private bool _disposed;
    private WebRoofView _view = WebRoofView.NotStarted;

    public WebRoofConsole(WebSessionAccessor sessions, WebCircuitMonitor circuit, WebStopPass stopPass, TimeProvider time, ILogger<WebRoofConsole> logger)
    {
        ArgumentNullException.ThrowIfNull(stopPass);
        _stopAfterSessionEnds = WebStopTexts.AfterSessionEnds(stopPass.OutlastsSessions);
        _sessions = sessions;
        _circuit = circuit;
        _time = time;
        _logger = logger;
        _leaseTimer = time.CreateTimer(_ => OnLeaseDue(), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
    }

    /// <summary>The newest view.</summary>
    public WebRoofView View => Volatile.Read(ref _view);

    /// <summary>Raised after <see cref="View"/> changed, on any thread.</summary>
    public event Action? Changed;

    /// <summary>
    /// Joins the person's status feed. Called once the page's live connection is up (never while prerendering); a second
    /// call does nothing.
    /// </summary>
    public Task StartAsync()
    {
        lock (_gate)
        {
            return _disposed ? Task.CompletedTask : _starting ??= StartCoreAsync();
        }
    }

    /// <summary>
    /// Open. While the conditions are not Safe and the controller's interlock asks for an override (Warn mode; Unknown
    /// counts as unsafe), nothing is sent: the page asks first (<see cref="WebRoofView.SafetyQuestion"/>).
    /// </summary>
    public Task OpenAsync()
    {
        NoteInput();
        bool ask;
        lock (_gate)
        {
            // A blocked Open is answered by MoveAsync with its reason; only one that would be sent is asked about.
            ask = !_disposed && NotOfferedLocked() is null
                && RoofCommandRules.GetMotionBlockReason(RoofMotionDirection.Opening, CommandStateLocked()) is null
                && RoofCommandRules.NeedsSafetyOverride(_status);
            if (ask)
            {
                _safetyQuestion = new PendingQuestion(new RoofSafetyOverrideQuestion(_status!.Safety), _session!, _session!.StopsSent);
            }
        }

        if (ask)
        {
            Publish();
            return Task.CompletedTask;
        }

        return MoveAsync(RoofMotionDirection.Opening, overrideSafety: false);
    }

    /// <summary>
    /// The person confirmed the safety override question: Open is sent with the override, which the controller logs. Does
    /// nothing when no question is asked (it was answered, or Stop or the end of the session withdrew it).
    /// </summary>
    public Task OpenWithSafetyOverrideAsync()
    {
        NoteInput();
        Command? command = null;
        lock (_gate)
        {
            if (_disposed || _safetyQuestion is not { } asked)
            {
                return Task.CompletedTask;
            }

            // The answer is consumed and its Open reserved at once, for the session and the Stops the question was asked
            // under: a Stop counted since (even one the page has not heard of yet), or another session, withdraws it.
            _safetyQuestion = null;
            if (!ReferenceEquals(_session, asked.Session) || asked.Session.StopsSent != asked.StopsSent)
            {
                AddNoticeLocked(StopWithdrewQuestion, WebRoofNoticeLevel.Info);
            }
            else if ((NotOfferedLocked() ?? RoofCommandRules.GetMotionBlockReason(RoofMotionDirection.Opening, CommandStateLocked())) is { } reason)
            {
                AddNoticeLocked($"Not sent: {reason}.", WebRoofNoticeLevel.Warning);
            }
            else
            {
                _busy = "Sending Open…";
                command = new Command(asked.Session, asked.StopsSent, _closing.Token);
            }
        }

        Publish();
        return command is null ? Task.CompletedTask : SendMoveAsync(RoofMotionDirection.Opening, overrideSafety: true, command);
    }

    /// <summary>Said when an answer to the safety override question came after a Stop that withdrew it.</summary>
    public const string StopWithdrewQuestion = "Open not sent: Stop withdrew the safety override question.";

    /// <summary>The person answered the safety override question with Cancel: nothing is sent.</summary>
    public void CancelSafetyOverride()
    {
        NoteInput();
        lock (_gate)
        {
            if (_safetyQuestion is null)
            {
                return;
            }

            _safetyQuestion = null;
            AddNoticeLocked(RoofSafetyText.OverrideCancelled, WebRoofNoticeLevel.Info);
        }

        Publish();
    }

    public Task CloseAsync()
    {
        NoteInput();
        lock (_gate)
        {
            // Close is never gated by the conditions, and withdraws a question about Open.
            _safetyQuestion = null;
        }

        return MoveAsync(RoofMotionDirection.Closing, overrideSafety: false);
    }

    public async Task ClearFaultAsync()
    {
        NoteInput();
        if (Begin(RoofCommandRules.GetClearFaultBlockReason, "Sending Clear fault…") is not { } command)
        {
            return;
        }

        try
        {
            var status = await command.Session.Client.Roof.ClearFaultAsync(null, command.Closing).ConfigureAwait(false);
            lock (_gate)
            {
                ApplyLocked(status);
                AddNoticeLocked($"Clear fault accepted. Fault: {RoofStatusText.DescribeFault(status)}.", WebRoofNoticeLevel.Info);
            }
        }
        catch (Exception error) when (!command.Closing.IsCancellationRequested)
        {
            Refused(error, "Clear fault", command.Session);
        }
        catch (OperationCanceledException)
        {
            // The page closed.
        }
        finally
        {
            End();
        }
    }

    /// <summary>Reads the status once over REST: shown as current only while the hub delivers the status too.</summary>
    public async Task RefreshAsync()
    {
        NoteInput();
        WebSession session;
        CancellationToken closing;
        RoofStatusResponse? statusBeforeRead;
        lock (_gate)
        {
            if (_disposed || _refreshing || _session is null)
            {
                return;
            }

            _refreshing = true;
            session = _session;
            closing = _closing.Token;
            statusBeforeRead = _status;
        }

        try
        {
            var status = await session.Client.Roof.GetStatusAsync(closing).ConfigureAwait(false);
            lock (_gate)
            {
                var current = _status;
                var notice = ApplyLocked(status, readOverlapped: !ReferenceEquals(current, statusBeforeRead))
                    ? $"Read the status at {RoofStatusText.Time(status.SnapshotUtc)}."
                    : ReferenceEquals(_status, current)
                        ? "Kept the status already displayed."
                        : "Updated Alpaca status and kept the roof status already displayed.";
                AddNoticeLocked(notice, WebRoofNoticeLevel.Info);
            }
        }
        catch (Exception error) when (!closing.IsCancellationRequested)
        {
            Refused(error, "The status read", session);
        }
        catch (OperationCanceledException)
        {
            // The page closed.
        }
        finally
        {
            lock (_gate)
            {
                _refreshing = false;
            }

            Publish();
        }
    }

    /// <summary>
    /// The person did something on this page (a click, a key, a form, a navigation): it keeps their operator lease from
    /// idling out (#220). Never called for a timer or a status update.
    /// </summary>
    public void NoteInput()
    {
        WebOperatorLease? lease;
        lock (_gate)
        {
            lease = _disposed ? null : _operatorLease;
        }

        lease?.NoteInput();
    }

    /// <summary>"Allow Alpaca again": clears the human Stop hold, so Alpaca commands may run when their other rules allow.</summary>
    public Task ClearAlpacaHoldAsync()
        => SendAlpacaAsync($"Sending {RoofAlpacaText.ClearHoldLabel}…", RoofAlpacaText.ClearHoldLabel, async (session, closing) =>
        {
            await session.Client.Alpaca.ClearHoldAsync(closing).ConfigureAwait(false);
            return RoofAlpacaText.HoldCleared;
        });

    /// <summary>
    /// "Allow this Close once" or "Allow this Open once" on an alert: nothing is sent; the page asks first
    /// (<see cref="WebAlpacaView.Question"/>), with exactly the alert's reasons, unless the controller says no grant of
    /// its kind can be made now (an Open's in Block mode).
    /// </summary>
    public void AskAlpacaGrant(string alertId)
    {
        NoteInput();
        lock (_gate)
        {
            if (_disposed || _session is not { } session)
            {
                return;
            }

            var alpaca = _status?.Alpaca;
            if (alpaca?.Alerts.FirstOrDefault(alert => alert.Id == alertId) is not { } alert || !RoofAlpacaText.CanGrantFrom(alert))
            {
                AddNoticeLocked("Not sent: that alert no longer allows a grant.", WebRoofNoticeLevel.Warning);
            }
            else if (RoofAlpacaText.GrantUnavailable(alert, alpaca) is { } unavailable)
            {
                AddNoticeLocked($"Not sent: {unavailable}", WebRoofNoticeLevel.Warning);
            }
            else
            {
                _grantQuestion = new PendingGrant(
                    new WebAlpacaGrantQuestion(alert.Id, [.. alert.ReasonKeys], RoofAlpacaText.DescribeGrantQuestion(alert, alpaca.OverrideWindowMinutes))
                    {
                        Kind = alert.Command ?? RoofAlpacaCommandKind.Close
                    },
                    alert,
                    session,
                    session.StopsSent);
            }
        }

        Publish();
    }

    /// <summary>
    /// The person confirmed the grant question: grants an override for one Alpaca command of the question's kind that lifts
    /// exactly the reasons the question named. Nothing is sent when no question is asked, or a Stop withdrew it since.
    /// </summary>
    public Task GrantAlpacaAsync()
    {
        NoteInput();
        PendingGrant? asked;
        lock (_gate)
        {
            asked = _grantQuestion;
            _grantQuestion = null;
            if (asked is not null && (!ReferenceEquals(_session, asked.Session) || asked.Session.StopsSent != asked.StopsSent))
            {
                AddNoticeLocked(RoofAlpacaText.GrantWithdrawnFor(asked.Question.Kind), WebRoofNoticeLevel.Info);
                asked = null;
            }
            else if (asked is not null && RoofAlpacaText.GrantUnavailable(asked.Alert, _status?.Alpaca) is { } unavailable)
            {
                // The controller said since the question was asked that no such grant can be made now (Block mode).
                AddNoticeLocked($"Not sent: {unavailable}", WebRoofNoticeLevel.Warning);
                asked = null;
            }
        }

        if (asked is null)
        {
            Publish();
            return Task.CompletedTask;
        }

        // The person steps away with the grant (the controller ends their operator lease, which a grant never lifts): the
        // input that sent it is forgotten, and only their next click or key takes the lease back, dropping the grant.
        var kind = asked.Question.Kind;
        return SendAlpacaAsync($"Sending {asked.Question.ConfirmLabel}…", asked.Question.ConfirmLabel, async (session, closing) =>
        {
            var grant = session.OperatorLease is { } lease
                ? await lease.GrantAsync(kind, asked.Question.ReasonKeys, closing).ConfigureAwait(false)
                : await session.Client.Alpaca.GrantAsync(kind, asked.Question.ReasonKeys, closing).ConfigureAwait(false);
            return RoofAlpacaText.DescribeGrant(grant);
        });
    }

    /// <summary>The person answered the grant question with Cancel: nothing is sent.</summary>
    public void CancelAlpacaGrant()
    {
        NoteInput();
        lock (_gate)
        {
            if (_grantQuestion is not { } asked)
            {
                return;
            }

            _grantQuestion = null;
            AddNoticeLocked(RoofAlpacaText.GrantCancelledFor(asked.Question.Kind), WebRoofNoticeLevel.Info);
        }

        Publish();
    }

    /// <summary>Revokes the grant of <paramref name="kind"/>.</summary>
    public Task RevokeAlpacaGrantAsync(RoofAlpacaCommandKind kind)
        => SendAlpacaAsync($"Sending {RoofAlpacaText.RevokeLabel}…", RoofAlpacaText.RevokeLabel, async (session, closing) =>
        {
            await session.Client.Alpaca.RevokeAsync(kind, closing).ConfigureAwait(false);
            return RoofAlpacaText.DescribeRevoked(kind);
        });

    /// <summary>Acknowledges an alert.</summary>
    public Task AcknowledgeAlpacaAlertAsync(string alertId)
        => SendAlpacaAsync($"Sending {RoofAlpacaText.AcknowledgeLabel}…", RoofAlpacaText.AcknowledgeLabel, async (session, closing) =>
        {
            var alert = await session.Client.Alpaca.AcknowledgeAlertAsync(alertId, closing).ConfigureAwait(false);
            return RoofAlpacaText.DescribeAcknowledgement(alert) is { } acknowledged ? $"{acknowledged} {alert.Message}" : null;
        });

    public void Dispose()
    {
        WebStatusFeedHold? hold;
        IDisposable? leaseHold;
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            if (_holdsLease)
            {
                _logger.LogWarning(
                    "Web page for {Name} closed while it held the operator lease; renewal stopped so the lease can expire",
                    _session?.Name);
            }

            DropLeaseLocked();
            _safetyQuestion = null;
            _grantQuestion = null;
            Unsubscribe();
            hold = _hold;
            _hold = null;
            leaseHold = _operatorLeaseHold;
            _operatorLeaseHold = null;
        }

        _closing.Cancel();
        _leaseTimer.Dispose();
        hold?.Dispose();

        // The last of the person's pages to close releases their operator lease.
        leaseHold?.Dispose();
    }

    // One Alpaca request at a time from a page; what it said, or why it failed, is a notice.
    private async Task SendAlpacaAsync(string busy, string what, Func<WebSession, CancellationToken, Task<string?>> send)
    {
        NoteInput();
        WebSession? session = null;
        var closing = CancellationToken.None;
        lock (_gate)
        {
            if (_disposed || _alpacaBusy is not null)
            {
                return;
            }

            if (NotOfferedLocked() is { } reason)
            {
                AddNoticeLocked($"Not sent: {reason}.", WebRoofNoticeLevel.Warning);
            }
            else
            {
                _alpacaBusy = busy;
                session = _session!;
                closing = _closing.Token;
            }
        }

        Publish();
        if (session is null)
        {
            return;
        }

        try
        {
            var done = await send(session, closing).ConfigureAwait(false);
            if (done is not null)
            {
                lock (_gate)
                {
                    AddNoticeLocked(done, WebRoofNoticeLevel.Info);
                }
            }
        }
        catch (Exception error) when (!closing.IsCancellationRequested)
        {
            Refused(error, what, session);
        }
        catch (OperationCanceledException)
        {
            // The page closed.
        }
        finally
        {
            lock (_gate)
            {
                _alpacaBusy = null;
            }

            Publish();
        }
    }

    private async Task StartCoreAsync()
    {
        var session = await _sessions.GetAsync().ConfigureAwait(false);
        WebOperatorLease? lease = null;
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            _started = true;
            if (session is not null)
            {
                try
                {
                    _hold = session.HoldStatusFeed();
                    _session = session;
                }
                catch (ObjectDisposedException)
                {
                    // The session was closed as the page started: the page is signed out.
                }
            }

            if (_session is { } open && _hold is { } hold)
            {
                hold.Feed.StatusReceived += OnStatusReceived;
                hold.Feed.StateChanged += OnFeedStateChanged;
                open.StopSent += OnStopSent;
                open.Ended += OnSessionEnded;
                _circuit.ConnectionChanged += OnConnectionChanged;
                if (hold.Feed.Current is { } current)
                {
                    ApplyLocked(current.Status);
                }

                lease = _operatorLease = open.OperatorLease;
                if (lease is not null)
                {
                    lease.Changed += OnOperatorLeaseChanged;
                }
            }
        }

        // An operator's page holds their operator lease while it is open (#220). Taken off the lock: the lease reports its
        // change, which this page publishes.
        if (lease is not null)
        {
            IDisposable? leaseHold = lease.Hold();
            lock (_gate)
            {
                if (!_disposed)
                {
                    _operatorLeaseHold = leaseHold;
                    leaseHold = null;
                }
            }

            // The page closed meanwhile.
            leaseHold?.Dispose();
        }

        Publish();
    }

    private void Unsubscribe()
    {
        if (_hold is { } hold)
        {
            hold.Feed.StatusReceived -= OnStatusReceived;
            hold.Feed.StateChanged -= OnFeedStateChanged;
        }

        if (_session is { } session)
        {
            session.StopSent -= OnStopSent;
            session.Ended -= OnSessionEnded;
        }

        if (_operatorLease is { } lease)
        {
            lease.Changed -= OnOperatorLeaseChanged;
        }

        _circuit.ConnectionChanged -= OnConnectionChanged;
    }

    private async Task MoveAsync(RoofMotionDirection direction, bool overrideSafety)
    {
        var verb = direction == RoofMotionDirection.Opening ? "Open" : "Close";
        if (Begin(state => RoofCommandRules.GetMotionBlockReason(direction, state), $"Sending {verb}…") is not { } command)
        {
            return;
        }

        await SendMoveAsync(direction, overrideSafety, command).ConfigureAwait(false);
    }

    // Sends a motion command already reserved (Begin, or a confirmed safety question), and ends it.
    private async Task SendMoveAsync(RoofMotionDirection direction, bool overrideSafety, Command command)
    {
        var verb = direction == RoofMotionDirection.Opening ? "Open" : "Close";
        var session = command.Session;
        try
        {
            RoofStatusResponse status;
            try
            {
                status = direction == RoofMotionDirection.Opening
                    ? await session.Client.Roof.OpenAsync(overrideSafety, command.Closing).ConfigureAwait(false)
                    : await session.Client.Roof.CloseAsync(command.Closing).ConfigureAwait(false);
            }
            catch (RoofApiException refusal) when (!overrideSafety && RoofCommandRules.IsSafetyOverrideRequest(refusal) && !command.Closing.IsCancellationRequested)
            {
                // The conditions were not Safe when the controller checked, though this page did not know: it asks now,
                // unless Stop withdrew this Open since, or the newest status blocks Open for another reason, which the
                // refusal's notice and the Open button then say.
                bool asked;
                lock (_gate)
                {
                    if (refusal.RoofStatus is { } refused)
                    {
                        ApplyLocked(refused);
                    }

                    asked = !_disposed && ReferenceEquals(_session, session) && session.StopsSent == command.StopsSent
                        && NotOfferedLocked() is null
                        && RoofCommandRules.GetMotionBlockReason(RoofMotionDirection.Opening, CommandStateLocked() with { CommandInFlight = false }) is null;
                    if (asked)
                    {
                        _safetyQuestion = new PendingQuestion(new RoofSafetyOverrideQuestion(refusal.RoofStatus?.Safety ?? _status?.Safety), session, command.StopsSent);
                        AddNoticeLocked(RoofText.DescribeFailure(refusal), WebRoofNoticeLevel.Warning);
                    }
                }

                if (asked)
                {
                    _logger.LogInformation("Open from {Name} needs a safety override; asking", session.Name);
                }
                else
                {
                    Refused(refusal, verb, session);
                }

                return;
            }
            catch (Exception error) when (RoofCommandRules.MayHaveReachedController(error) && !command.Closing.IsCancellationRequested)
            {
                // The controller may have set the roof moving, and there is no lease to renew: a Stop sent meanwhile may
                // have reached it first, so Stop is sent again.
                _logger.LogWarning(error, "{Verb} from {Name} got no answer", verb, session.Name);
                bool stopAgain;
                lock (_gate)
                {
                    AddNoticeLocked(RoofCommandRules.DescribeUnanswered(error, verb, $"press {RoofStopText.ButtonLabel}"), WebRoofNoticeLevel.Danger);
                    stopAgain = session.StopsSent != command.StopsSent;
                }

                if (stopAgain)
                {
                    await StopAgainAsync(session).ConfigureAwait(false);
                }

                return;
            }

            bool crossedStop;
            lock (_gate)
            {
                ApplyLocked(status);
                HoldLeaseLocked(status);

                // Checked after the lease is held: a Stop counted later drops it (OnStopSent).
                crossedStop = status.IsMoving && session.StopsSent != command.StopsSent;
                if (crossedStop)
                {
                    DropLeaseLocked();
                    AddNoticeLocked($"{verb} was accepted after Stop was sent, so Stop is sent again.", WebRoofNoticeLevel.Danger);
                }
                else
                {
                    AddNoticeLocked(
                        !status.IsMoving ? $"{verb} accepted. Roof: {RoofStatusText.DescribeRoof(status)}."
                            : _holdsLease ? $"{verb} accepted. This page renews the operator lease while the roof moves; if the page closes or loses its connection, the roof stops when the lease runs out. {RoofStopText.ButtonLabel} stops it now."
                            : $"{verb} accepted. {RoofStopText.ButtonLabel} stops it.",
                        WebRoofNoticeLevel.Info);
                }
            }

            if (crossedStop)
            {
                await StopAgainAsync(session).ConfigureAwait(false);
            }
        }
        catch (Exception error) when (!command.Closing.IsCancellationRequested)
        {
            Refused(error, verb, session);
        }
        catch (OperationCanceledException)
        {
            // The page closed.
        }
        finally
        {
            End();
        }
    }

    // Stop is sent whether or not the page is closing.
    private async Task StopAgainAsync(WebSession session)
    {
        var result = await session.StopAsync(CancellationToken.None).ConfigureAwait(false);
        lock (_gate)
        {
            AddNoticeLocked(result.Message, result.Outcome switch
            {
                RoofStopOutcome.Acknowledged => WebRoofNoticeLevel.Info,
                RoofStopOutcome.RelayUnverified => WebRoofNoticeLevel.Warning,
                _ => WebRoofNoticeLevel.Danger
            });
        }
    }

    // One command at a time. Null when it is not sent: the notice says why.
    private Command? Begin(Func<RoofCommandState, string?> blockReason, string busy)
    {
        Command? command = null;
        lock (_gate)
        {
            if (_disposed)
            {
                return null;
            }

            var reason = NotOfferedLocked() ?? blockReason(CommandStateLocked());
            if (reason is not null)
            {
                AddNoticeLocked($"Not sent: {reason}.", WebRoofNoticeLevel.Warning);
            }
            else
            {
                _busy = busy;
                command = new Command(_session!, _session!.StopsSent, _closing.Token);
            }
        }

        Publish();
        return command;
    }

    private void End()
    {
        lock (_gate)
        {
            _busy = null;
        }

        Publish();
    }

    private void Refused(Exception error, string what, WebSession session)
    {
        if (error is RoofApiException refusal)
        {
            _logger.LogInformation("{What} from {Name} was refused: {Code}", what, session.Name, refusal.CodeText ?? refusal.StatusCode.ToString());
        }
        else
        {
            _logger.LogWarning(error, "{What} from {Name} failed", what, session.Name);
        }

        var message = RoofText.DescribeFailure(error);
        var detail = error is RoofApiException { Detail: { Length: > 0 } text } && text != message ? $" {text}" : string.Empty;
        lock (_gate)
        {
            if (error is RoofApiException { RoofStatus: { } status })
            {
                ApplyLocked(status);
            }

            AddNoticeLocked(message + detail, WebRoofNoticeLevel.Danger);
        }
    }

    // Why nothing is offered: the page has not started, or has no session.
    private string? NotOfferedLocked() => !_started ? NotStarted : _session is null ? NoSession : null;

    private RoofCommandState CommandStateLocked()
        => new(_status, IsStaleLocked(), _session is { } session && IsOperator(session.Role), _busy is not null, _session?.Role == WebRoles.Admin);

    private static bool IsOperator(string role) => role is WebRoles.Operator or WebRoles.Admin;

    // Returns true if the roof sample was applied. The Alpaca overlay has its own capture order.
    private bool ApplyLocked(RoofStatusResponse status, bool readOverlapped = false)
    {
        var current = _status;
        var applyRoof = RoofStatusRules.ShouldApply(current, status);
        if (current is not null && string.Equals(status.ControllerInstanceId, current.ControllerInstanceId, StringComparison.Ordinal))
        {
            applyRoof &= !readOverlapped || status.StatusVersion > current.StatusVersion;
            var currentAlpacaVersion = current.Alpaca?.StateVersion ?? 0;
            var incomingAlpacaVersion = status.Alpaca?.StateVersion ?? 0;
            if (!applyRoof)
            {
                if (incomingAlpacaVersion > currentAlpacaVersion)
                {
                    _status = current with { Alpaca = status.Alpaca };
                }

                return false;
            }

            // A legacy read carries no capture order. After an overlapping update, keep the overlay already shown.
            if (incomingAlpacaVersion <= currentAlpacaVersion && (currentAlpacaVersion > 0 || readOverlapped))
            {
                status = status with { Alpaca = current.Alpaca };
            }
        }
        else if (readOverlapped || !applyRoof)
        {
            return false;
        }

        _status = status;
        _statusTakenAt = _time.GetUtcNow();
        if (!status.IsMoving)
        {
            DropLeaseLocked();
        }

        return true;
    }

    // Only while the page's connection is up: a page that lost it must not keep a motion alive.
    private void HoldLeaseLocked(RoofStatusResponse status)
    {
        if (!status.IsMoving || RoofStatusRules.GetLeaseRenewalDelay(status.LeaseSecondsRemaining) is not { } delay)
        {
            return;
        }

        if (!_circuit.IsConnected)
        {
            _leaseDroppedOnDisconnect = true;
            return;
        }

        _holdsLease = true;
        ScheduleLeaseLocked(delay);
    }

    // The earliest renewal wins.
    private void ScheduleLeaseLocked(TimeSpan delay)
    {
        var due = _time.GetUtcNow() + delay;
        if (_leaseDue is { } scheduled && scheduled <= due)
        {
            return;
        }

        _leaseDue = due;
        _leaseTimer.Change(delay, Timeout.InfiniteTimeSpan);
    }

    private void DropLeaseLocked()
    {
        _holdsLease = false;
        _leaseDue = null;
        if (!_disposed)
        {
            _leaseTimer.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        }
    }

    private void OnLeaseDue()
    {
        WebSession session;
        CancellationToken closing;
        lock (_gate)
        {
            if (_disposed || !_holdsLease || _session is null)
            {
                return;
            }

            _leaseDue = null;
            if (_renewing)
            {
                // The renewal on its way schedules the next.
                return;
            }

            _renewing = true;
            session = _session;
            closing = _closing.Token;
        }

        _ = RenewLeaseAsync(session, closing);
    }

    private async Task RenewLeaseAsync(WebSession session, CancellationToken closing)
    {
        try
        {
            var status = await session.Client.Roof.RenewLeaseAsync(closing).ConfigureAwait(false);
            lock (_gate)
            {
                ApplyLocked(status);
                if (_holdsLease)
                {
                    if (status.IsMoving && RoofStatusRules.GetLeaseRenewalDelay(status.LeaseSecondsRemaining) is { } delay)
                    {
                        ScheduleLeaseLocked(delay);
                    }
                    else
                    {
                        DropLeaseLocked();
                    }
                }
            }
        }
        catch (RoofApiException refusal) when (refusal.Code == RoofControllerErrorCode.LeaseNotActive)
        {
            lock (_gate)
            {
                DropLeaseLocked();
                if (refusal.RoofStatus is { } status)
                {
                    ApplyLocked(status);
                }
            }
        }
        catch (Exception) when (closing.IsCancellationRequested)
        {
            // The page closed.
        }
        catch (Exception error)
        {
            _logger.LogWarning(error, "Lease renewal for {Name} failed", session.Name);
            lock (_gate)
            {
                if (_holdsLease)
                {
                    // Tried again while the roof moves; Stop, the end of the motion or a lost connection ends it.
                    AddNoticeLocked(
                        $"The lease could not be renewed: {RoofText.DescribeFailure(error)} If the controller is running, it stops the roof when the lease runs out.",
                        WebRoofNoticeLevel.Danger);
                    ScheduleLeaseLocked(LeaseRetryDelay);
                }
            }
        }
        finally
        {
            lock (_gate)
            {
                _renewing = false;
            }

            Publish();
        }
    }

    private void OnStatusReceived(object? sender, RoofStatusReceivedEventArgs e)
    {
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            if (e.IsNewInstance && e.Previous is not null)
            {
                AddNoticeLocked("The controller restarted.", WebRoofNoticeLevel.Warning);
            }

            if (e.SafetyAlert is { } alert)
            {
                AddNoticeLocked($"SAFETY: {alert.Title}. {alert.Message}", WebRoofNoticeLevel.Danger);
            }

            ApplyLocked(e.Status);
        }

        Publish();
    }

    private void OnFeedStateChanged(object? sender, EventArgs e) => Publish();

    // Stop from any of the person's pages ends this page's hold on a motion, and withdraws a question about Open and the
    // grant question.
    private void OnStopSent(object? sender, EventArgs e)
    {
        lock (_gate)
        {
            DropLeaseLocked();
            _safetyQuestion = null;
            if (_grantQuestion is { } asked)
            {
                _grantQuestion = null;
                AddNoticeLocked(RoofAlpacaText.GrantWithdrawnFor(asked.Question.Kind), WebRoofNoticeLevel.Info);
            }
        }

        Publish();
    }

    private void OnOperatorLeaseChanged(object? sender, EventArgs e) => Publish();

    private void OnSessionEnded(object? sender, EventArgs e)
    {
        lock (_gate)
        {
            if (_holdsLease)
            {
                AddNoticeLocked(
                    "Your session ended, so this page stopped renewing the operator lease. If the roof is still moving, it stops when the lease runs out.",
                    WebRoofNoticeLevel.Warning);
            }

            DropLeaseLocked();
            _safetyQuestion = null;
            _grantQuestion = null;
        }

        Publish();
    }

    private void OnConnectionChanged(bool connected)
    {
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            if (!connected)
            {
                if (_holdsLease)
                {
                    _logger.LogWarning(
                        "Web page connection for {Name} lost while it held the operator lease; renewal stopped so the lease can expire",
                        _session?.Name);
                    DropLeaseLocked();
                    _leaseDroppedOnDisconnect = true;
                }
            }
            else if (_leaseDroppedOnDisconnect)
            {
                _leaseDroppedOnDisconnect = false;
                AddNoticeLocked(LeaseDroppedOnDisconnect, WebRoofNoticeLevel.Warning);
            }
        }

        Publish();
    }

    private void AddNoticeLocked(string text, WebRoofNoticeLevel level)
    {
        _notices.Insert(0, new WebRoofNotice(text, level, _time.GetUtcNow()));
        if (_notices.Count > NoticeLimit)
        {
            _notices.RemoveRange(NoticeLimit, _notices.Count - NoticeLimit);
        }
    }

    private bool IsStaleLocked() => _status is null || GetStaleSinceLocked() is not null;

    private DateTimeOffset? GetStaleSinceLocked()
    {
        if (_status is null || _hold?.Feed is not { } feed)
        {
            return null;
        }

        // A status read over REST while the hub is not delivering is stale from the moment it was read.
        return feed.StaleSince ?? (IsLive(feed) ? null : _statusTakenAt ?? _time.GetUtcNow());
    }

    /// <summary>True while the hub delivers the status: connected, with a status that is not stale.</summary>
    private static bool IsLive(RoofStatusFeed feed)
        => feed.State == RoofStatusFeedState.Connected && feed.Status is not null && !feed.IsStale;

    private void Publish()
    {
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            Volatile.Write(ref _view, BuildViewLocked());
        }

        try
        {
            Changed?.Invoke();
        }
        catch (Exception error)
        {
            _logger.LogError(error, "A roof view handler failed");
        }
    }

    private WebRoofView BuildViewLocked()
    {
        var feed = _hold?.Feed;
        var state = feed?.State ?? RoofStatusFeedState.Stopped;
        var refused = state == RoofStatusFeedState.Unauthorized;
        var staleSince = GetStaleSinceLocked();
        string? banner = null;
        if (feed is not null)
        {
            banner = _status is null
                ? refused ? $"No status: the controller refused your session. Sign in again. {_stopAfterSessionEnds}" : "No status from the controller yet."
                : feed.StaleSince is { } since ? $"STALE: no status since {RoofStatusText.Time(since)}. Showing the last known state; Stop still works."
                : staleSince is { } read ? $"STALE: status from a single read at {RoofStatusText.Time(read)}; live status is not connected. Stop still works."
                : null;
        }

        var command = CommandStateLocked();
        var notOffered = NotOfferedLocked();
        return new WebRoofView
        {
            IsStarted = _started,
            HasSession = _session is not null,
            StopAfterSessionEnds = _stopAfterSessionEnds,
            CanOperate = command.CanOperate == true,
            Status = _status,
            FeedState = state,
            FeedLabel = feed is null ? "not connected"
                : refused ? "refused"
                : staleSince is not null ? "STALE"
                : state switch
                {
                    // Live only with a status: connected, before the first message, it is still connecting.
                    RoofStatusFeedState.Connected => _status is null ? "connecting" : "live",
                    RoofStatusFeedState.Connecting => "connecting",
                    RoofStatusFeedState.Reconnecting => "reconnecting",
                    _ => "not connected"
                },
            StaleSince = staleSince,
            FeedBanner = banner,
            FeedRefused = refused,
            Busy = _busy,
            OpenBlock = notOffered ?? RoofCommandRules.GetMotionBlockReason(RoofMotionDirection.Opening, command),
            CloseBlock = notOffered ?? RoofCommandRules.GetMotionBlockReason(RoofMotionDirection.Closing, command),
            ClearFaultBlock = notOffered ?? RoofCommandRules.GetClearFaultBlockReason(command),
            HoldsLease = _holdsLease,
            SafetyQuestion = _safetyQuestion?.Question,
            Notices = _notices.ToArray(),
            Alpaca = BuildAlpacaLocked(staleSince is not null),

            AlpacaLeaseNotice = LeaseNoticeLocked()
        };
    }

    // #220: a person who granted has stepped away; otherwise the answers to their own heartbeats say how the lease stands
    // (one goes at once when they act on a warning), and without them the status.
    private string? LeaseNoticeLocked()
        => _session is not { } person ? null
            : _operatorLease is { SteppedAway: true } ? RoofAlpacaText.DescribeSteppedAway(RoofAlpacaText.OwnGrants(_status?.Alpaca?.Grants ?? [], person.Name), RoofAlpacaText.ClickToTakeBack)
            : _operatorLease is { State: not null } lease ? lease.IdleWarning
            : RoofAlpacaText.DescribeIdleWarning(_status?.Alpaca?.OperatorLease, person.Name);

    // #220: what the page shows of the Alpaca command state, and offers this person.
    private WebAlpacaView? BuildAlpacaLocked(bool stale)
    {
        if (_status?.Alpaca is not { } alpaca)
        {
            return null;
        }

        var session = _session;
        var operate = session is not null && IsOperator(session.Role);

        // An override is a safety override: with RoofSafety:OverrideRole Admin, only an admin may grant one.
        var grant = operate && (_status.Safety?.OverrideRole != RoofControllerApiContract.AdminRole || session!.Role == WebRoles.Admin);
        var on = alpaca.Mode != RoofAlpacaCommandMode.Off;
        var hold = on ? RoofAlpacaText.DescribeHold(alpaca.Hold) : null;
        return new WebAlpacaView
        {
            State = alpaca,
            Mode = RoofAlpacaText.DescribeMode(alpaca.Mode) + (stale ? " (last known)" : string.Empty),
            Compact = !on && alpaca.Grants.Count == 0 && alpaca.Alerts.Count == 0 && alpaca.Warnings.Count == 0,
            Hold = hold,
            Lease = on ? RoofAlpacaText.DescribeLease(alpaca.OperatorLease) : null,
            CanClearHold = hold is not null && operate,
            CanRevoke = operate,
            Grants = [.. alpaca.Grants.Select(item => new WebAlpacaGrantView(item.Kind, RoofAlpacaText.DescribeGrant(item)))],
            Alerts = [.. alpaca.Alerts.Select(alert => new WebAlpacaAlertView(
                alert.Id,
                RoofAlpacaText.DescribeAlert(alert),
                RoofAlpacaText.DescribeAcknowledgement(alert),
                CanAcknowledge: session is not null && !alert.Acknowledged,
                CanGrant: grant && RoofAlpacaText.CanGrantFrom(alert))
            {
                GrantKind = alert.Command ?? RoofAlpacaCommandKind.Close,
                GrantUnavailable = RoofAlpacaText.GrantUnavailable(alert, alpaca)
            })],
            Question = _grantQuestion?.Question,
            Busy = _alpacaBusy
        };
    }

    private sealed record Command(WebSession Session, long StopsSent, CancellationToken Closing);

    /// <summary>A grant question, the alert it was asked from, and the session and the count of its Stops it was asked under.</summary>
    private sealed record PendingGrant(WebAlpacaGrantQuestion Question, RoofAlpacaAlert Alert, WebSession Session, long StopsSent);

    /// <summary>A safety override question, with the session and the count of its Stops it was asked under.</summary>
    private sealed record PendingQuestion(RoofSafetyOverrideQuestion Question, WebSession Session, long StopsSent);
}
