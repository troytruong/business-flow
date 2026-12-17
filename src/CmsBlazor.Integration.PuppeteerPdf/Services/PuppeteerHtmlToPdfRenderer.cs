using CmsBlazor.Integration.PuppeteerPdf.Interfaces;
using Microsoft.Extensions.Logging;
using PuppeteerSharp;

namespace CmsBlazor.Integration.PuppeteerPdf.Services;

// Registered as a singleton -- launching a headless Chromium instance is expensive (hundreds of
// milliseconds to seconds), so one browser process is kept alive for the app's lifetime and a
// fresh Page is opened/closed per render. The browser itself is launched lazily on the first
// render call (not at startup) so it never blocks container startup/health checks; a
// SemaphoreSlim guards that lazy init so concurrent first requests don't race to launch twice.
public sealed class PuppeteerHtmlToPdfRenderer : IHtmlToPdfRenderer, IAsyncDisposable
{
    private readonly PuppeteerPdfOptions _options;
    private readonly ILogger<PuppeteerHtmlToPdfRenderer> _logger;
    private readonly SemaphoreSlim _launchLock = new(1, 1);
    private IBrowser _browser;

    public PuppeteerHtmlToPdfRenderer(PuppeteerPdfOptions options, ILogger<PuppeteerHtmlToPdfRenderer> logger)
    {
        _options = options;
        _logger = logger;
    }

    public async Task<byte[]> RenderAsync(string html, CancellationToken cancellationToken = default)
    {
        var browser = await GetOrLaunchBrowserAsync(cancellationToken);

        await using var page = await browser.NewPageAsync();
        await page.SetContentAsync(html);
        return await page.PdfDataAsync(new PdfOptions
        {
            Format = PuppeteerSharp.Media.PaperFormat.A4,
            PrintBackground = true,
            MarginOptions = new PuppeteerSharp.Media.MarginOptions
            {
                Top = "20px",
                Bottom = "20px",
                Left = "20px",
                Right = "20px"
            }
        });
    }

    private async Task<IBrowser> GetOrLaunchBrowserAsync(CancellationToken cancellationToken)
    {
        if (_browser is { IsClosed: false })
        {
            return _browser;
        }

        await _launchLock.WaitAsync(cancellationToken);
        try
        {
            if (_browser is { IsClosed: false })
            {
                return _browser;
            }

            var launchOptions = new LaunchOptions
            {
                Headless = true,
                // --disable-gpu/--disable-software-rasterizer: rendering a PDF never needs a GPU, and
                // no host running this (a Docker container, or a dev machine with no GPU
                // passthrough) has real GPU access to give it.
                Args = ["--no-sandbox", "--disable-setuid-sandbox", "--disable-dev-shm-usage", "--disable-gpu", "--disable-software-rasterizer"]
            };

            if (!string.IsNullOrWhiteSpace(_options.ExecutablePath))
            {
                launchOptions.ExecutablePath = _options.ExecutablePath;
            }
            else
            {
                launchOptions.ExecutablePath = await EnsureDownloadedChromiumAsync();
            }

            _browser = await Puppeteer.LaunchAsync(launchOptions);
            return _browser;
        }
        finally
        {
            _launchLock.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_browser is not null)
        {
            await _browser.CloseAsync();
        }
    }

    // Downloads PuppeteerSharp's bundled Chromium on first use, or reuses the cached copy.
    //
    // NOT under the temp folder, and not BrowserFetcher's own default either. The default is
    // "[app base directory]/.local-chromium", which inside the Docker image is owned by root while
    // the app runs as a non-root user. The temp folder is always writable, but macOS prunes files
    // there that it considers unused -- it once deleted everything in the cached Chrome except the
    // handful of files read on every launch (Info.plist, code signatures, the GPU helper and most
    // libraries all went), and every Chrome process then crashed at startup (EXC_BREAKPOINT in
    // ChromeMain). BrowserFetcher only checks that the install folder exists, so it kept reusing
    // the broken copy.
    private async Task<string> EnsureDownloadedChromiumAsync()
    {
        var downloadPath = string.IsNullOrWhiteSpace(_options.DownloadPath)
            ? DefaultDownloadPath()
            : _options.DownloadPath;
        _logger.LogInformation("No ExecutablePath configured -- using PuppeteerSharp's bundled Chromium under {DownloadPath}.", downloadPath);

        var fetcher = new BrowserFetcher(new BrowserFetcherOptions { Path = downloadPath });
        var installed = await fetcher.DownloadAsync();

        if (!IsIntact(installed.GetExecutablePath()))
        {
            _logger.LogWarning(
                "The cached Chromium {BuildId} under {DownloadPath} is incomplete -- some of its files were deleted. Downloading it again.",
                installed.BuildId, downloadPath);
            fetcher.Uninstall(installed.BuildId);
            installed = await fetcher.DownloadAsync();
        }

        return installed.GetExecutablePath();
    }

    private static string DefaultDownloadPath()
    {
        var root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        // A container user with no home directory has no such folder; fall back to temp there.
        return string.IsNullOrWhiteSpace(root)
            ? Path.Combine(Path.GetTempPath(), "puppeteer-chromium")
            : Path.Combine(root, "CmsBlazor", "puppeteer-chromium");
    }

    // A partly-deleted install still has its executable, so check for a file Chrome needs but does
    // not read on every launch. On macOS that is the app bundle's Info.plist (".../X.app/Contents/
    // MacOS/X" -> ".../X.app/Contents/Info.plist"), the first thing a prune removes. Elsewhere the
    // executable existing is the best cheap signal.
    private static bool IsIntact(string executablePath)
    {
        if (!File.Exists(executablePath))
        {
            return false;
        }

        if (!OperatingSystem.IsMacOS())
        {
            return true;
        }

        var contentsDirectory = Path.GetDirectoryName(Path.GetDirectoryName(executablePath));
        return contentsDirectory != null && File.Exists(Path.Combine(contentsDirectory, "Info.plist"));
    }
}
