using FluentValidation;
using Pniyot.Domain.Requests;

namespace Pniyot.Application.Requests.Queries;

public sealed class RequestListQueryValidator : AbstractValidator<RequestListQuery>
{
    public const int MaxPageSize = 100;
    public const int MaxPage = 10_000;
    public const int MaxSearchLength = 100;

    public RequestListQueryValidator()
    {
        RuleFor(q => q.Page).InclusiveBetween(1, MaxPage)
            .WithMessage($"מספר העמוד חייב להיות בין 1 ל-{MaxPage:N0}.");
        RuleFor(q => q.PageSize).InclusiveBetween(1, MaxPageSize)
            .WithMessage($"גודל העמוד חייב להיות בין 1 ל-{MaxPageSize}.");
        RuleFor(q => q.Search).MaximumLength(MaxSearchLength)
            .WithMessage($"טקסט החיפוש יכול להכיל עד {MaxSearchLength} תווים.");
        RuleFor(q => q.OrganizationName).MaximumLength(Request.OrganizationNameMaxLength)
            .WithMessage($"שם הארגון יכול להכיל עד {Request.OrganizationNameMaxLength} תווים.");
        RuleFor(q => q.AssignedTo).MaximumLength(Request.AssignedToMaxLength)
            .WithMessage($"שם המטפל יכול להכיל עד {Request.AssignedToMaxLength} תווים.");
        RuleForEach(q => q.Status).IsInEnum().WithMessage("סטטוס לא מוכר.");
        RuleForEach(q => q.Priority).IsInEnum().WithMessage("עדיפות לא מוכרת.");
        RuleFor(q => q.SortBy).IsInEnum().WithMessage("שדה המיון לא מוכר.");
        RuleFor(q => q.SortDirection).IsInEnum().WithMessage("כיוון המיון לא מוכר.");
        RuleFor(q => q.CreatedTo)
            .GreaterThanOrEqualTo(q => q.CreatedFrom)
            .When(q => q.CreatedFrom.HasValue && q.CreatedTo.HasValue)
            .WithMessage("תאריך הסיום חייב להיות זהה לתאריך ההתחלה או מאוחר ממנו.");
    }
}
