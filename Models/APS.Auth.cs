using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Autodesk.Authentication;
using Autodesk.Authentication.Model;

public partial class APS
{
    private void InitializeAuth()
    {
        // AuthenticationClient will be created on-demand
    }

    // OSS bucket management and Model Derivative operate on app-owned resources and
    // require a 2-legged (client-credentials) token, NOT the 3-legged user token.
    private string _appToken;
    private DateTime _appTokenExpiresAt;
    private readonly List<Scopes> AppTokenScopes = new() { Scopes.DataRead, Scopes.DataWrite, Scopes.DataCreate, Scopes.BucketCreate, Scopes.BucketRead, Scopes.BucketDelete, Scopes.ViewablesRead };

    public async Task<string> GetAppToken()
    {
        // Reuse until ~1 minute before expiry.
        if (!string.IsNullOrEmpty(_appToken) && DateTime.UtcNow < _appTokenExpiresAt.AddMinutes(-1))
            return _appToken;

        var authenticationClient = new AuthenticationClient();
        var auth = await authenticationClient.GetTwoLeggedTokenAsync(_clientId, _clientSecret, AppTokenScopes);
        _appToken = auth.AccessToken;
        _appTokenExpiresAt = DateTime.UtcNow.AddSeconds((double)auth.ExpiresIn);
        return _appToken;
    }

    public string GetAuthorizationURL()
    {
        var authenticationClient = new AuthenticationClient();
        // Request both internal and public scopes
        var allScopes = new List<Scopes>(InternalTokenScopes) { Scopes.ViewablesRead };
        return authenticationClient.Authorize(_clientId, ResponseType.Code, _callbackUri, allScopes);
    }

    public async Task<Tokens> GenerateTokens(string code)
    {
        var authenticationClient = new AuthenticationClient();
        var internalAuth = await authenticationClient.GetThreeLeggedTokenAsync(_clientId, code, _callbackUri, clientSecret: _clientSecret);

        return new Tokens
        {
            PublicToken = internalAuth.AccessToken, // Use internal token as public for now
            InternalToken = internalAuth.AccessToken,
            RefreshToken = internalAuth.RefreshToken,
            ExpiresAt = DateTime.UtcNow.AddSeconds((double)internalAuth.ExpiresIn)
        };
    }

    public async Task<Tokens> RefreshTokens(Tokens tokens)
    {
        var authenticationClient = new AuthenticationClient();
        var internalAuth = await authenticationClient.RefreshTokenAsync(tokens.RefreshToken, _clientId, clientSecret: _clientSecret, scopes: InternalTokenScopes);
        return new Tokens
        {
            PublicToken = internalAuth.AccessToken, // Use internal token as public
            InternalToken = internalAuth.AccessToken,
            RefreshToken = internalAuth.RefreshToken,
            ExpiresAt = DateTime.UtcNow.AddSeconds((double)internalAuth.ExpiresIn)
        };
    }

    public async Task<UserInfo> GetUserProfile(Tokens tokens)
    {
        var authenticationClient = new AuthenticationClient();
        UserInfo userInfo = await authenticationClient.GetUserInfoAsync(tokens.InternalToken);
        return userInfo;
    }
}
