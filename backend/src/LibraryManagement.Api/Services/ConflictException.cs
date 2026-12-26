namespace LibraryManagement.Api.Services;

/// <summary>Dữ liệu gửi lên trùng với dữ liệu đã có (tên thể loại). API trả về 409 Conflict.</summary>
public sealed class ConflictException : Exception
{
    public ConflictException()
    {
    }

    public ConflictException(string message)
        : base(message)
    {
    }

    public ConflictException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
