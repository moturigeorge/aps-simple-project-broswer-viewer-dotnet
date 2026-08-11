using Autodesk.Authentication.Model;
using System.Collections.Generic;
using System.Net.Http;

public class Tokens
{
    public string InternalToken;
    public string PublicToken;
    public string RefreshToken;
    public System.DateTime ExpiresAt;
}

public partial class APS
{
    private readonly string _clientId;
    private readonly string _clientSecret;
    private readonly string _callbackUri;
    private readonly string _bucket;
    private readonly HttpClient _httpClient = new HttpClient();
    private readonly List<Scopes> InternalTokenScopes = new() { Scopes.DataRead, Scopes.DataWrite, Scopes.DataCreate, Scopes.BucketCreate, Scopes.BucketRead, Scopes.AccountRead, Scopes.AccountWrite };
    private readonly List<Scopes> PublicTokenScopes = new() { Scopes.ViewablesRead };

    public APS(string clientId, string clientSecret, string callbackUri, string bucket = null, OssRegion defaultRegion = OssRegion.US)
    {
        _clientId = clientId;
        _clientSecret = clientSecret;
        _callbackUri = callbackUri;
        _bucket = string.IsNullOrEmpty(bucket) ? string.Format("{0}-basic-app", _clientId.ToLower()) : bucket;
        _defaultRegion = defaultRegion;
        InitializeAuth();
    }
}
