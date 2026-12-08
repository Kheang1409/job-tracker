using JobTracker.UserService.Application.Jobs.Queries;
using JobTracker.UserService.Application.Repositories;
using JobTracker.UserService.Domain.Entities;
using MediatR;

namespace JobTracker.UserService.Application.Jobs.Commands;

public record CreateSavedSearchCommand(
    string UserId,
    string Name,
    JobSearchFilters Filters,
    bool AlertEnabled = false,
    AlertFrequency AlertFrequency = AlertFrequency.Daily) : IRequest<SavedSearch>;

public class CreateSavedSearchCommandHandler : IRequestHandler<CreateSavedSearchCommand, SavedSearch>
{
    private readonly ISavedSearchRepository _savedSearchRepository;

    public CreateSavedSearchCommandHandler(ISavedSearchRepository savedSearchRepository)
    {
        _savedSearchRepository = savedSearchRepository;
    }

    public async Task<SavedSearch> Handle(CreateSavedSearchCommand request, CancellationToken cancellationToken)
    {
        var savedSearch = new SavedSearch(
            request.UserId,
            request.Name,
            request.Filters,
            request.AlertEnabled,
            request.AlertFrequency);

        await _savedSearchRepository.AddAsync(savedSearch, cancellationToken);
        return savedSearch;
    }
}

public record UpdateSavedSearchCommand(
    string UserId,
    string Id,
    string? Name = null,
    JobSearchFilters? Filters = null,
    bool? AlertEnabled = null,
    AlertFrequency? AlertFrequency = null) : IRequest<SavedSearch>;

public class UpdateSavedSearchCommandHandler : IRequestHandler<UpdateSavedSearchCommand, SavedSearch>
{
    private readonly ISavedSearchRepository _savedSearchRepository;

    public UpdateSavedSearchCommandHandler(ISavedSearchRepository savedSearchRepository)
    {
        _savedSearchRepository = savedSearchRepository;
    }

    public async Task<SavedSearch> Handle(UpdateSavedSearchCommand request, CancellationToken cancellationToken)
    {
        var savedSearch = await _savedSearchRepository.GetByIdAsync(request.Id, cancellationToken);

        if (savedSearch == null)
            throw new InvalidOperationException("Saved search not found.");

        if (savedSearch.UserId != request.UserId)
            throw new UnauthorizedAccessException("Not authorized to update this saved search.");

        if (request.Name != null)
            savedSearch.UpdateName(request.Name);

        if (request.Filters != null)
            savedSearch.UpdateFilters(request.Filters);

        if (request.AlertEnabled.HasValue || request.AlertFrequency.HasValue)
            savedSearch.UpdateAlertSettings(request.AlertEnabled ?? savedSearch.AlertEnabled, request.AlertFrequency ?? savedSearch.AlertFrequency);

        await _savedSearchRepository.UpdateAsync(savedSearch, cancellationToken);
        return savedSearch;
    }
}

public record DeleteSavedSearchCommand(
    string UserId,
    string Id) : IRequest;

public class DeleteSavedSearchCommandHandler : IRequestHandler<DeleteSavedSearchCommand>
{
    private readonly ISavedSearchRepository _savedSearchRepository;

    public DeleteSavedSearchCommandHandler(ISavedSearchRepository savedSearchRepository)
    {
        _savedSearchRepository = savedSearchRepository;
    }

    public async Task Handle(DeleteSavedSearchCommand request, CancellationToken cancellationToken)
    {
        var savedSearch = await _savedSearchRepository.GetByIdAsync(request.Id, cancellationToken);

        if (savedSearch == null)
            throw new InvalidOperationException("Saved search not found.");

        if (savedSearch.UserId != request.UserId)
            throw new UnauthorizedAccessException("Not authorized to delete this saved search.");

        await _savedSearchRepository.DeleteAsync(request.Id, cancellationToken);
    }
}

public record RunSavedSearchCommand(
    string UserId,
    string Id) : IRequest<PagedJobSearchResult>;

public class RunSavedSearchCommandHandler : IRequestHandler<RunSavedSearchCommand, PagedJobSearchResult>
{
    private readonly ISavedSearchRepository _savedSearchRepository;
    private readonly IMediator _mediator;

    public RunSavedSearchCommandHandler(ISavedSearchRepository savedSearchRepository, IMediator mediator)
    {
        _savedSearchRepository = savedSearchRepository;
        _mediator = mediator;
    }

    public async Task<PagedJobSearchResult> Handle(RunSavedSearchCommand request, CancellationToken cancellationToken)
    {
        var savedSearch = await _savedSearchRepository.GetByIdAsync(request.Id, cancellationToken);

        if (savedSearch == null)
            throw new InvalidOperationException("Saved search not found.");

        if (savedSearch.UserId != request.UserId)
            throw new UnauthorizedAccessException("Not authorized to run this saved search.");

        savedSearch.RecordRun();
        await _savedSearchRepository.UpdateAsync(savedSearch, cancellationToken);

        // Execute the search
        var query = new SearchJobsQuery(
            request.UserId,
            savedSearch.Filters.Query,
            savedSearch.Filters.Location,
            savedSearch.Filters.Remote,
            savedSearch.Filters.ExperienceLevel,
            savedSearch.Filters.JobType,
            savedSearch.Filters.SalaryMin,
            savedSearch.Filters.SalaryMax,
            savedSearch.Filters.DatePosted,
            savedSearch.Filters.PageNumber,
            savedSearch.Filters.PageSize,
            savedSearch.Filters.SortBy);

        return await _mediator.Send(query, cancellationToken);
    }
}

public record GetSavedSearchesQuery(string UserId) : IRequest<List<SavedSearch>>;

public class GetSavedSearchesQueryHandler : IRequestHandler<GetSavedSearchesQuery, List<SavedSearch>>
{
    private readonly ISavedSearchRepository _savedSearchRepository;

    public GetSavedSearchesQueryHandler(ISavedSearchRepository savedSearchRepository)
    {
        _savedSearchRepository = savedSearchRepository;
    }

    public async Task<List<SavedSearch>> Handle(GetSavedSearchesQuery request, CancellationToken cancellationToken)
    {
        var searches = await _savedSearchRepository.GetByUserIdAsync(request.UserId, cancellationToken);
        return searches.ToList();
    }
}