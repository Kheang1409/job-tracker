using JobTracker.UserService.Application.Repositories;
using JobTracker.UserService.Domain.Entities;
using MediatR;

namespace JobTracker.UserService.Application.Donations.Queries;

public record GetDonationQuery(string Id) : IRequest<Donation?>;

internal sealed class GetDonationQueryHandler(IDonationRepository repository)
    : IRequestHandler<GetDonationQuery, Donation?>
{
    public async Task<Donation?> Handle(GetDonationQuery request, CancellationToken cancellationToken)
    {
        return await repository.GetByIdAsync(request.Id, cancellationToken);
    }
}

public record GetDonationByProviderTransactionIdQuery(string ProviderTransactionId) : IRequest<Donation?>;

internal sealed class GetDonationByProviderTransactionIdQueryHandler(IDonationRepository repository)
    : IRequestHandler<GetDonationByProviderTransactionIdQuery, Donation?>
{
    public async Task<Donation?> Handle(GetDonationByProviderTransactionIdQuery request, CancellationToken cancellationToken)
    {
        return await repository.GetByProviderTransactionIdAsync(request.ProviderTransactionId, cancellationToken);
    }
}

public record GetDonationByProviderSessionIdQuery(string ProviderSessionId) : IRequest<Donation?>;

internal sealed class GetDonationByProviderSessionIdQueryHandler(IDonationRepository repository)
    : IRequestHandler<GetDonationByProviderSessionIdQuery, Donation?>
{
    public async Task<Donation?> Handle(GetDonationByProviderSessionIdQuery request, CancellationToken cancellationToken)
    {
        return await repository.GetByProviderSessionIdAsync(request.ProviderSessionId, cancellationToken);
    }
}

public record GetUserDonationsQuery(string UserId, int Page = 1, int PageSize = 20) : IRequest<PagedDonationResult>;

internal sealed class GetUserDonationsQueryHandler(IDonationRepository repository)
    : IRequestHandler<GetUserDonationsQuery, PagedDonationResult>
{
    public async Task<PagedDonationResult> Handle(GetUserDonationsQuery request, CancellationToken cancellationToken)
    {
        var donations = await repository.GetByUserIdAsync(request.UserId, request.Page, request.PageSize, cancellationToken);
        var totalCount = await repository.CountByUserIdAsync(request.UserId, cancellationToken);
        var totalPages = (int)Math.Ceiling((double)totalCount / request.PageSize);

        return new PagedDonationResult(
            donations.ToList(),
            totalCount,
            request.Page,
            request.PageSize,
            totalPages,
            request.Page < totalPages,
            request.Page > 1);
    }
}

public record PagedDonationResult(
    List<Donation> Items,
    int TotalCount,
    int PageNumber,
    int PageSize,
    int TotalPages,
    bool HasNextPage,
    bool HasPreviousPage);