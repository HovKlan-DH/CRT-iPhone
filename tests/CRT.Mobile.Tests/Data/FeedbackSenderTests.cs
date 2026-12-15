using System.Net;
using CRT.Mobile.Data;
using CRT.Mobile.Tests.Shared;

namespace CRT.Mobile.Tests.Data;

// The form the desktop CRT's Feedback tab posts (its CRT.Data/FeedbackContract), which the
// server mails to the project owner: the same address, field names and "Success" answer.
public sealed class FeedbackSenderTests
{
    private readonly FeedbackServer server = new();

    [Fact]
    public async Task Feedback_goes_as_the_desktops_form_and_Success_means_sent()
    {
        string? problem = await this.server.Sender("iPhone version 1.0.0-alpha.1").SendAsync("  me@example.com ", " It works.\n", TestContext.Current.CancellationToken);

        Assert.Null(problem);
        (HttpMethod method, Uri address, string? type, Dictionary<string, string> fields) = Assert.Single(this.server.Posts);
        Assert.Equal(HttpMethod.Post, method);
        Assert.Equal(FeedbackServer.Address, address);
        Assert.Equal("multipart/form-data", type);
        Assert.Equal(
            new Dictionary<string, string> { ["email"] = "me@example.com", ["feedback"] = "It works.", ["version"] = "iPhone version 1.0.0-alpha.1" },
            fields);
    }

    [Fact]
    public void The_live_address_is_the_desktops()
    {
        Assert.Equal("https://classic-repair-toolbox.dk/api/feedback", FeedbackSender.LiveAddress.AbsoluteUri);
    }

    // As the desktop reads it: a 2xx AND an answer starting "Success" - the old feedback address
    // could answer 200 with a warning.
    [Theory]
    [InlineData(HttpStatusCode.OK, "Warning: no mail server", "Not sent - the server answered: Warning: no mail server")]
    [InlineData(HttpStatusCode.BadRequest, "There is nothing to send.", "Not sent - the server answered: There is nothing to send.")]
    [InlineData(HttpStatusCode.TooManyRequests, "", "Not sent - the server answered 429. Try again later.")]
    public async Task Anything_else_is_not_sent_and_says_what_the_server_answered(HttpStatusCode status, string answer, string expected)
    {
        this.server.Status = status;
        this.server.Answer = answer;

        Assert.Equal(expected, await this.server.Sender().SendAsync(string.Empty, "Hello", TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_long_answer_is_cut_short()
    {
        this.server.Status = HttpStatusCode.BadGateway;
        this.server.Answer = new string('x', 1000);

        string? problem = await this.server.Sender().SendAsync(string.Empty, "Hello", TestContext.Current.CancellationToken);

        Assert.EndsWith(new string('x', 200) + "...", problem);
        Assert.True(problem!.Length < 260);
    }

    [Fact]
    public async Task An_answer_of_200_characters_is_shown_whole()
    {
        this.server.Status = HttpStatusCode.BadGateway;
        this.server.Answer = new string('x', 200);

        string? problem = await this.server.Sender().SendAsync(string.Empty, "Hello", TestContext.Current.CancellationToken);

        Assert.EndsWith(": " + new string('x', 200), problem);
    }

    // The server makes the mail's subject "Feedback from CRT <version>" (CRT.Server's
    // EmailTemplates.Feedback), which the owner wants as "Feedback from CRT iPhone version 0.1.0" -
    // and it keeps 40 characters of the version.
    [Fact]
    public void The_version_makes_the_subject_say_it_came_from_the_iPhone_app()
    {
        string line = FeedbackSender.VersionLine("iPhone", "1.0.0-alpha.1");

        Assert.Equal("Feedback from CRT iPhone version 1.0.0-alpha.1", "Feedback from CRT " + line);
        Assert.True(line.Length <= 40);

        // These tests run on a desktop: the preview's line.
        Assert.Equal("phone preview version 1.0", FeedbackSender.VersionLine("1.0"));
    }
}
