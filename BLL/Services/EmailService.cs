namespace LearnAndLeadBackend.BLL.Services
{
    public interface IEmailService
    {
        public Task SendAsync(string to,string subject, string body);
    }
    public class EmailService: IEmailService
    {
        public async Task SendAsync(string to , string subject , string body)
        {

        }
    }
}
