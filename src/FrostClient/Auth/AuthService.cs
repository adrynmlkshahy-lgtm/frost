using CmlLib.Core.Auth;
using CmlLib.Core.Auth.Microsoft;
using CmlLib.Core.Auth.Microsoft.Sessions;
using FrostClient.Branding;
using Microsoft.Identity.Client;
using XboxAuthNet.Game.Msal;
using XboxAuthNet.Game.Msal.OAuth;

namespace FrostClient.Auth;

public sealed record Account(MSession Session, string? SkinUrl);

// Official Microsoft -> Xbox -> Minecraft sign-in only. There is no offline or cracked path.
public sealed class AuthService
{
    private static readonly string AccountFile = Path.Combine(AppInfo.DataDir, "accounts.json");
    private string? _clientId;
    private IPublicClientApplication? _app;
    private JELoginHandler? _handler;

    private async Task<JELoginHandler> HandlerAsync(string clientId)
    {
        if (string.IsNullOrWhiteSpace(clientId))
            throw new InvalidOperationException("Microsoft sign-in needs your Azure client ID. Add it in Settings (see README).");
        if (_handler != null && clientId == _clientId) return _handler;

        Directory.CreateDirectory(AppInfo.DataDir);
        _app = await MsalClientHelper.BuildApplicationWithCache(clientId);
        _handler = new JELoginHandlerBuilder()
            .WithOAuthProvider(new MsalCodeFlowProvider(_app))
            .WithAccountManager(AccountFile)
            .Build();
        _clientId = clientId;
        return _handler;
    }

    public bool HasSavedAccount => File.Exists(AccountFile);

    public async Task<Account> SignInAsync(string clientId, CancellationToken token)
    {
        var handler = await HandlerAsync(clientId);
        return ToAccount(handler, await handler.AuthenticateInteractively(token));
    }

    public async Task<Account> RestoreAsync(string clientId, CancellationToken token)
    {
        var handler = await HandlerAsync(clientId);
        return ToAccount(handler, await handler.AuthenticateSilently(token));
    }

    public async Task SignOutAsync()
    {
        try
        {
            if (_handler != null) await _handler.Signout();
            if (_app != null) await MsalClientHelper.RemoveAccounts(_app);
        }
        finally
        {
            File.Delete(AccountFile);
            _handler = null;
        }
    }

    private static Account ToAccount(JELoginHandler handler, MSession session)
    {
        if (!session.CheckIsValid())
            throw new InvalidOperationException("Microsoft did not return a Minecraft profile for this account.");
        var account = handler.AccountManager.GetDefaultAccount() as JEGameAccount;
        return new Account(session, account?.Profile?.Skins.FirstOrDefault()?.Url);
    }
}
