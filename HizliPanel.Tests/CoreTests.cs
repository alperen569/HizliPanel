using HizliPanel.Search.Providers;
using HizliPanel.Search.Ranking;
using HizliPanel.Services;
using HizliPanel.Utilities;
using Xunit;

namespace HizliPanel.Tests;

public class CalculatorTests
{
    [Theory]
    [InlineData("125*8", 1000)]
    [InlineData("500/4", 125)]
    [InlineData("25+75", 100)]
    [InlineData("(20+30)*5", 250)]
    [InlineData("2^10", 1024)]
    [InlineData("-2^2", -4)]
    [InlineData("2^3^2", 512)]
    [InlineData("1,5*2", 3)]
    public void Evaluates(string expr, double expected)
    {
        Assert.True(Calculator.TryEval(expr, out var v));
        Assert.Equal(expected, v, 9);
    }

    [Theory]
    [InlineData("10/0")]
    [InlineData("2+")]
    [InlineData("(1+2")]
    [InlineData("abc")]
    public void RejectsInvalid(string expr) => Assert.False(Calculator.TryEval(expr, out _));

    [Theory]
    [InlineData("125*8", true)]
    [InlineData("chrome", false)]
    [InlineData("5", false)]
    [InlineData("proje.zip", false)]
    public void LooksLikeMath(string s, bool expected) => Assert.Equal(expected, Calculator.LooksLikeMath(s));
}

public class RankerTests
{
    [Fact]
    public void OrdersMatchQuality()
    {
        double exact = Ranker.Match("Chrome", "chrome");
        double prefix = Ranker.Match("Chrome Remote", "chrome");
        double word = Ranker.Match("Google Chrome", "chrome");
        double part = Ranker.Match("Xchromex", "chrome");
        Assert.True(exact > prefix && prefix > word && word > part && part > 0);
    }

    [Fact] public void NoMatchIsZero() => Assert.Equal(0, Ranker.Match("Discord", "chrome"));
    [Fact] public void TurkishFolding() => Assert.True(Ranker.Match("İndirilenler", "indirilenler") == 100);
}

public class TextUtilTests
{
    [Theory]
    [InlineData("İndirilenler", "indirilenler")]
    [InlineData("MASAÜSTÜ", "masaustu")]
    [InlineData("Çalışma Şeması", "calisma semasi")]
    public void Norm(string input, string expected) => Assert.Equal(expected, TextUtil.Norm(input));

    [Fact] public void EscapeLike() => Assert.Equal(@"100\%\_a\\b", TextUtil.EscapeLike(@"100%_a\b"));
}

public class WebSearchTests
{
    [Fact]
    public void GoogleUrlIsEncoded() =>
        Assert.Equal("https://www.google.com/search?q=hava%20durumu%20%26%20x", WebSearchProvider.BuildUrl("hava durumu & x", "google", ""));

    [Fact] public void Ddg() => Assert.StartsWith("https://duckduckgo.com/?q=", WebSearchProvider.BuildUrl("a", "ddg", ""));
    [Fact] public void CustomTemplate() => Assert.Equal("https://x.test/s?q=a%2Fb", WebSearchProvider.BuildUrl("a/b", "custom", "https://x.test/s?q={0}"));
    [Fact] public void CustomWithoutPlaceholderFallsBackToGoogle() => Assert.StartsWith("https://www.google.com", WebSearchProvider.BuildUrl("a", "custom", "https://x.test"));

    [Theory]
    [InlineData("github.com", true)]
    [InlineData("https://example.org/a?b=1", true)]
    [InlineData("hava durumu", false)]
    [InlineData("youtube", false)]
    public void UrlDetection(string q, bool expected) => Assert.Equal(expected, WebSearchProvider.LooksLikeUrl(q));
}

public class IndexerTests
{
    [Fact]
    public void ExcludedFolderMatching()
    {
        var excl = new[] { @"C:\Proje\bin" };
        Assert.True(FileIndexer.IsExcluded(@"C:\Proje\bin", excl));
        Assert.True(FileIndexer.IsExcluded(@"c:\proje\BIN\x.dll", excl));
        Assert.False(FileIndexer.IsExcluded(@"C:\Proje\binary", excl));
    }
}
