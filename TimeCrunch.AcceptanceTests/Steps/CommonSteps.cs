namespace TimeCrunch.AcceptanceTests.Steps;

// Steps shared by every feature.
[Binding]
public class CommonSteps(IPage page)
{
    // The message can appear anywhere the user would read it: a field error, an alert or a snackbar.
    [Then(@"^(?:\w+|they) (?:is|are) told ""(.*)""$")]
    public Task IsTold(string message) =>
        Assertions.Expect(page.GetByText(message).First).ToBeVisibleAsync();
}
