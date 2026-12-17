using Avalonia.Threading;
using Passenger.App.Vcs;
using Passenger.Core;

namespace Passenger.App;

/// <summary>Auto-fetch: while Settings' Fetch remotes automatically is on, every repository the open folder holds, its own
/// and those inside it, has every remote fetched once an interval (Settings' minutes), the status and history read again
/// by each as the fetched refs moved. One round runs at a time; a repository busy or fetched by hand then is passed over
/// that round. Fetching asks no login and says no outcome of its own.</summary>
public partial class MainWindow
{
    /// <summary>Ends a fetch under way as the window closes, so a remote that never answers holds nothing after it.</summary>
    private readonly CancellationTokenSource autoFetchEnd = new();
    private DispatcherTimer? autoFetchTimer;
    private bool autoFetching;

    private void AddAutoFetch()
    {
        Closed += (_, _) =>
        {
            autoFetchTimer?.Stop();
            autoFetchTimer = null;
            autoFetchEnd.Cancel();
        };
    }

    /// <summary>Starts, stops or retimes the timer as Settings say.</summary>
    private void WatchAutoFetch()
    {
        if (!settings.AutoFetch)
        {
            autoFetchTimer?.Stop();
            autoFetchTimer = null;
            return;
        }
        TimeSpan every = TimeSpan.FromMinutes(Math.Max(1, settings.AutoFetchMinutes));
        if (autoFetchTimer is null)
        {
            autoFetchTimer = new DispatcherTimer { Interval = every };
            autoFetchTimer.Tick += (_, _) => IdeErrors.Observe(AutoFetchRemotesAsync());
            autoFetchTimer.Start();
        }
        else if (autoFetchTimer.Interval != every)
        {
            autoFetchTimer.Stop();
            autoFetchTimer.Interval = every;
            autoFetchTimer.Start();
        }
    }

    /// <summary>Fetches every remote of each repository the open folder holds, the folder's own first and then those
    /// inside it, as auto-fetch does; done once each has ended. Skipped while one round runs, auto-fetch is off or the
    /// window closes.</summary>
    public async Task AutoFetchRemotesAsync()
    {
        UiThread.Check();
        if (!settings.AutoFetch || autoFetching || autoFetchEnd.IsCancellationRequested)
        {
            return;
        }
        autoFetching = true;
        try
        {
            ProjectSession current = session;
            CancellationToken cancel = autoFetchEnd.Token;
            foreach (VcsController vcs in current.Repositories.ToList())
            {
                if (!ReferenceEquals(session, current) || cancel.IsCancellationRequested)
                {
                    return;
                }
                await vcs.AutoFetchAsync(cancel);
            }
        }
        finally
        {
            autoFetching = false;
        }
    }
}
