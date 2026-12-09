namespace TimeCrunch.SystemTests;

// 
// Non-functional (security) system tests, tracing to the PID's Security quality attribute
// ("zero unauthorized data disclosures") and draft ST-05.
// 
[TestFixture]
[Category("System")]
[Category("Security")]
public class SecuritySystemTests : SystemTest
{
    [TestCase("tasks")]
    [TestCase("goals")]
    [TestCase("profile")]
    [TestCase("profile/edit")]
    [TestCase("journal")]
    [TestCase("analytics")]
    [Property("ID", "ST-05")]
    public async Task SignedOutVisitorIsSentToLoginForEveryProtectedPage(string path)
    {
        await Page.GotoAsync(path);

        // The cookie middleware writes "ReturnUrl"; the in-app redirect writes "returnUrl".
        await Expect(Page).ToHaveURLAsync(new Regex(@"/login\?returnUrl=", RegexOptions.IgnoreCase));
    }

    [Test, Property("ID", "ST-23"), Category("REQ016")]
    public async Task UserCannotOpenAnotherUsersGoalByChangingTheAddress()
    {
        await SignedInNewUserAsync("owner");
        var goals = await Goals.OpenAsync();
        await goals.CreateQualitativeGoalAsync("Private goal of owner");
        var goalId = (await goals.OpenGoalAsync("Private goal of owner")).GoalId;
        await Shell.LogOutAsync();

        await SignedInNewUserAsync("intruder");
        var details = await new GoalDetailsPage(Page).OpenAsync(goalId);

        await Expect(details.NotFoundMessage).ToBeVisibleAsync();
        await Expect(Page.GetByText("Private goal of owner")).ToHaveCountAsync(0);
    }

    [Test, Property("ID", "ST-25")]
    public async Task RepeatedWrongPasswordsLockTheAccountTemporarily()
    {
        var user = await SignedInNewUserAsync("locked");
        await Shell.LogOutAsync();
        var login = await new LoginPage(Page).OpenAsync();

        for (var attempt = 1; attempt <= 5; attempt++)
        {
            await login.SubmitAsync(user.Username, "WrongPassw0rd");
        }
        await login.SubmitAsync(user.Username, user.Password); // correct, but locked

        await Expect(login.ErrorMessage).ToContainTextAsync("Too many failed attempts");
    }
}
