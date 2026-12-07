using GitUI.CommandsDialogs;

namespace GitUI.AvaloniaTests;

public sealed class CommitSignatureWorkflowTests
{
    [Theory]
    [InlineData("N", "Commit is not signed")]
    [InlineData("G", "Good signature")]
    [InlineData("U", "Good signature with unknown trust")]
    [InlineData("B", "Bad signature")]
    [InlineData("E", "Signature could not be verified")]
    [InlineData("X", "Signature has expired")]
    [InlineData("Y", "Signing key has expired")]
    [InlineData("R", "Signing key has been revoked")]
    public void Parse_should_distinguish_git_signature_statuses(string code, string expected)
    {
        CommitSignatureInfo result = CommitSignatureWorkflow.Parse($"{code}\r\nverification detail\r\n");
        result.Status.Should().Be(expected);
        result.Details.Should().Be("verification detail");
    }

    [Theory]
    [InlineData("")]
    [InlineData("Q\n")]
    [InlineData("Good signature\n")]
    public void Parse_should_reject_missing_or_unknown_status(string output)
    {
        Action parse = () => CommitSignatureWorkflow.Parse(output);
        parse.Should().Throw<InvalidDataException>();
    }
}
