using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace SCUMQuestEditor.Updater
{
    /// <summary>
    /// Standalone updater for SCUMQuestEditor.
    ///
    /// Launched by the main application when the user accepts an available update.
    /// Shows a progress window while it downloads the release zip from GitHub and
    /// extracts it over the installation directory, replacing existing files. When
    /// the update finishes, the Launch button becomes available so the user can
    /// start the program again.
    ///
    /// Because a running process cannot overwrite or delete its own executable, the
    /// updater re-launches itself from a copy in %TEMP% before doing any work. The
    /// original executable then sits unlocked in the install directory and can be
    /// replaced by the extraction.
    ///
    /// Usage:
    ///   SCUMQuestEditor.Updater.exe --url &lt;zip download url&gt; --dir &lt;install dir&gt;
    ///                               [--app-pid &lt;pid of running app to wait for&gt;]
    /// </summary>
    internal static class Program
    {
        private static readonly string LogPath =
            Path.Combine(Path.GetTempPath(), "SCUMQuestEditorUpdater.log");

        [STAThread]
        private static void Main(string[] args)
        {
            try
            {
                var options = Options.Parse(args);
                if (options == null)
                {
                    MessageBox.Show(
                        "The updater was started with missing arguments.\n\n--url and --dir are required.",
                        "SCUMQuestEditor Update",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                    return;
                }

                if (!options.Child)
                {
                    RelaunchFromTemp(args);
                    return;
                }

                var app = new Application();
                app.DispatcherUnhandledException += (s, e) =>
                {
                    Log("UI FATAL: " + e.Exception);
                };
                AppDomain.CurrentDomain.UnhandledException += (s, e) =>
                {
                    Log("UNHANDLED: " + e.ExceptionObject);
                };
                var window = new UpdateWindow(options);
                app.Run(window);
                Log("app.Run returned; updater exiting.");
            }
            catch (Exception ex)
            {
                Log("FATAL: " + ex);
                try
                {
                    MessageBox.Show(
                        "The update could not be completed:\n\n" + ex.Message,
                        "SCUMQuestEditor Update",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                }
                catch
                {
                    // No UI available; the log file has the details.
                }
                Program.DeleteTempDirDelayed();
            }
        }

        /// <summary>
        /// Copies the updater and its sidecar files to a temp subdirectory and starts
        /// that copy with the same arguments. The copy does the actual work so this
        /// (original) executable is no longer running - and therefore unlocked - when
        /// files are overwritten.
        /// </summary>
        private static int RelaunchFromTemp(string[] args)
        {
            string self = Environment.ProcessPath
                ?? Process.GetCurrentProcess().MainModule?.FileName
                ?? throw new InvalidOperationException("Could not determine updater executable path.");

            string selfDir = Path.GetDirectoryName(self)!;
            string baseName = Path.GetFileNameWithoutExtension(self);

            // Copy the executable and its sidecar files (managed dll, runtime
            // config, deps) into a uniquely named temp subdirectory, keeping the
            // original file names. The apphost resolves the managed dll by the
            // original assembly name, so the files must not be renamed.
            string tempDir = Path.Combine(
                Path.GetTempPath(),
                $"SCUMQuestEditorUpdater_{Guid.NewGuid():N}");
            Directory.CreateDirectory(tempDir);

            foreach (string file in Directory.GetFiles(selfDir, baseName + ".*"))
            {
                string dest = Path.Combine(tempDir, Path.GetFileName(file));
                File.Copy(file, dest, overwrite: true);
            }

            string tempCopy = Path.Combine(tempDir, Path.GetFileName(self));
            Log($"Relaunching updater from temp copy: {tempCopy}");

            var childArgs = args
                .Concat(new[] { "--child", "--parent-pid", Environment.ProcessId.ToString() })
                .Select(QuoteArg);

            var psi = new ProcessStartInfo(tempCopy, string.Join(' ', childArgs))
            {
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            Process.Start(psi);
            return 0;
        }

        internal static void Log(string message)
        {
            try
            {
                File.AppendAllText(LogPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}{Environment.NewLine}");
            }
            catch
            {
                // Logging is best effort.
            }
        }

        internal static string QuoteArg(string arg)
            => arg.Contains(' ') ? $"\"{arg}\"" : arg;

        /// <summary>
        /// Domains that update downloads are allowed to come from. Release
        /// asset URLs on github.com redirect to GitHub's content delivery
        /// domains (e.g. release-assets.githubusercontent.com), so both the
        /// apex domain and any subdomain are accepted. Everything else -
        /// including look-alike hosts such as github.com.example.com - is
        /// refused, so the updater can never be talked into downloading from
        /// an arbitrary server.
        /// </summary>
        private static readonly string[] AllowedUrlDomains = { "github.com", "githubusercontent.com" };

        /// <summary>
        /// Validates the scheme, port and host of a download URL: it must be
        /// absolute, https, on port 443, and point to a GitHub host.
        /// <paramref name="reason"/> describes why a URL was rejected.
        /// </summary>
        internal static bool IsAllowedDownloadUrl(string url, out string reason)
        {
            reason = string.Empty;

            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
            {
                reason = "the URL is not a valid absolute URL";
                return false;
            }

            return ValidateGitHubHost(uri, out reason);
        }

        /// <summary>
        /// Path prefixes this updater is locked to: release downloads (and API
        /// asset URLs) of the ntoff/SCUMQuestEditor repository only. Without
        /// this pin, a copied updater could be pointed at another repository's
        /// release - e.g. a malware drop hosted on GitHub.
        /// </summary>
        private static readonly string[] AllowedRepoPathPrefixes =
        {
            "/ntoff/SCUMQuestEditor/releases/download/",
            "/repos/ntoff/SCUMQuestEditor/",
        };

        /// <summary>
        /// In addition to <see cref="IsAllowedDownloadUrl"/>, requires the URL
        /// to point into the locked ntoff/SCUMQuestEditor repository. Use this
        /// for the URL the update was requested with; redirect targets (which
        /// no longer contain repository information) are checked with the host
        /// validation only.
        /// </summary>
        internal static bool IsLockedRepoDownloadUrl(string url, out string reason)
        {
            reason = string.Empty;

            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
            {
                reason = "the URL is not a valid absolute URL";
                return false;
            }

            if (!ValidateGitHubHost(uri, out reason))
                return false;

            string path = uri.AbsolutePath;

            // Reject dot segments (and their percent-encoded forms) so the
            // repository prefix below cannot be escaped via path tricks such
            // as ../.. - servers normalize those segments before routing.
            if (path.Contains("..", StringComparison.Ordinal) ||
                path.Contains("%2e", StringComparison.OrdinalIgnoreCase))
            {
                reason = "the URL contains forbidden path segments";
                return false;
            }

            bool repoOk = false;
            foreach (string prefix in AllowedRepoPathPrefixes)
            {
                if (path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    repoOk = true;
                    break;
                }
            }

            if (!repoOk)
            {
                reason = "the URL does not point to the locked repository ntoff/SCUMQuestEditor";
                return false;
            }

            return true;
        }

        private static bool ValidateGitHubHost(Uri uri, out string reason)
        {
            reason = string.Empty;

            if (!string.Equals(uri.Scheme, "https", StringComparison.OrdinalIgnoreCase))
            {
                reason = "only https download URLs are accepted";
                return false;
            }

            if (uri.Port != 443)
            {
                reason = "only the default https port (443) is accepted";
                return false;
            }

            // IdnHost returns the punycode form, so Unicode homoglyph hosts
            // cannot impersonate a GitHub domain.
            string host = uri.IdnHost;
            bool allowed = false;
            foreach (string domain in AllowedUrlDomains)
            {
                if (host.Equals(domain, StringComparison.OrdinalIgnoreCase) ||
                    host.EndsWith("." + domain, StringComparison.OrdinalIgnoreCase))
                {
                    allowed = true;
                    break;
                }
            }

            if (!allowed)
            {
                reason = $"the host '{host}' is not a GitHub host";
                return false;
            }

            return true;
        }

        internal static string FormatSize(long bytes)
            => bytes < 1024 * 1024
                ? $"{bytes / 1024.0:0.#} KB"
                : $"{bytes / (1024.0 * 1024.0):0.0} MB";

        internal static void TryDelete(string path)
        {
            try
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch
            {
                // Best effort only.
            }
        }

        /// <summary>
        /// The child process runs from the temp subdirectory created by
        /// RelaunchFromTemp, so it cannot delete its own folder while alive.
        /// Schedule removal through cmd after a short delay.
        /// </summary>
        internal static void DeleteTempDirDelayed()
        {
            try
            {
                // Derive the temp dir from our own path, but only remove it if it
                // really is one of our temp dirs. This guards against the updater
                // being run directly with --child from a real install directory.
                string? dir = Path.GetDirectoryName(Environment.ProcessPath);
                if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir))
                    return;

                if (!Path.GetFileName(dir).StartsWith("SCUMQuestEditorUpdater_", StringComparison.Ordinal))
                    return;

                var psi = new ProcessStartInfo(
                    "cmd.exe",
                    $"/c ping -n 3 127.0.0.1 >nul & rmdir /s /q \"{dir}\"")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WindowStyle = ProcessWindowStyle.Hidden,
                };
                Process.Start(psi);
            }
            catch
            {
                // Best effort only; the directory lives in %TEMP% and is harmless.
            }
        }

        /// <summary>
        /// Polls until the process with the given id is gone (or a timeout elapses).
        /// </summary>
        internal static void WaitForProcessExit(int pid, string description)
        {
            if (pid <= 0)
                return;

            var deadline = DateTime.UtcNow.AddSeconds(60);
            while (DateTime.UtcNow < deadline)
            {
                try
                {
                    Process.GetProcessById(pid);
                }
                catch (ArgumentException)
                {
                    Log($"Process {pid} ({description}) has exited.");
                    return;
                }
                Thread.Sleep(250);
            }

            Log($"WARNING: Timed out waiting for {description} (pid {pid}) to exit; continuing anyway.");
        }

        /// <summary>
        /// Brings the given process's main window to the foreground. A process
        /// started from a helper does not automatically receive foreground
        /// rights, so we attach our input thread to the current foreground thread
        /// (the standard workaround for the SetForegroundWindow restriction)
        /// before requesting the foreground.
        /// </summary>
        internal static void BringWindowToForeground(Process proc)
        {
            try
            {
                // Wait for the app to create its main window.
                try { proc.WaitForInputIdle(10000); } catch { }

                IntPtr hWnd = IntPtr.Zero;
                var deadline = DateTime.UtcNow.AddSeconds(10);
                while (DateTime.UtcNow < deadline && !proc.HasExited)
                {
                    proc.Refresh();
                    hWnd = proc.MainWindowHandle;
                    if (hWnd != IntPtr.Zero)
                        break;
                    Thread.Sleep(100);
                }

                if (hWnd == IntPtr.Zero)
                {
                    Log("Could not find the app's main window handle; skipping foreground.");
                    return;
                }

                // Attach to the foreground thread so SetForegroundWindow is allowed.
                IntPtr foreground = GetForegroundWindow();
                uint foregroundThreadId = foreground != IntPtr.Zero
                    ? GetWindowThreadProcessId(foreground, out _)
                    : 0;

                uint currentThreadId = GetCurrentThreadId();
                bool attached = foregroundThreadId != 0 && foregroundThreadId != currentThreadId
                    && AttachThreadInput(currentThreadId, foregroundThreadId, true);

                SetForegroundWindow(hWnd);

                if (attached)
                    AttachThreadInput(currentThreadId, foregroundThreadId, false);

                Log("Brought main window to foreground.");
            }
            catch (Exception ex)
            {
                Log("Failed to bring window to foreground: " + ex.Message);
            }
        }

        [DllImport("user32.dll")]
        private static extern IntPtr SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        private static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);

        [DllImport("kernel32.dll")]
        private static extern uint GetCurrentThreadId();

        internal sealed class Options
        {
            public string? Url { get; private init; }
            public string? Dir { get; private init; }
            /// <summary>Expected SHA-256 (hex) of the release zip, when known.</summary>
            public string? Sha256 { get; private init; }
            public int AppPid { get; private init; }
            public int ParentPid { get; private init; }
            public bool Child { get; private init; }

            /// <summary>
            /// Parses arguments; returns null when required arguments are missing.
            /// </summary>
            public static Options? Parse(string[] args)
            {
                string? url = null;
                string? dir = null;
                string? sha256 = null;
                int appPid = 0;
                int parentPid = 0;
                bool child = false;

                for (int i = 0; i < args.Length; i++)
                {
                    switch (args[i])
                    {
                        case "--url" when i + 1 < args.Length:
                            url = args[++i];
                            break;
                        case "--dir" when i + 1 < args.Length:
                            dir = args[++i];
                            break;
                        case "--sha256" when i + 1 < args.Length:
                            sha256 = args[++i];
                            break;
                        case "--app-pid" when i + 1 < args.Length && int.TryParse(args[++i], out int pid):
                            appPid = pid;
                            break;
                        case "--parent-pid" when i + 1 < args.Length && int.TryParse(args[++i], out int parent):
                            parentPid = parent;
                            break;
                        case "--child":
                            child = true;
                            break;
                    }
                }

                if (string.IsNullOrWhiteSpace(url) || string.IsNullOrWhiteSpace(dir))
                    return null;

                return new Options
                {
                    Url = url,
                    Dir = dir,
                    Sha256 = sha256,
                    AppPid = appPid,
                    ParentPid = parentPid,
                    Child = child,
                };
            }
        }
    }

    /// <summary>
    /// The updater's progress window: shows the current phase and download
    /// progress, and offers a Launch button once the update has finished.
    /// </summary>
    internal sealed class UpdateWindow : Window
    {
        private readonly Program.Options _options;
        private readonly TextBlock _statusText;
        private readonly ProgressBar _progressBar;
        private readonly Button _launchButton;
        private readonly Button _closeButton;

        private bool _running;
        private bool _extracting;

        public UpdateWindow(Program.Options options)
        {
            _options = options;

            Title = "SCUMQuestEditor Update";
            Width = 440;
            SizeToContent = SizeToContent.Height;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;

            var title = new TextBlock
            {
                Text = "Updating SCUMQuestEditor",
                FontSize = 18,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 0, 12),
            };

            _statusText = new TextBlock
            {
                Text = "Starting...",
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 12),
            };

            _progressBar = new ProgressBar
            {
                Height = 18,
                Minimum = 0,
                Maximum = 100,
                IsIndeterminate = true,
                Margin = new Thickness(0, 0, 0, 16),
            };

            _launchButton = new Button
            {
                Content = "Launch",
                Width = 100,
                IsEnabled = false,
                IsDefault = true,
                Margin = new Thickness(0, 0, 8, 0),
            };
            _launchButton.Click += LaunchButton_Click;

            _closeButton = new Button
            {
                Content = "Close",
                Width = 100,
                IsEnabled = false,
            };
            _closeButton.Click += (s, e) => Close();

            var buttons = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
            };
            buttons.Children.Add(_launchButton);
            buttons.Children.Add(_closeButton);

            var panel = new StackPanel { Margin = new Thickness(20) };
            panel.Children.Add(title);
            panel.Children.Add(_statusText);
            panel.Children.Add(_progressBar);
            panel.Children.Add(buttons);
            Content = panel;

            Loaded += UpdateWindow_Loaded;
            Closing += Window_Closing;
            // The updater runs from a temp subdirectory; once this window
            // closes the process is on its way out, so the directory can be
            // removed (it is locked while we run).
            Closed += (s, e) =>
            {
                Program.Log("Update window closed.");
                Program.DeleteTempDirDelayed();
            };
        }

        private async void UpdateWindow_Loaded(object sender, RoutedEventArgs e)
        {
            // Bring this window to the front so the user sees the progress.
            Topmost = true;
            Activate();

            var releaseTopmost = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(800) };
            releaseTopmost.Tick += (s, ev) =>
            {
                Topmost = false;
                releaseTopmost.Stop();
            };
            releaseTopmost.Start();

            await RunUpdateAsync();
        }

        private void Window_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
        {
            // Don't allow closing while files are being replaced - that could
            // leave the installation in a broken state.
            if (_extracting)
            {
                e.Cancel = true;
                SetPhase("Extracting files - please wait...", indeterminate: true, percent: null);
                return;
            }

            // Closing mid-update aborts it; confirm so the user doesn't do it
            // by accident (the main program is already closed at this point).
            if (_running)
            {
                var result = MessageBox.Show(
                    "The update is still in progress.\n\n" +
                    "Closing the updater will cancel it; you can run the update again later.\n\n" +
                    "Cancel the update?",
                    "SCUMQuestEditor Update",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);
                if (result != MessageBoxResult.Yes)
                    e.Cancel = true;
            }
        }

        private async Task RunUpdateAsync()
        {
            _running = true;
            string zipPath = Path.Combine(
                Path.GetTempPath(),
                $"SCUMQuestEditor_update_{Guid.NewGuid():N}.zip");

            try
            {
                Program.Log($"Update started. url={_options.Url} dir={_options.Dir}");

                // Security: only download from the locked repository over
                // https, and refuse a malformed checksum before any network
                // or file activity.
                if (!Program.IsLockedRepoDownloadUrl(_options.Url!, out string urlError))
                    throw new SecurityAbortException($"Refusing to download: {urlError}.");

                if (!string.IsNullOrEmpty(_options.Sha256) &&
                    (_options.Sha256.Length != 64 ||
                     !_options.Sha256.All(c => (c is >= '0' and <= '9') || (c is >= 'a' and <= 'f') || (c is >= 'A' and <= 'F'))))
                    throw new SecurityAbortException("The provided --sha256 checksum is not a valid 64-character hex string.");

                SetPhase("Waiting for SCUMQuestEditor to close...", indeterminate: true, percent: null);
                Program.WaitForProcessExit(_options.AppPid, "application");
                Program.WaitForProcessExit(_options.ParentPid, "updater (original instance)");

                Directory.CreateDirectory(_options.Dir!);

                SetPhase("Downloading update...", indeterminate: false, percent: 0);
                await DownloadAsync(_options.Url!, zipPath);

                _extracting = true;
                SetPhase("Extracting files...", indeterminate: true, percent: null);
                await Task.Run(() =>
                {
                    ValidateZipArchive(zipPath);
                    ExtractZipWithRetry(zipPath, _options.Dir!);
                });
                _extracting = false;

                Program.Log("Update finished successfully.");
                SetPhase("Update complete! You can start SCUMQuestEditor again.", indeterminate: false, percent: 100);
                _launchButton.IsEnabled = true;
                _closeButton.IsEnabled = true;
            }
            catch (Exception ex)
            {
                _extracting = false;
                Program.Log("FATAL: " + ex);
                SetPhase("Update failed: " + ex.Message, indeterminate: false, percent: null);
                _closeButton.IsEnabled = true;
            }
            finally
            {
                _running = false;
                Program.TryDelete(zipPath);
                // NOTE: temp-dir cleanup happens when the window closes (see
                // constructor) - the updater itself runs from that directory,
                // so it can only be removed once this process has exited.
            }
        }

        private async void LaunchButton_Click(object sender, RoutedEventArgs e)
        {
            _launchButton.IsEnabled = false;

            try
            {
                string appExe = Path.Combine(_options.Dir!, "SCUMQuestEditor.exe");
                if (!File.Exists(appExe))
                {
                    SetPhase("SCUMQuestEditor.exe was not found in the installation folder.", indeterminate: false, percent: null);
                    _launchButton.IsEnabled = true;
                    return;
                }

                SetPhase("Starting SCUMQuestEditor...", indeterminate: false, percent: null);
                var proc = Process.Start(new ProcessStartInfo(appExe)
                {
                    UseShellExecute = true,
                    WorkingDirectory = _options.Dir,
                });

                Program.Log("Launched " + appExe);

                if (proc != null)
                {
                    // Wait for the app's window on a background thread, then close.
                    await Task.Run(() => Program.BringWindowToForeground(proc));
                }

                Close();
            }
            catch (Exception ex)
            {
                Program.Log("Failed to launch: " + ex);
                SetPhase("Failed to start SCUMQuestEditor: " + ex.Message, indeterminate: false, percent: null);
                _launchButton.IsEnabled = true;
            }
        }

        private void SetPhase(string status, bool indeterminate, int? percent)
        {
            _statusText.Text = status;
            _progressBar.IsIndeterminate = indeterminate;
            if (!indeterminate && percent.HasValue)
                _progressBar.Value = percent.Value;
        }

        private async Task DownloadAsync(string url, string destination)
        {
            Exception? lastError = null;

            for (int attempt = 1; attempt <= 3; attempt++)
            {
                try
                {
                    using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
                    http.DefaultRequestHeaders.UserAgent.ParseAdd("SCUMQuestEditor-Updater");

                    using var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead);
                    response.EnsureSuccessStatusCode();

                    // Security: GitHub serves release assets via redirects to
                    // its content delivery domains; make sure the final URL
                    // still is a GitHub https URL.
                    var finalUri = response.RequestMessage?.RequestUri;
                    if (finalUri != null &&
                        !Program.IsAllowedDownloadUrl(finalUri.ToString(), out string redirectError))
                        throw new SecurityAbortException(
                            $"The download was redirected to a disallowed location: {redirectError}.");

                    long? total = response.Content.Headers.ContentLength;

                    await using var source = await response.Content.ReadAsStreamAsync();
                    await using (var target = File.Create(destination))
                    {
                        byte[] buffer = new byte[81920];
                        long downloaded = 0;
                        int lastPercent = -1;
                        int read;
                        while ((read = await source.ReadAsync(buffer, 0, buffer.Length)) > 0)
                        {
                            await target.WriteAsync(buffer, 0, read);
                            downloaded += read;

                            // Update the progress bar, but only when the whole
                            // percent changes so the UI isn't spammed. This runs
                            // on the UI thread (awaited from it).
                            if (total is > 0)
                            {
                                int percent = (int)(downloaded * 100 / total.Value);
                                if (percent != lastPercent)
                                {
                                    lastPercent = percent;
                                    _statusText.Text = $"Downloading update... {percent}%  ({Program.FormatSize(downloaded)} / {Program.FormatSize(total.Value)})";
                                    _progressBar.Value = percent;
                                }
                            }
                            else
                            {
                                _statusText.Text = "Downloading update... " + Program.FormatSize(downloaded);
                            }
                        }
                    }

                    long size = new FileInfo(destination).Length;
                    Program.Log($"Downloaded {size} bytes (attempt {attempt}).");

                    // Security: verify the download against the SHA-256 digest
                    // GitHub's API reports for the release asset, so a tampered
                    // or corrupted file is never extracted.
                    if (!string.IsNullOrEmpty(_options.Sha256))
                    {
                        byte[] hash;
                        await using (var verify = File.OpenRead(destination))
                            hash = await SHA256.HashDataAsync(verify);
                        string actual = Convert.ToHexString(hash).ToLowerInvariant();
                        if (!string.Equals(actual, _options.Sha256, StringComparison.OrdinalIgnoreCase))
                            throw new SecurityAbortException(
                                $"Checksum mismatch - the download is corrupt or was tampered with.\n" +
                                $"Expected: sha256:{_options.Sha256}\nActual:   sha256:{actual}");
                        Program.Log("SHA-256 checksum verified.");
                    }
                    else
                    {
                        Program.Log("WARNING: no checksum provided; integrity verification skipped.");
                    }

                    return;
                }
                catch (SecurityAbortException)
                {
                    throw; // policy violations and tampering must not be retried
                }
                catch (Exception ex)
                {
                    lastError = ex;
                    Program.Log($"Download attempt {attempt} failed: {ex.Message}");
                    if (attempt < 3)
                        await Task.Delay(2000);
                }
            }

            throw new InvalidOperationException("Download failed after 3 attempts.", lastError);
        }

        /// <summary>
        /// Thrown for security policy violations (disallowed host, checksum
        /// mismatch, implausible archive). These abort the update immediately
        /// instead of being retried.
        /// </summary>
        private sealed class SecurityAbortException : Exception
        {
            public SecurityAbortException(string message) : base(message) { }
        }

        /// <summary>Upper bound for the total (uncompressed) size of a release archive.</summary>
        private const long MaxExtractedBytes = 500L * 1024 * 1024;

        /// <summary>
        /// Sanity-checks a release archive before it is extracted over the
        /// installation directory: it must contain the application executable
        /// at its root, and its total uncompressed size must stay within a
        /// sane bound. This prevents extracting arbitrary archives.
        /// </summary>
        private static void ValidateZipArchive(string zipPath)
        {
            using var archive = ZipFile.OpenRead(zipPath);

            long totalSize = 0;
            bool hasAppExe = false;

            foreach (var entry in archive.Entries)
            {
                totalSize += entry.Length;

                string name = entry.FullName.Replace('\\', '/');
                if (string.Equals(name, "SCUMQuestEditor.exe", StringComparison.OrdinalIgnoreCase))
                    hasAppExe = true;
            }

            if (!hasAppExe)
                throw new SecurityAbortException(
                    "The downloaded archive does not contain SCUMQuestEditor.exe and does not " +
                    "look like a SCUMQuestEditor release. Refusing to extract it.");

            if (totalSize > MaxExtractedBytes)
                throw new SecurityAbortException(
                    $"The downloaded archive expands to {totalSize / (1024 * 1024)} MB, exceeding the " +
                    $"{MaxExtractedBytes / (1024 * 1024)} MB limit. Refusing to extract it.");
        }

        /// <summary>
        /// Extracts a zip over the destination directory, retrying files that are
        /// temporarily locked. A file can stay locked for a moment after the
        /// process using it exited (antivirus scanning, delayed handle release),
        /// so a single failure shouldn't abort the whole update. Also guards
        /// against zip entries escaping the destination directory.
        /// </summary>
        private static void ExtractZipWithRetry(string zipPath, string destinationDir)
        {
            string destFull = Path.GetFullPath(destinationDir);
            if (!destFull.EndsWith(Path.DirectorySeparatorChar))
                destFull += Path.DirectorySeparatorChar;

            using var archive = ZipFile.OpenRead(zipPath);

            foreach (var entry in archive.Entries)
            {
                string destinationPath = Path.GetFullPath(Path.Combine(destinationDir, entry.FullName));

                if (!destinationPath.StartsWith(destFull, StringComparison.OrdinalIgnoreCase))
                {
                    Program.Log($"Skipping unexpected zip entry: {entry.FullName}");
                    continue;
                }

                if (Path.GetFileName(destinationPath).Length == 0)
                {
                    Directory.CreateDirectory(destinationPath); // directory entry
                    continue;
                }

                string? entryDir = Path.GetDirectoryName(destinationPath);
                if (!string.IsNullOrEmpty(entryDir))
                    Directory.CreateDirectory(entryDir);

                string fileName = Path.GetFileName(destinationPath);
                for (int attempt = 1; ; attempt++)
                {
                    try
                    {
                        entry.ExtractToFile(destinationPath, overwrite: true);
                        break;
                    }
                    catch (IOException) when (attempt < 12)
                    {
                        Program.Log($"'{fileName}' is still locked (attempt {attempt}/12); retrying in 1 second...");
                        Thread.Sleep(1000);
                    }
                }
            }
        }
    }
}