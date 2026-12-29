using System.Windows.Input;

namespace ITDSWrapper.ViewModels.Components;

public class FeedbackMenuPageViewModel : MenuPageViewModel
{
    public required ICommand PositiveFeedbackCommand { get; init; }
    public required ICommand NegativeFeedbackCommand { get; init; }
    public required ICommand ProblemFeedbackCommand { get; init; }
}
