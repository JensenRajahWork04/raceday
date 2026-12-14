using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace RaceDay.Web.Services
{
    /* The only class in the MVC project that talks to the Part 2 API.
       Typed client pattern from [1]. The API keeps its own server-side session, so the
       API's session cookie is copied into this user's MVC session after login and sent back on every call. */
    public class ApiClient
    {
        private const string ApiCookieName = ".RaceDay.Session";
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

        private readonly HttpClient _http;
        private readonly IHttpContextAccessor _accessor;
        private readonly string _publicBaseUrl;

        public ApiClient(HttpClient http, IHttpContextAccessor accessor, IConfiguration config)
        {
            _http = http;
            _accessor = accessor;
            _publicBaseUrl = (config["ApiPublicUrl"] ?? "http://localhost:5298").TrimEnd('/');
        }

        private ISession Session => _accessor.HttpContext!.Session;

        public Task<ApiResult<T>> GetAsync<T>(string url)
        {
            return SendAsync<T>(HttpMethod.Get, url, null);
        }

        public Task<ApiResult<T>> PostAsync<T>(string url, object? body = null)
        {
            return SendAsync<T>(HttpMethod.Post, url, ToJson(body));
        }

        public Task<ApiResult<T>> PutAsync<T>(string url, object? body = null)
        {
            return SendAsync<T>(HttpMethod.Put, url, ToJson(body));
        }

        public Task<ApiResult<object>> DeleteAsync(string url)
        {
            return SendAsync<object>(HttpMethod.Delete, url, null);
        }

        public Task<ApiResult<T>> UploadAsync<T>(string url, IFormFile file)
        {
            var fileContent = new StreamContent(file.OpenReadStream());
            var contentType = string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType;
            fileContent.Headers.ContentType = new MediaTypeHeaderValue(contentType);

            var form = new MultipartFormDataContent();
            form.Add(fileContent, "file", file.FileName);
            return SendAsync<T>(HttpMethod.Post, url, form);
        }

        /* Image paths from the API are relative (local uploads) or already absolute (Azure Blob). */
        public string? PublicUrl(string? path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return null;
            }
            if (path.StartsWith("http://") || path.StartsWith("https://"))
            {
                return path;
            }
            return _publicBaseUrl + (path.StartsWith('/') ? path : "/" + path);
        }

        private static HttpContent? ToJson(object? body)
        {
            return body == null ? null : JsonContent.Create(body, body.GetType(), options: JsonOptions);
        }

        private async Task<ApiResult<T>> SendAsync<T>(HttpMethod method, string url, HttpContent? content)
        {
            using var request = new HttpRequestMessage(method, url) { Content = content };

            var cookie = Session.GetString(SessionKeys.ApiCookie);
            if (!string.IsNullOrEmpty(cookie))
            {
                request.Headers.Add("Cookie", cookie);
            }

            try
            {
                using var response = await _http.SendAsync(request);
                RememberApiCookie(response);
                var status = (int)response.StatusCode;

                if (response.IsSuccessStatusCode)
                {
                    if (response.StatusCode == HttpStatusCode.NoContent)
                    {
                        return new ApiResult<T> { Success = true, StatusCode = status };
                    }

                    var data = await response.Content.ReadFromJsonAsync<T>(JsonOptions);
                    return new ApiResult<T> { Success = true, StatusCode = status, Data = data };
                }

                if (response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    Session.Clear();
                }

                var body = await response.Content.ReadAsStringAsync();
                return new ApiResult<T> { Success = false, StatusCode = status, Error = ReadMessage(body, status) };
            }
            catch (HttpRequestException)
            {
                return Failure<T>(503, "The RaceDay service is not reachable right now. Please try again shortly.");
            }
            catch (TaskCanceledException)
            {
                return Failure<T>(504, "The RaceDay service took too long to respond. Please try again.");
            }
            catch (JsonException)
            {
                return Failure<T>(502, "The RaceDay service sent a response that could not be read.");
            }
        }

        private void RememberApiCookie(HttpResponseMessage response)
        {
            if (!response.Headers.TryGetValues("Set-Cookie", out var values))
            {
                return;
            }

            var raw = values.FirstOrDefault(v => v.StartsWith(ApiCookieName + "="));
            if (raw != null)
            {
                Session.SetString(SessionKeys.ApiCookie, raw.Split(';')[0]);
            }
        }

        private static ApiResult<T> Failure<T>(int status, string message)
        {
            return new ApiResult<T> { Success = false, StatusCode = status, Error = message };
        }

        /* The API answers errors as { "message": "..." } or as a validation problem with an "errors" object. */
        private static string ReadMessage(string body, int status)
        {
            try
            {
                using var doc = JsonDocument.Parse(body);
                var root = doc.RootElement;

                if (root.ValueKind == JsonValueKind.Object)
                {
                    if (root.TryGetProperty("message", out var message) && message.ValueKind == JsonValueKind.String)
                    {
                        return message.GetString() ?? FallbackMessage(status);
                    }

                    if (root.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
                    {
                        foreach (var field in errors.EnumerateObject())
                        {
                            if (field.Value.ValueKind == JsonValueKind.Array && field.Value.GetArrayLength() > 0)
                            {
                                return field.Value[0].GetString() ?? FallbackMessage(status);
                            }
                        }
                    }
                }
            }
            catch (JsonException)
            {
            }

            return FallbackMessage(status);
        }

        private static string FallbackMessage(int status)
        {
            return status switch
            {
                400 => "Some of the details entered are not valid.",
                401 => "Please log in to continue.",
                403 => "You do not have permission to do that.",
                404 => "That item could not be found.",
                409 => "That conflicts with existing data.",
                >= 500 => "The RaceDay service had a problem. Please try again.",
                _ => "The request could not be completed."
            };
        }
    }
}
