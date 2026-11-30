using ECommerce.Application.Emails;

namespace ECommerce.Tests.Emails;

public class EmailTemplatesTests
{
    [Fact]
    public void ConfirmEmail_Template_EncodesUserInput()
    {
        var (_, html) = EmailTemplates.ConfirmEmail(
            "<script>alert(1)</script>", "https://x.test/a?b=1&c=2");

        Assert.DoesNotContain("<script>", html);
        Assert.Contains("&lt;script&gt;", html);
        Assert.Contains("&amp;c=2", html);
    }
}