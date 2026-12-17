namespace CmsBlazor.Integration.PuppeteerPdf.Interfaces;

public interface IHtmlToPdfRenderer
{
    Task<byte[]> RenderAsync(string html, CancellationToken cancellationToken = default);
}
