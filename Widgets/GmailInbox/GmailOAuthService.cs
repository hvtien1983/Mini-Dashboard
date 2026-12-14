using System.IO;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Gmail.v1;
using Google.Apis.Services;
using Google.Apis.Util.Store;

namespace MiniDashboard.Widgets.GmailInbox;

public sealed class GmailOAuthService : IGmailAuthService
{
    private static readonly string[] Scopes = [GmailService.Scope.GmailReadonly];
    private readonly string _credentialsJsonPath;
    private readonly string _tokenStorePath;
    private UserCredential? _credential;

    public GmailOAuthService(string? credentialsJsonPath = null, string? tokenStorePath = null)
    {
        string appLocalDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MiniDashboard");

        _credentialsJsonPath = credentialsJsonPath
            ?? Path.Combine(AppContext.BaseDirectory, "Resources", "credentials.json");
        _tokenStorePath = tokenStorePath
            ?? Path.Combine(appLocalDir, "gmail-token");
    }

    public bool IsSignedIn => _credential is not null;
    public string? ConnectedEmail { get; private set; }

    public async Task<bool> SignInAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_credentialsJsonPath))
            throw new FileNotFoundException("Không tìm thấy file OAuth client credentials.json.", _credentialsJsonPath);

        await using var stream = new FileStream(_credentialsJsonPath, FileMode.Open, FileAccess.Read);
        var secrets = await GoogleClientSecrets.FromStreamAsync(stream, cancellationToken);

        _credential = await GoogleWebAuthorizationBroker.AuthorizeAsync(
            secrets.Secrets,
            Scopes,
            user: "default-user",
            taskCancellationToken: cancellationToken,
            dataStore: new FileDataStore(_tokenStorePath, fullPath: true));

        var service = CreateGmailService();
        var profile = await service.Users.GetProfile("me").ExecuteAsync(cancellationToken);
        ConnectedEmail = profile.EmailAddress;
        return true;
    }

    public async Task SignOutAsync(CancellationToken cancellationToken = default)
    {
        if (_credential is not null)
        {
            await _credential.RevokeTokenAsync(cancellationToken);
            _credential = null;
        }

        ConnectedEmail = null;
        if (Directory.Exists(_tokenStorePath))
        {
            Directory.Delete(_tokenStorePath, recursive: true);
        }
    }

    public GmailService CreateGmailService()
    {
        if (_credential is null)
            throw new InvalidOperationException("Chưa đăng nhập tài khoản Google.");

        return new GmailService(new BaseClientService.Initializer
        {
            HttpClientInitializer = _credential,
            ApplicationName = "MiniDashboard"
        });
    }
}