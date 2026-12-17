using CmsBlazor.BusinessCommands.BackOffice.Files.Models.Requests;
using CmsBlazor.BusinessCommands.BackOffice.Files.Models.Responses;
using MediatR;

namespace CmsBlazor.BusinessCommands.BackOffice.Files.Interfaces.Queries;

public record GetFilesQuery(SearchCriteriaFileRequest CriteriaRequest) : IRequest<FilePaginatedResponse>;

public record GetFileByIdQuery(Guid Id) : IRequest<FileResponse>;

// Not a BaseResponse — see FileDownloadResult.
public record GetFileDownloadQuery(Guid Id) : IRequest<FileDownloadResult>;
