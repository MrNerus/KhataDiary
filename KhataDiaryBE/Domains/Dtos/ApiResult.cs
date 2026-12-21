namespace KhataDiary.Domains.Dtos;


public record ApiResult<T>(bool Success, T? Data, string? Error)
{
    public static ApiResult<T> Ok(T data) => new(true, data, null);
    public static ApiResult<T> Fail(string err) => new(false, default, err);
}
