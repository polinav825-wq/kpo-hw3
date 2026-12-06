using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace VyshBuild.Shared;

public sealed class ServiceCallException(string service, int status, Exception? cause = null)
    : Exception($"Сбой HTTP-вызова сервиса {service}.", cause)
{
    public int Status { get; } = status;

    public ApiException ToApiError(Guid? submissionId = null)
    {
        var (title, detail) = Status switch
        {
            404 => ("Запись не найдена", $"Сервис {service} не нашёл запрошенную запись."),
            503 => ("Сервис временно недоступен", $"Сервис {service} или его зависимость сейчас недоступны."),
            504 => ("Превышено время ожидания", $"Сервис {service} не успел завершить запрос."),
            _ => ("Ошибка межсервисного вызова", $"Сервис {service} не смог обработать запрос.")
        };

        if (submissionId is not null && Status != 404)
        {
            detail += " Сдача уже сохранена. Проверку можно повторить через POST /submissions/{submissionId}/analyze.";
        }
        return new ApiException(Status, title, detail, submissionId);
    }
}

public static class ServiceHttp
{
    public static async Task<T> ReadJsonAsync<T>(
        HttpClient client, string service, HttpRequestMessage request, CancellationToken cancellation)
        where T : class
    {
        using var response = await SendAsync(client, service, request, cancellation);
        try
        {
            return await response.Content.ReadFromJsonAsync<T>(cancellationToken: cancellation)
                ?? throw new ServiceCallException(service, 502);
        }
        catch (JsonException error)
        {
            throw new ServiceCallException(service, 502, error);
        }
        catch (NotSupportedException error)
        {
            throw new ServiceCallException(service, 502, error);
        }
    }

    public static async Task<byte[]> ReadBytesAsync(
        HttpClient client, string service, HttpRequestMessage request, CancellationToken cancellation)
    {
        using var response = await SendAsync(client, service, request, cancellation);
        return await response.Content.ReadAsByteArrayAsync(cancellation);
    }

    private static async Task<HttpResponseMessage> SendAsync(
        HttpClient client, string service, HttpRequestMessage request, CancellationToken cancellation)
    {
        HttpResponseMessage response;
        try
        {
            response = await client.SendAsync(request, cancellation);
        }
        catch (OperationCanceledException error) when (!cancellation.IsCancellationRequested)
        {
            throw new ServiceCallException(service, 504, error);
        }
        catch (HttpRequestException error)
        {
            throw new ServiceCallException(service, 503, error);
        }

        if (response.IsSuccessStatusCode)
        {
            return response;
        }

        using (response)
        {
            var status = response.StatusCode switch
            {
                HttpStatusCode.NotFound => 404,
                HttpStatusCode.ServiceUnavailable => 503,
                HttpStatusCode.GatewayTimeout => 504,
                _ => 502
            };
            throw new ServiceCallException(service, status);
        }
    }
}
