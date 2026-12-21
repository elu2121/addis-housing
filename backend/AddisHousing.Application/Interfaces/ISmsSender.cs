namespace AddisHousing.Application.Interfaces;

public interface ISmsSender
{
    Task<bool> SendSmsAsync(string toPhone, string message, CancellationToken cancellationToken = default);
}
