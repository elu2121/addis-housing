using AddisHousing.Application.DTOs.Checker;

namespace AddisHousing.Application.Interfaces;

public interface ICheckerService
{
    Task<ServiceResult<Guid>> CreateCheckerAsync(Guid adminId, CreateCheckerRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<bool>> AssignCheckerAsync(Guid adminId, Guid listingId, AssignCheckerRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<List<CheckerAssignmentDto>>> GetMyAssignmentsAsync(Guid checkerId, CancellationToken cancellationToken = default);
    Task<ServiceResult<bool>> SubmitInspectionAsync(Guid checkerId, Guid listingId, SubmitInspectionRequest request, CancellationToken cancellationToken = default);
}
