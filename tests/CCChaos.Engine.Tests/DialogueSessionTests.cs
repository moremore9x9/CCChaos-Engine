using CCChaos.Engine.UI;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class DialogueSessionTests
{
    [Fact]
    public void OpensOnTheFirstPageAndClosesAfterTheLastConfirmation()
    {
        var session = new DialogueSession();
        Assert.False(session.IsOpen);
        Assert.Null(session.CurrentText);
        Assert.Equal(-1, session.PageIndex);
        session.Open(new[] { "Olá, café!", "Até já!" });
        Assert.Equal(2, session.PageCount);
        Assert.Equal(0, session.PageIndex);
        Assert.Equal("Olá, café!", session.CurrentText);
        Assert.True(session.Advance());
        Assert.Equal("Até já!", session.CurrentText);
        Assert.Equal(1, session.PageIndex);
        Assert.False(session.Advance());
        Assert.False(session.IsOpen);
        Assert.Equal(0, session.PageCount);
        Assert.Null(session.CurrentText);
        session.Close();
        session.Open(new[] { "Outra conversa" });
        Assert.Equal(0, session.PageIndex);
    }

    [Fact]
    public void CopiesPagesAndRejectsReplacingAnOpenSession()
    {
        var session = new DialogueSession();
        string[] pages = ["Primeira", "Segunda"];
        session.Open(pages);
        pages[0] = "Modificada";
        Assert.Equal("Primeira", session.CurrentText);
        Assert.Throws<InvalidOperationException>(() => session.Open(new[] { "Outra" }));
        Assert.Equal(2, session.PageCount);
        Assert.Equal("Primeira", session.CurrentText);
    }

    [Fact]
    public void InvalidPagesNeverOpenAPartialSession()
    {
        var session = new DialogueSession();
        Assert.Throws<ArgumentException>(() => session.Open(Array.Empty<string>()));
        Assert.ThrowsAny<ArgumentException>(() => session.Open(new[] { "Válida", " " }));
        Assert.False(session.IsOpen);
        Assert.Equal(-1, session.PageIndex);
        Assert.Throws<InvalidOperationException>(() => session.Advance());
    }
}
