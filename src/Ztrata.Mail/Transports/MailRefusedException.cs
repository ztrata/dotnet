namespace Ztrata.Mail;

/// <summary>The mail server refused an email. The message leaves out what the server said, as that often includes addresses.</summary>
public sealed class MailRefusedException : Exception
{
    public MailRefusedException(int statusCode, string response)
        : base($"The mail server refused the email with status {statusCode}. What it said is in {nameof(Response)}, which can include addresses.")
    {
        StatusCode = statusCode;
        Response = response;
    }

    /// <summary>The server's SMTP status, such as 550.</summary>
    public int StatusCode { get; }

    /// <summary>What the server said. This can include addresses, so take care where you log it.</summary>
    public string Response { get; }

    /// <summary>Whether sending the same email again would fail too, such as when an address doesn't exist.</summary>
    public bool IsPermanent => StatusCode >= 500;
}
