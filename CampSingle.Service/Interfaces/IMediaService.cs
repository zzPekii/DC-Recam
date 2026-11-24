namespace CampSingle.Service.Interfaces;

public enum DeleteMediaResult
{
    Success,
    NotFound,
    Forbidden
}

public interface IMediaService
{
    Task<DeleteMediaResult> DeleteAsync(int mediaId, string companyUserId, CancellationToken cancellationToken = default);
}
