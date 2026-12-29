namespace Ztrata.Mail;

/// <summary>How to reach a mail server.</summary>
public sealed class SmtpOptions
{
    /// <summary>The name of the server, such as <c>smtp.example.com</c>.</summary>
    public string? Host { get; set; }

    public int Port { get; set; } = 587;

    /// <summary>How the connection is encrypted. By default it always is, and it fails if the server doesn't support that.</summary>
    public SmtpSecurity Security { get; set; }

    /// <summary>Leave this and <see cref="Password"/> out if the server doesn't need them.</summary>
    public string? Username { get; set; }

    /// <summary>Keep this out of the code, such as in the <c>Mail__Smtp__Password</c> environment variable.</summary>
    public string? Password { get; set; }

    /// <summary>How long it may take to send an email, from connecting until the server has accepted it.</summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(30);
}

/// <summary>How the connection to a mail server is encrypted.</summary>
public enum SmtpSecurity
{
    /// <summary>Uses <see cref="Tls"/> on port 465, and <see cref="StartTls"/> on any other.</summary>
    Auto,

    /// <summary>Encrypts the connection from the start.</summary>
    Tls,

    /// <summary>Starts without encryption, and turns it on before anything private is sent.</summary>
    StartTls,

    /// <summary>Sends everything unencrypted, including the password. Only for a server on the same machine or a private network.</summary>
    None,
}
