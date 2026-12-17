using CmsBlazor.Core.Interfaces;

public interface IExceptionResponse : IApiResponse
{
    Exception Exception { get; set; }
}