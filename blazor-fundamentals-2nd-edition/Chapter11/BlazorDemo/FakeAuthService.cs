public class FakeAuthService
{
    public string? CurrentUser { get; private set; }
    public bool IsLoggedIn => !string.IsNullOrEmpty(CurrentUser);

    public void Login(string username)
    {
        CurrentUser = username;
    }

    public void Logout()
    {
        CurrentUser = null;
    }
}
