namespace PersonalFinance.AdminMvc.ViewModels;

public enum FeedbackKind { Success, Error, Warning, Information }

/// <summary>Presentation only; never infers success from message text or read state.</summary>
public static class FeedbackPresentation
{
    public static string Css(FeedbackKind kind) => "feedback-" + kind.ToString().ToLowerInvariant();
    public static FeedbackKind Notification(string? type) => type switch
    {
        "GoalMilestone" or "GoalCompleted" or "BillPaymentRecorded" or "PasswordChanged" => FeedbackKind.Success,
        "BillReminder" or "BudgetAlert" => FeedbackKind.Warning,
        "BillOverdue" => FeedbackKind.Error,
        _ => FeedbackKind.Information
    };
    public static FeedbackKind ReadResult(int status) => status switch
    {
        204 => FeedbackKind.Success,
        404 => FeedbackKind.Information,
        _ => FeedbackKind.Error
    };
}
