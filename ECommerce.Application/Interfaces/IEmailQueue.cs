using ECommerce.Application.Common.Models;

public interface IEmailQueue
{
    bool Enqueue(EmailMessage message);
}
