namespace Radadesk.Api.Services;

public enum ResultStatus { Ok, NotFound, Forbidden, Conflict }

public record UsuarioActual(int Id, bool EsAgente);

public class ServiceResult<T>
{
    public ResultStatus Status { get; private init; }
    public T? Data { get; private init; }
    public string? Mensaje { get; private init; }

    public static ServiceResult<T> Ok(T data) =>
        new() { Status = ResultStatus.Ok, Data = data };

    public static ServiceResult<T> NotFound(string mensaje) =>
        new() { Status = ResultStatus.NotFound, Mensaje = mensaje };

    public static ServiceResult<T> Forbidden(string mensaje) =>
        new() { Status = ResultStatus.Forbidden, Mensaje = mensaje };

    public static ServiceResult<T> Conflict(string mensaje) =>
        new() { Status = ResultStatus.Conflict, Mensaje = mensaje };
}