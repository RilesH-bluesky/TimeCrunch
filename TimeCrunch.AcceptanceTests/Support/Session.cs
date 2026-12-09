namespace TimeCrunch.AcceptanceTests.Support;

// 
// Signs the scenario's people in and out. Given steps state facts ("Mia is signed in");
// how that is achieved lives here, not in the feature files.
// 
public class Session(IPage page, World world)
{
    // Makes sure the person's account exists, leaving nobody signed in.
    public async Task EnsureAccountAsync(string name)
    {
        if (world.Registered.Contains(name)) return;

        await SignOutAsync();
        await new RegisterPage(page).RegisterAsync(world.User(name));
        world.Registered.Add(name);
        world.SignedIn = name;
        await SignOutAsync();
    }

    // Signs the person in (creating their account first if needed).
    public async Task SignInAsAsync(string name)
    {
        if (world.SignedIn == name) return;

        await SignOutAsync();
        var user = world.User(name);
        if (world.Registered.Add(name))
        {
            await new RegisterPage(page).RegisterAsync(user);
        }
        else
        {
            await new LoginPage(page).LogInAsync(user);
        }
        world.SignedIn = name;
    }

    public async Task SignOutAsync()
    {
        if (world.SignedIn is null) return;

        var overview = new OverviewPage(page);
        await overview.OpenAsync(); // the Log out button is in the main layout
        await new AppShell(page).LogOutAsync();
        world.SignedIn = null;
    }
}
