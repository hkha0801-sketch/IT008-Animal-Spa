using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Animal_Spa.Models;

namespace Animal_Spa.Services;

public sealed record ApiUser(long Id, string FullName, string Phone);
public sealed record ApiSession(string AccessToken, string TokenType, DateTimeOffset ExpiresAtUtc, string Role, ApiUser User);
public sealed record ApiPet(long Id, long CustomerId, string Name, string Species, string? Gender, decimal? Weight, decimal? Height, string? DateOfBirth, string? SpecialNote, string Status);
public sealed record ApiCustomer(long Id, string FullName, string? Gender, string? Email, string Phone, string? Note, ApiPet[]? Pets, string Status, string? Address = null);
public sealed record ApiCustomerPage(ApiCustomer[] Items, string? NextCursor);

public sealed record ApiCategory(long Id, string Name, string? Description, string Status);
public sealed record ApiService(long Id, long CategoryId, string ServiceName, string? Description, string Status);
public sealed record ApiServiceOption(long Id, long ServiceId, string Species, decimal? MinWeight, decimal? MaxWeight, int DurationMinutes, decimal UnitPrice, string Status);

public sealed partial class PetSpaApi : IDisposable
{
    private readonly HttpClient _http;
    private ApiSession? _session;
    public ApiSession Session => _session ?? throw new InvalidOperationException("Not signed in.");
    public PetSpaApi()
    {
        _http = CreateHttpClient();
    }
    internal static HttpClient CreateHttpClient()
    {
        var url = Environment.GetEnvironmentVariable("PETSPA_API_BASE_URL") ?? "http://localhost:5052";
        var uri = new Uri(url.TrimEnd('/') + "/", UriKind.Absolute);
        if (uri.Scheme != Uri.UriSchemeHttps && !(uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback))
            throw new InvalidOperationException("Use HTTPS for a remote API.");
        return new HttpClient { BaseAddress = uri, Timeout = TimeSpan.FromSeconds(20) };
    }
    public async Task<ApiSession> LoginAsync(string phone, string password, string expectedRole)
    {
        using var response = await _http.PostAsJsonAsync("api/auth/login", new { phone, password });
        await Ensure(response);
        var session = await response.Content.ReadFromJsonAsync<ApiSession>() ?? throw new InvalidOperationException("Empty login response.");
        if (session.User == null || session.User.Id <= 0 || string.IsNullOrWhiteSpace(session.AccessToken) || !string.Equals(session.TokenType,"Bearer",StringComparison.OrdinalIgnoreCase) || session.ExpiresAtUtc <= DateTimeOffset.UtcNow)
            throw new InvalidOperationException("Invalid login response.");
        _session = session;
        if (!string.Equals(session.Role, expectedRole, StringComparison.OrdinalIgnoreCase) && !(expectedRole == "receptionist" && session.Role == "manager"))
        {
            // Reject mismatched role locally; do not revoke all devices as a side effect.
            _session = null;
            throw new InvalidOperationException("Account role does not match the selected login.");
        }
        return session;
    }
    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, object? body = null, string? idempotencyKey = null)
    {
        if (Session.ExpiresAtUtc <= DateTimeOffset.UtcNow) throw new InvalidOperationException("Session expired. Please log in again.");
        using var request = new HttpRequestMessage(method, path);
        if (body != null) request.Content = JsonContent.Create(body);
        if(idempotencyKey!=null)request.Headers.Add("Idempotency-Key",idempotencyKey);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Session.AccessToken);
        return await _http.SendAsync(request);
    }
    private async Task<T> GetAsync<T>(string path)
    {
        using var response = await SendAsync(HttpMethod.Get,path);
        await Ensure(response);
        return await response.Content.ReadFromJsonAsync<T>() ?? throw new InvalidOperationException("Empty API response.");
    }
    public async Task<CustomerDetailItem> GetCustomerAsync(long id)
    {
        var c = await GetAsync<ApiCustomer>($"api/customers/{id}");
        if (c.Id != id) throw new InvalidOperationException("Unexpected customer ID.");
        var pets = await GetAsync<ApiPet[]>($"api/customers/{id}/pets");
        if (pets.Any(p => p.CustomerId != id)) throw new InvalidOperationException("Unexpected pet owner.");
        return new CustomerDetailItem { Id = checked((int)c.Id), Name=c.FullName, Phone=c.Phone, Email=c.Email ?? "", Gender=DisplayGender(c.Gender), Note=c.Note ?? "", Address=c.Address ?? "", Pets=pets.Select(p=>new PetDetailItem { Id=checked((int)p.Id), Name=p.Name, Breed="—", Type=p.Species, Gender=DisplayGender(p.Gender), Weight=p.Weight?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "", Height=p.Height?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "", DateOfBirth=p.DateOfBirth ?? "", SpecialNote=p.SpecialNote ?? "", IsInactive=p.Status=="INACTIVE", AnimalIcon="/Animal-Spa;component/Asset/animal/"+(p.Species=="CAT"?"CAT.png":p.Species=="DOG"?"DOG.png":"BEAR.png") }).ToList() };
    }
    public async Task<ApiCustomer[]> GetCustomersAsync()
    {
        var customers = new List<ApiCustomer>();
        var seen = new HashSet<string>();
        string? cursor = null;
        do
        {
            var page = await GetAsync<ApiCustomerPage>("api/customers?pageSize=100" + (cursor == null ? "" : "&cursor=" + Uri.EscapeDataString(cursor)));
            customers.AddRange(page.Items);
            cursor = page.NextCursor;
            if (cursor != null && !seen.Add(cursor)) throw new InvalidOperationException("Repeated customer cursor.");
        } while (cursor != null);
        return customers.ToArray();
    }
    public async Task<ApiCategory[]> GetCategoriesAsync() => (await GetAsync<ApiCategory[]>("api/categories")).Where(x => x.Status == "ACTIVE").ToArray();
    public async Task<ApiService[]> GetServicesAsync(long categoryId) => (await GetAsync<ApiService[]>($"api/services?categoryId={categoryId}&activeOnly=true")).Where(x => x.CategoryId == categoryId && x.Status == "ACTIVE").ToArray();
    public Task<ApiService> GetServiceAsync(long id) => GetAsync<ApiService>($"api/services/{id}");
    public async Task<ApiServiceOption[]> GetOptionsAsync(long id) => (await GetAsync<ApiServiceOption[]>($"api/services/{id}/options?activeOnly=true")).Where(x => x.ServiceId == id && x.Status == "ACTIVE").ToArray();
    private async Task<T> WriteAsync<T>(HttpMethod method, string path, object body)
    {
        using var response = await SendAsync(method, path, body);
        await Ensure(response);
        return await response.Content.ReadFromJsonAsync<T>() ?? throw new InvalidOperationException("Empty API response.");
    }
    private static string? Optional(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    public Task<ApiCustomer> SaveCustomerAsync(CustomerDetailItem c)
    {
        var gender = Optional(c.Gender)?.ToUpperInvariant();
        if(c.Id == 0) {
            if (!string.IsNullOrWhiteSpace(c.Note)) throw new InvalidOperationException("Create customer does not accept Note. Save the profile first, then edit Note.");
            return WriteAsync<ApiCustomer>(HttpMethod.Post,"api/customers",new { fullName=c.Name, phone=c.Phone, gender, email=Optional(c.Email), address=Optional(c.Address) });
        }
        return WriteAsync<ApiCustomer>(HttpMethod.Put,$"api/customers/{c.Id}",new { fullName=c.Name, phone=c.Phone, gender, email=Optional(c.Email), note=Optional(c.Note), address=Optional(c.Address) });
    }
    public Task<ApiCustomer> DeactivateCustomerAsync(int id) => WriteAsync<ApiCustomer>(HttpMethod.Put,$"api/customers/{id}",new { status="INACTIVE" });
    private static decimal? Measurement(string s) {
        if (string.IsNullOrWhiteSpace(s)) return null;
        if (!decimal.TryParse(s,System.Globalization.NumberStyles.AllowDecimalPoint,System.Globalization.CultureInfo.InvariantCulture,out var n) || n<=0 || n>9999.99m) throw new InvalidOperationException("Enter a positive measurement (e.g. 2.5), without units.");
        return n;
    }
    private static string? BirthDate(string s) {
        if(string.IsNullOrWhiteSpace(s)) return null;
        if(!DateOnly.TryParseExact(s,new[]{"yyyy-MM-dd","dd/MM/yyyy","d/M/yyyy"},System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out var d)) throw new InvalidOperationException("Use dd/MM/yyyy or yyyy-MM-dd for Birth Day.");
        return d.ToString("yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture);
    }
    public Task<ApiPet> SavePetAsync(int owner, PetDetailItem p) {
        var species=p.Type.Trim().ToUpperInvariant();
        if(species is not ("DOG" or "CAT" or "CHICKEN" or "FISH" or "OTHER")) throw new InvalidOperationException("Species must be DOG, CAT, CHICKEN, FISH or OTHER.");
        var gender=Optional(p.Gender)?.ToUpperInvariant(); var weight=Measurement(p.Weight); var height=Measurement(p.Height); var dateOfBirth=BirthDate(p.DateOfBirth);
        if(p.Id==0) return WriteAsync<ApiPet>(HttpMethod.Post,$"api/customers/{owner}/pets",new {customersId=owner,name=p.Name,species,gender,weight,height,dateOfBirth,specialNote=Optional(p.SpecialNote)});
        return WriteAsync<ApiPet>(HttpMethod.Put,$"api/pets/{p.Id}",new {name=p.Name,species,gender,weight,height,dateOfBirth,specialNote=Optional(p.SpecialNote)});
    }
    public Task<ApiPet> DeactivatePetAsync(int id) => WriteAsync<ApiPet>(HttpMethod.Put,$"api/pets/{id}",new {status="INACTIVE"});
    private static string DisplayGender(string? g) => g?.ToUpperInvariant() switch { "MALE"=>"Male", "FEMALE"=>"Female", "OTHER"=>"Other", _=>"" };
    public async Task LogoutAsync()
    {
        try { if (_session != null && _session.ExpiresAtUtc > DateTimeOffset.UtcNow) { using var response = await SendAsync(HttpMethod.Post,"api/auth/logout"); if(response.StatusCode != HttpStatusCode.Unauthorized) await Ensure(response); } }
        finally { _session=null; _knownAssignments.Clear(); }
    }
    private static Task Ensure(HttpResponseMessage response)
    {
        if (!response.IsSuccessStatusCode) throw new ApiFailure(response.StatusCode);
        return Task.CompletedTask;
    }
    public void Dispose() { _session=null; _knownAssignments.Clear(); _http.Dispose(); }
}
public sealed class ApiFailure : Exception
{
    public HttpStatusCode Status {get;}
    public ApiFailure(HttpStatusCode status) : base(status switch { HttpStatusCode.Unauthorized=>"Invalid credentials or expired session.", HttpStatusCode.Forbidden=>"Permission denied.", HttpStatusCode.TooManyRequests=>"Too many requests. Try again later.", _=>$"API request failed ({(int)status})." }) { Status=status; }
}
