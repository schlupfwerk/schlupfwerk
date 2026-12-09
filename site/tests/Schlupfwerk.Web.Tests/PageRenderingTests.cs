using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Schlupfwerk.Web.Localization;
using Schlupfwerk.Web.Pages;

namespace Schlupfwerk.Web.Tests;

public sealed class PageRenderingTests : BunitContext
{
    public PageRenderingTests()
    {
        Services.AddSingleton<Texts>();
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    public static TheoryData<Type, Lang> Pages()
    {
        var data = new TheoryData<Type, Lang>();
        foreach (var page in new[] { typeof(Home), typeof(About), typeof(Games), typeof(Cafe), typeof(Privacy), typeof(NotFound) })
        {
            data.Add(page, Lang.Pt);
            data.Add(page, Lang.En);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Pages))]
    public void Page_RendersOneH1_AndNoMissingText(Type page, Lang lang)
    {
        var cut = Render(builder =>
        {
            builder.OpenComponent<CascadingValue<Lang>>(0);
            builder.AddComponentParameter(1, "Value", lang);
            builder.AddComponentParameter(2, "ChildContent", (RenderFragment)(b =>
            {
                b.OpenComponent(0, page);
                b.CloseComponent();
            }));
            builder.CloseComponent();
        });

        Assert.DoesNotContain("[[", cut.Markup, StringComparison.Ordinal);
        Assert.Single(cut.FindAll("h1"));
    }

    [Theory]
    [InlineData(Lang.Pt, "/pt/sobre")]
    [InlineData(Lang.En, "/en/about")]
    public void Home_LinksToTheAboutPageInItsLanguage(Lang lang, string aboutPath)
    {
        var cut = Render<Home>(p => p.AddCascadingValue(lang));

        Assert.Contains(cut.FindAll("a"), a => a.GetAttribute("href") == aboutPath);
    }

    [Theory]
    [InlineData(Lang.Pt)]
    [InlineData(Lang.En)]
    public void About_ExplainsTheLicenseOfCodeArtAndBrand(Lang lang)
    {
        var cut = Render<About>(p => p.AddCascadingValue(lang));

        // Code is GPL, art is CC BY-NC-SA, names and logos are neither: each links its file.
        var links = cut.FindAll("#licenses ~ ul a").Select(a => a.GetAttribute("href")).ToList();
        Assert.Equal(
            ["LICENSE", "ASSETS_LICENSE.md", "TRADEMARKS.md"],
            links.Select(href => href!.Split('/')[^1]));
        Assert.All(links, href => Assert.StartsWith("https://github.com/schlupfwerk/schlupfwerk_swanrace/blob/main/", href, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(Lang.Pt, "/pt/jogos/swan-race", "/pt/cafe")]
    [InlineData(Lang.En, "/en/games/swan-race", "/en/cafe")]
    public void Home_HasTheGameUpFront_FourDifferences_TheNest_AndTheTrustStrip(Lang lang, string games, string cafe)
    {
        var cut = Render<Home>(p => p.AddCascadingValue(lang));

        var hero = cut.Find(".hero");
        Assert.False(string.IsNullOrWhiteSpace(hero.QuerySelector("img.hero-shot")?.GetAttribute("alt")));
        var actions = hero.QuerySelectorAll(".actions a").Select(a => a.GetAttribute("href")).ToList();
        Assert.Equal([$"{games}#download", cafe], actions);

        Assert.Equal(4, cut.FindAll("#highlights ~ .cards > li").Count);
        Assert.Equal(3, cut.FindAll(".nest li").Count);
        Assert.False(string.IsNullOrWhiteSpace(cut.Find(".nest img").GetAttribute("alt")));
        Assert.Equal(5, cut.FindAll(".trust li").Count);
    }

    [Theory]
    [InlineData(Lang.Pt)]
    [InlineData(Lang.En)]
    public void SwanRace_ShowsScreenshotsWithAltText_TheStores_AndTheGameRepo(Lang lang)
    {
        var cut = Render<SwanRace>(p => p.AddCascadingValue(lang));

        var shots = cut.FindAll(".shot img");
        Assert.Equal(3, shots.Count);
        Assert.All(shots, img => Assert.False(string.IsNullOrWhiteSpace(img.GetAttribute("alt"))));
        // Mobile first, right under the Google Play news; desktop below.
        Assert.Equal(["mobile", "desktop"], cut.FindAll(".platforms > .platform").Select(s => s.Id));
        Assert.Equal(["App Store"], cut.FindAll("#mobile .store-name").Select(s => s.TextContent));
        Assert.Equal("https://play.google.com/store/apps/details?id=com.schlupfwerk.swanrace", cut.Find("#mobile #google-play").GetAttribute("href"));
        var badge = cut.Find("#google-play img").GetAttribute("src");
        Assert.Equal(lang == Lang.Pt ? "img/stores/google-play-pt.png" : "img/stores/google-play-en.png", badge);
        Assert.True(File.Exists(Path.Combine(SiteFiles.WebRoot, badge!)), badge);
        Assert.Contains(cut.FindAll("a"), a => a.GetAttribute("href") == "https://github.com/schlupfwerk/schlupfwerk_swanrace");
    }

    [Theory]
    [InlineData(Lang.Pt, "/pt/jogos/swan-race", "/pt/jogos/vesperwing")]
    [InlineData(Lang.En, "/en/games/swan-race", "/en/games/vesperwing")]
    public void Games_PreviewsBothGames_EachWithLearnMore(Lang lang, string swan, string vesper)
    {
        var cut = Render<Games>(p => p.AddCascadingValue(lang));

        var previews = cut.FindAll(".game-preview");
        Assert.Equal(["swanrace", "vesperwing"], previews.Select(p => p.Id));
        Assert.Equal([swan, vesper], previews.Select(p => p.QuerySelector("a.button")!.GetAttribute("href")));
        Assert.All(previews, p =>
        {
            var src = p.QuerySelector("img")!.GetAttribute("src")!;
            Assert.True(File.Exists(Path.Combine(SiteFiles.WebRoot, src)), src);
            Assert.False(string.IsNullOrWhiteSpace(p.QuerySelector("img")!.GetAttribute("alt")));
        });
    }

    [Theory]
    [InlineData(Lang.Pt)]
    [InlineData(Lang.En)]
    public void Vesperwing_IsInAlpha_WithTheTitleScreen_AndNoStoreYet(Lang lang)
    {
        var cut = Render<Vesperwing>(p => p.AddCascadingValue(lang));

        var shot = cut.Find(".shot img");
        Assert.Equal("img/vesperwing/vesperwing-title.webp", shot.GetAttribute("src"));
        Assert.True(File.Exists(Path.Combine(SiteFiles.WebRoot, "img/vesperwing/vesperwing-title.webp")));
        Assert.Contains("alpha", cut.Find(".status").TextContent, StringComparison.Ordinal);
        // Steam, Android and iOS: dashed placeholders, none of them a link yet.
        Assert.Equal(["Steam", "Android", "iOS"], cut.FindAll("#download ~ .platform .store-name").Select(s => s.TextContent));
        Assert.Empty(cut.FindAll("#download ~ .platform a"));
    }

    [Theory]
    [InlineData(Lang.Pt)]
    [InlineData(Lang.En)]
    public void SwanRace_DownloadSection_LinksTheLatestRelease(Lang lang)
    {
        var cut = Render<SwanRace>(p => p.AddCascadingValue(lang));

        Assert.NotNull(cut.Find("#download"));
        Assert.Contains("1.2.1", cut.Find("#desktop h4").TextContent, StringComparison.Ordinal);
        Assert.Equal(
            ["https://github.com/schlupfwerk/schlupfwerk_swanrace/releases/download/v1.2.1/SwanRace-1.2.1-windows.zip",
             "https://github.com/schlupfwerk/schlupfwerk_swanrace/releases/download/v1.2.1/SwanRace-1.2.1-linux-x64.tar.gz"],
            cut.FindAll("#desktop a.platform-button").Select(a => a.GetAttribute("href")));
        Assert.Equal("https://github.com/schlupfwerk/schlupfwerk_swanrace/blob/main/CHANGELOG.md", cut.Find("#changelog").GetAttribute("href"));
        // Swan Race is the official name now: no "working title" tag.
        Assert.Empty(cut.FindAll(".tag"));
    }

    [Theory]
    [InlineData(Lang.Pt, "pix")]
    [InlineData(Lang.En, "kofi")]
    public void Cafe_ShowsTheVisitorsUsualOptionFirst(Lang lang, string first)
    {
        var cut = Render<Cafe>(p => p.AddCascadingValue(lang));

        Assert.Equal(first, cut.FindAll(".donate-card h2")[0].Id);
    }

    [Theory]
    [InlineData(Lang.Pt)]
    [InlineData(Lang.En)]
    public void Cafe_KofiButton_IsCentered(Lang lang)
    {
        var cut = Render<Cafe>(p => p.AddCascadingValue(lang));

        // Centered like the Pix QR code in the other card, through the shared .center utility.
        var button = cut.Find("#kofi ~ p.center > a.button");
        Assert.Equal("https://ko-fi.com/schlupfwerk", button.GetAttribute("href"));

        // bUnit doesn't apply CSS, so check that the utility still centers.
        var css = File.ReadAllText(Path.Combine(SiteFiles.WebRoot, "css", "app.css"));
        Assert.Matches(@"\.center\s*\{\s*text-align:\s*center;\s*\}", css);
    }

    [Fact]
    public void Cafe_ShowsThePixQrCode_WithTheBeneficiary()
    {
        var cut = Render<Cafe>(p => p.AddCascadingValue(Lang.Pt));

        Assert.Equal("img/pix-qr.png", cut.Find(".pix img").GetAttribute("src"));
        Assert.Contains("MANUEL ANDREZ BRAVO CANDIA CONSULTORIA EM TI LTDA", cut.Find(".pix figcaption").TextContent, StringComparison.Ordinal);
    }
}
