namespace CmsBlazor.Integration.PuppeteerPdf;

public sealed class PuppeteerPdfOptions
{
    // Path to a pre-installed Chromium/Chrome binary (e.g. "/usr/bin/chromium" from apt in the
    // Docker image). Left empty, PuppeteerSharp downloads its own bundled Chromium on first use
    // instead -- fine for local dev, but the Docker image installs a system Chromium so no
    // outbound download is needed at container runtime.
    public string ExecutablePath { get; set; } = string.Empty;

    // Where that downloaded Chromium is cached when ExecutablePath is empty. Left empty, it goes to
    // the per-user local application data folder (~/Library/Application Support on macOS,
    // ~/.local/share on Linux, %LOCALAPPDATA% on Windows) -- deliberately NOT the temp folder,
    // which macOS prunes of files it considers unused, leaving a hollowed-out Chrome that crashes
    // on every launch.
    public string DownloadPath { get; set; } = string.Empty;
}
