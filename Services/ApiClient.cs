using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Animal_Spa.Models;

namespace Animal_Spa.Services
{
    public class ApiClient
    {
        private static readonly HttpClient HttpClient = PetSpaApi.CreateHttpClient();

        public Task<ApiReply<CustomerRegistration>> RegisterAsync(string phone, string password, string activationToken)
            => SendAsync<CustomerRegistration>(HttpMethod.Post, "api/auth/register", body: new { phone, password, activationToken });

        public async Task<ApiReply<AccountProfile[]>> GetCustomersAsync(LoginResponse session)
        {
            var profiles = new List<AccountProfile>();
            var seen = new HashSet<string>();
            string? cursor = null;
            while (true)
            {
                var reply = await SendAsync<AccountProfilePage>(HttpMethod.Get,
                    "api/customers?pageSize=100" + (cursor is null ? "" : "&cursor=" + Uri.EscapeDataString(cursor)), session);
                if (reply.Value is not { } page) return new(reply.Status, null);
                profiles.AddRange(page.Items);
                cursor = page.NextCursor;
                if (cursor is null) return new(reply.Status, profiles.ToArray());
                if (!seen.Add(cursor)) return new(null, null);
            }
        }

        public Task<ApiReply<AccountProfile[]>> GetStaffAsync(LoginResponse session)
            => SendAsync<AccountProfile[]>(HttpMethod.Get, "api/staff", session);

        public Task<ApiReply<ActivationCode>> IssueActivationAsync(LoginResponse session, long customerId)
            => SendAsync<ActivationCode>(HttpMethod.Post, $"api/auth/customers/{customerId}/activation", session);

        public Task<ApiReply<StaffAccount>> CreateStaffAccountAsync(LoginResponse session, long staffId, string password)
            => SendAsync<StaffAccount>(HttpMethod.Post, "api/auth/staff-accounts", session, new { staffId, password });

        public Task<ApiReply<object>> UpdateStaffAccountAsync(LoginResponse session, long staffId, object changes)
            => SendAsync<object>(HttpMethod.Patch, $"api/auth/staff-accounts/{staffId}", session, changes);

        private static async Task<ApiReply<T>> SendAsync<T>(
            HttpMethod method, string path, LoginResponse? session = null, object? body = null)
        {
            using var request = new HttpRequestMessage(method, path);
            if (session is not null)
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
            if (body is not null)
                request.Content = JsonContent.Create(body);

            try
            {
                using var response = await HttpClient.SendAsync(request);
                var value = response.IsSuccessStatusCode && response.StatusCode != HttpStatusCode.NoContent
                    ? await response.Content.ReadFromJsonAsync<T>()
                    : default;
                return new(response.StatusCode, value);
            }
            catch (HttpRequestException)
            {
                return new(null, default);
            }
            catch (TaskCanceledException)
            {
                return new(null, default);
            }
            catch (JsonException)
            {
                return new(null, default);
            }
        }

    }

    public sealed record ApiReply<T>(HttpStatusCode? Status, T? Value);
}
