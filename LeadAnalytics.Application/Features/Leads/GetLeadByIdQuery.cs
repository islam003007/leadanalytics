using LeadAnalytics.Application.Abstractions;
using LeadAnalytics.Application.Abstractions.Messaging;
using LeadAnalytics.Application.Features.Integrations.Bitrix24.Common;
using LeadAnalytics.Domain.Errors;
using LeadAnalytics.SharedKernel;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace LeadAnalytics.Application.Features.Leads;

public record GetLeadByIdQuery(Guid Id) : IQuery<GetLeadByIdResponse>;

public record GetLeadByIdResponse(
    Guid Id,
    long BitrixId,
    string Name,
    string? FirstName,
    string? LastName,
    string? Phone,
    string? Email,
    string? SourceId,
    string? SourceName,
    string? StatusId,
    string? StatusName,
    long? AssignedToId,
    string? AssignedToName,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    DateTime SyncedAtUtc,
    string? BitrixUrl);

internal class GetLeadByIdQueryValidator : AbstractValidator<GetLeadByIdQuery>
{
    public GetLeadByIdQueryValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

internal class GetLeadByIdQueryHandler(
    IAppDbContext dbContext,
    IOptions<Bitrix24Options> options) :
    IQueryHandler<GetLeadByIdQuery, GetLeadByIdResponse>
{
    public async Task<Result<GetLeadByIdResponse>> HandleAsync(
        GetLeadByIdQuery query,
        CancellationToken cancellationToken)
    {
        var lead = await dbContext.Leads
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == query.Id && !x.IsDeleted, cancellationToken);

        if (lead is null)
            return Result.Failure<GetLeadByIdResponse>(LeadErrors.NotFound(query.Id));

        var portalUrl = options.Value.PortalUrl;
        var bitrixUrl = string.IsNullOrWhiteSpace(portalUrl)
            ? null
            : $"{portalUrl.TrimEnd('/')}/crm/lead/details/{lead.BitrixId}/";

        return new GetLeadByIdResponse(
            lead.Id,
            lead.BitrixId,
            lead.DisplayName,
            lead.FirstName,
            lead.LastName,
            lead.Phone,
            lead.Email,
            lead.SourceId,
            lead.SourceName,
            lead.StatusId,
            lead.StatusName,
            lead.AssignedToId,
            lead.AssignedToName,
            lead.CreatedAtUtc,
            lead.UpdatedAtUtc,
            lead.SyncedAtUtc,
            bitrixUrl);
    }
}
