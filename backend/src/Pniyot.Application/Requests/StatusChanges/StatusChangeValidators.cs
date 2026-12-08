using FluentValidation;

namespace Pniyot.Application.Requests.StatusChanges;

public sealed class ChangeStatusCommandValidator : AbstractValidator<ChangeStatusCommand>
{
    public ChangeStatusCommandValidator()
    {
        RuleFor(c => c.Status).IsInEnum().WithMessage("סטטוס לא מוכר.");
        RuleFor(c => c.ExpectedVersion).GreaterThan(0UL)
            .WithMessage("חובה לשלוח expectedVersion: הגרסה של הבקשה כפי שהמשתמש ראה אותה.");
    }
}

public sealed class BulkChangeStatusCommandValidator : AbstractValidator<BulkChangeStatusCommand>
{
    public const int MaxItems = 100;

    public BulkChangeStatusCommandValidator()
    {
        RuleFor(c => c.Status).IsInEnum().WithMessage("סטטוס לא מוכר.");

        RuleFor(c => c.Items)
            .NotEmpty()
                .WithMessage("יש לבחור לפחות בקשה אחת.")
            .Must(items => items.Count <= MaxItems)
                .WithMessage($"עדכון מרוכז מקבל עד {MaxItems} בקשות.")
            .Must(items => items.Select(i => i.Id).Distinct().Count() == items.Count)
                .WithMessage("כל בקשה יכולה להופיע פעם אחת בלבד.");

        RuleForEach(c => c.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.Id).GreaterThan(0).WithMessage("מזהה הבקשה חייב להיות מספר חיובי.");
            item.RuleFor(i => i.ExpectedVersion).GreaterThan(0UL)
                .WithMessage("חובה לשלוח expectedVersion לכל בקשה.");
        });
    }
}
