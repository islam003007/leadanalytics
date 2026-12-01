using LeadAnalytics.Application.Abstractions;
using LeadAnalytics.Application.Abstractions.Messaging;
using LeadAnalytics.Application.Constants;
using LeadAnalytics.Application.Features.Leads.Common;
using LeadAnalytics.Domain.Leads;
using LeadAnalytics.SharedKernel;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace LeadAnalytics.Application.Features.Leads;

public record GetLeadsQuery(
    string? Search,
    string? StatusId,
    string? SourceId,
    long? AssignedToId,
    bool Unassigned,
    string SortBy,
    string SortDir,
    int Page,
    int PageSize,
    DateOnly? CreatedFrom,
    DateOnly? CreatedTo) : IQuery<GetLeadsResponse>;

public record GetLeadsResponse(
    IReadOnlyList<GetLeadsResponse.LeadItem> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages)
{
    public record LeadItem(
        Guid Id,
        long BitrixId,
        string Name,
        string? Phone,
        string? Email,
        string? SourceId,
        string? SourceName,
        string? StatusId,
        string? StatusName,
        long? AssignedToId,
        string? AssignedToName,
        DateTime CreatedAtUtc);
}

internal class GetLeadsQueryValidator : AbstractValidator<GetLeadsQuery>
{
    private static readonly string[] SortFields =
        ["createdAt", "name", "status", "source", "assignedTo"];

    public GetLeadsQueryValidator()
    {
        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1);

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, PaginationConstants.MaxPageSize);

        RuleFor(x => x.SortBy)
            .Must(x => SortFields.Contains(x, StringComparer.OrdinalIgnoreCase))
            .WithMessage("Unsupported sort field.");

        RuleFor(x => x.SortDir)
            .Must(x => x.Equals("asc", StringComparison.OrdinalIgnoreCase)
                || x.Equals("desc", StringComparison.OrdinalIgnoreCase))
            .WithMessage("Sort direction must be 'asc' or 'desc'.");

        RuleFor(x => x)
            .Must(x => !x.Unassigned || x.AssignedToId is null)
            .WithMessage("'Unassigned' cannot be combined with 'AssignedToId'.");

        RuleFor(x => x.CreatedTo)
            .GreaterThanOrEqualTo(x => x.CreatedFrom!.Value)
            .When(x => x.CreatedFrom is not null && x.CreatedTo is not null)
            .WithMessage("'Created To' must not be before 'Created From'.");
    }
}

internal class GetLeadsQueryHandler(IAppDbContext dbContext) : IQueryHandler<GetLeadsQuery, GetLeadsResponse>
{
    public async Task<Result<GetLeadsResponse>> HandleAsync(
        GetLeadsQuery query,
        CancellationToken cancellationToken)
    {
        var leads = dbContext.Leads
            .AsNoTracking()
            .Where(x => !x.IsDeleted);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLowerInvariant();
            leads = leads.Where(x =>
                x.Title.ToLower().Contains(search) ||
                (x.FirstName != null && x.FirstName.ToLower().Contains(search)) ||
                (x.LastName != null && x.LastName.ToLower().Contains(search)) ||
                (x.Phone != null && x.Phone.ToLower().Contains(search)) ||
                (x.Email != null && x.Email.ToLower().Contains(search)));
        }

        if (!string.IsNullOrWhiteSpace(query.StatusId))
            leads = leads.Where(x => x.StatusId == query.StatusId);

        if (!string.IsNullOrWhiteSpace(query.SourceId))
            leads = leads.Where(x => x.SourceId == query.SourceId);

        if (query.Unassigned)
            leads = leads.Where(x => x.AssignedToId == null);
        else if (query.AssignedToId is not null)
            leads = leads.Where(x => x.AssignedToId == query.AssignedToId);

        if (query.CreatedFrom is not null)
        {
            var from = query.CreatedFrom.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            leads = leads.Where(x => x.CreatedAtUtc >= from);
        }

        if (query.CreatedTo is not null)
        {
            var to = query.CreatedTo.Value.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            leads = leads.Where(x => x.CreatedAtUtc < to);
        }

        var totalCount = await leads.CountAsync(cancellationToken);
        var totalPages = totalCount == 0
            ? 0
            : (int)Math.Ceiling(totalCount / (double)query.PageSize);

        leads = ApplySort(leads, query.SortBy, query.SortDir);

        var items = await leads
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(x => new GetLeadsResponse.LeadItem(
                x.Id,
                x.BitrixId,
                x.DisplayName,
                x.Phone,
                x.Email,
                x.SourceId,
                x.SourceName,
                x.StatusId,
                x.StatusName,
                x.AssignedToId,
                x.AssignedToName,
                x.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return new GetLeadsResponse(items, query.Page, query.PageSize, totalCount, totalPages);
    }

    private static IQueryable<Lead> ApplySort(IQueryable<Lead> leads, string sortBy, string sortDir)
    {
        var descending = sortDir.Equals("desc", StringComparison.OrdinalIgnoreCase);

        IOrderedQueryable<Lead> ordered = sortBy.ToLowerInvariant() switch
        {
            "name" => descending
                ? leads.OrderByDescending(x => x.Title).ThenByDescending(x => x.BitrixId)
                : leads.OrderBy(x => x.Title).ThenBy(x => x.BitrixId),
            "status" => descending
                ? leads.OrderByDescending(x => x.StatusName).ThenByDescending(x => x.BitrixId)
                : leads.OrderBy(x => x.StatusName).ThenBy(x => x.BitrixId),
            "source" => descending
                ? leads.OrderByDescending(x => x.SourceName).ThenByDescending(x => x.BitrixId)
                : leads.OrderBy(x => x.SourceName).ThenBy(x => x.BitrixId),
            "assignedto" => descending
                ? leads.OrderByDescending(x => x.AssignedToName).ThenByDescending(x => x.BitrixId)
                : leads.OrderBy(x => x.AssignedToName).ThenBy(x => x.BitrixId),
            _ => descending
                ? leads.OrderByDescending(x => x.CreatedAtUtc).ThenByDescending(x => x.BitrixId)
                : leads.OrderBy(x => x.CreatedAtUtc).ThenBy(x => x.BitrixId)
        };

        return ordered;
    }
}
