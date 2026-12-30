namespace Ztrata.Mail.Tests.Views;

public sealed class MailHtmlTests
{
    private static readonly Uri BaseUrl = new("https://example.com/shop");

    [Theory]
    [InlineData("p { color: red } .a { color: blue }", "<p class=\"a\">", "color: red; color: blue")]
    [InlineData(".a { color: blue } p { color: red }", "<p class=\"a\">", "color: red; color: blue")]
    [InlineData("p { color: red } p { color: blue }", "<p>", "color: red; color: blue")]
    [InlineData("p { color: red } p { color: blue } p { color: red }", "<p>", "color: blue; color: red")]
    [InlineData("p { display: block } .a { display: grid }", "<p class=\"a\">", "display: block; display: grid")]
    [InlineData("p { color: red }", "<p style=\"color: blue\">", "color: red; color: blue")]
    [InlineData("p { color: red !important }", "<p style=\"color: blue\">", "color: blue; color: red")]
    [InlineData("p { color: red !important }", "<p style=\"color: blue !important\">", "color: red; color: blue !important")]
    [InlineData("p { margin-top: 1px } .a { margin: 0 }", "<p class=\"a\">", "margin-top: 1px; margin: 0")]
    [InlineData("p { background: red; background: linear-gradient(red, blue) }", "<p>", "background: red; background: linear-gradient(red, blue)")]
    [InlineData("p { mso-line-height-rule: exactly; COLOR: Red }", "<p>", "mso-line-height-rule: exactly; color: Red")]
    [InlineData("/* ; } */ p { content: '}/*;'; color: red }", "<p>", "content: '}/*;'; color: red")]
    [InlineData("p:first-child, b { color: red }", "<p>", "color: red")]
    [InlineData("div > p[title=':hover'] { color: red }", "<p title=\":hover\">", "color: red")]
    public void Css_Is_Moved_Inline_In_The_Order_That_It_Applies(string css, string tag, string expected)
    {
        var html = Finish($"<style>{css}</style><div>{tag}x</p></div>");
        Assert.Contains($"style=\"{expected}\">x</p>", html);
        Assert.DoesNotContain("<style>", html);
    }

    [Theory]
    [InlineData("@media (max-width: 1px) { p { color: red } }")]
    [InlineData("@import \"https://example.com/a.css\";")]
    [InlineData("@font-face { font-family: A; src: url(https://example.com/a.woff) }")]
    [InlineData("p:hover { color: red }")]
    [InlineData("p::before { color: red }")]
    [InlineData("p:not(:focus) { color: red }")]
    [InlineData("p$ { color: red }")]
    public void Css_That_Cannot_Be_Inline_Is_Kept(string css)
    {
        var html = Finish($"<style>{css}</style><p>x</p>");
        Assert.Contains($"<style>{css}</style>", html);
        Assert.Contains("<p>x</p>", html);
    }

    [Fact]
    public void Only_The_Selectors_That_Cannot_Be_Inline_Are_Kept()
    {
        var html = Finish("<style>a, a:hover { color: red }</style><style media=\"print\">a { color: blue }</style><a>x</a>");
        Assert.Contains("<style>a:hover { color: red }</style>", html);
        Assert.Contains("<style media=\"print\">a { color: blue }</style>", html);
        Assert.Contains("<a style=\"color: red\">x</a>", html);
    }

    [Theory]
    [InlineData("@media print { p { color: blue !important } }")]
    [InlineData("p:hover { color: blue ! IMPORTANT }")]
    [InlineData("@import \"https://example.com/a.css\";")]
    public void Important_Css_Is_Also_Kept_In_Its_Place_Next_To_Other_Important_Css(string other)
    {
        var html = Finish($"<style>{other} p, b {{ color: red !important; margin: 0 }}</style><p>x</p>");
        Assert.Contains($"<style>{other}\np {{ color: red !important }}</style>", html);
        Assert.Contains("<p style=\"margin: 0; color: red\">x</p>", html);
    }

    [Fact]
    public void Important_Css_Is_Also_Kept_Next_To_A_Stylesheet_For_Some_Screens()
    {
        var html = Finish("<style>p { color: red !important }</style><style media=\"print\">p { color: blue !important }</style><p>x</p>");
        Assert.Contains("<style>p { color: red !important }</style>", html);
    }

    [Fact]
    public void Important_Css_Is_Only_Inline_When_No_Other_Css_Is_Important()
    {
        var html = Finish("<style>p { color: red !important } @media print { p { color: blue } }</style><p>x</p>");
        Assert.Contains("<style>@media print { p { color: blue } }</style>", html);
        Assert.Contains("<p style=\"color: red\">x</p>", html);
    }

    [Theory]
    [InlineData("content: 'url(example)'")]
    [InlineData("content: 'it\\'s url(example)'")]
    [InlineData("color: red /* url(example) */")]
    [InlineData("background: my-url(example)")]
    [InlineData("background: url(var(--image))")]
    [InlineData("background: url()")]
    [InlineData("background: url('example")]
    [InlineData("background: url(")]
    [InlineData("background: url(https://example.com/a\\(2\\).png)")]
    public void Css_Without_Relative_Links_Needs_No_Base_Url(string css) =>
        Assert.Contains($"style=\"{css}\"", MailHtml.Finish($"<p style=\"{css}\">x</p>", "TestMail", baseUrl: null).Html);

    [Theory]
    [InlineData("url('/logo(2).png')", "url('https://example.com/shop/logo(2).png')")]
    [InlineData("url( '/it\\'s.png' )", "url( 'https://example.com/shop/it\\'s.png' )")]
    [InlineData("url(/logo\\(2\\).png)", "url(https://example.com/shop/logo\\(2\\).png)")]
    [InlineData("url(/\\61 b.png)", "url(https://example.com/shop/ab.png)")]
    [InlineData("URL(/a.png), url(\"/b.png\")", "URL(https://example.com/shop/a.png), url(\"https://example.com/shop/b.png\")")]
    [InlineData("url(//example.com/\\3c/style>)", "url(https://example.com/\\3c /style>)")]
    public void Links_In_Css_Become_Absolute(string css, string expected) =>
        Assert.Contains($"{{ background: {expected} }}", Finish($"<style>p:hover {{ background: {css} }}</style><p>x</p>"));

    [Theory]
    [InlineData("<a href=\"/a?b=1#c\">", "href=\"https://example.com/shop/a?b=1#c\"")]
    [InlineData("<a href=\"a\">", "href=\"https://example.com/shop/a\"")]
    [InlineData("<a href=\"//cdn.example.com/a\">", "href=\"https://cdn.example.com/a\"")]
    [InlineData("<a href=\"/https://evil.example\">", "href=\"https://example.com/shop/https://evil.example\"")]
    [InlineData("<a href=\"http://other.example/a\">", "href=\"http://other.example/a\"")]
    [InlineData("<a href=\"mailto:a@example.com\">", "href=\"mailto:a@example.com\"")]
    [InlineData("<a href=\"#top\">", "href=\"#top\"")]
    [InlineData("<img src=\"cid:logo\">", "src=\"cid:logo\"")]
    [InlineData("<img srcset=\"/a.png 1x,/b.png 2x\">", "srcset=\"https://example.com/shop/a.png 1x, https://example.com/shop/b.png 2x\"")]
    [InlineData("<p style=\"background: url('/a.png')\">", "url('https://example.com/shop/a.png')")]
    [InlineData("<style>p:hover { background: url(/a.png) }</style>", "url(https://example.com/shop/a.png)")]
    public void Paths_Become_Absolute_Links(string html, string expected) => Assert.Contains(expected, Finish(html));

    [Theory]
    [InlineData("<h1>Hi</h1>\n<p>One   two\nthree<br>four</p><div>five</div><div>six</div>", "Hi\n\nOne two\nthree\nfour\n\nfive\nsix")]
    [InlineData("<p>a <b>b</b>, <i>c</i>.</p>", "a b, c.")]
    [InlineData("<ul><li><p>a</p></li><li>b<ol start=\"3\"><li>c</li><li>d<br>e</li></ol></li></ul><p>f</p>", "- a\n\n- b\n  3. c\n  4. d\n     e\n\nf")]
    [InlineData("<a href=\"/a\">Open</a> <a href=\"https://b.example\">https://b.example</a>", "Open (https://example.com/shop/a) https://b.example")]
    [InlineData("<a href=\"/reset\">https://example.com/shop/Reset</a>", "https://example.com/shop/Reset (https://example.com/shop/reset)")]
    [InlineData("<a href=\"/reset\">HTTPS://Example.com/shop/reset</a>", "HTTPS://Example.com/shop/reset")]
    [InlineData("<a href=\"mailto:a@example.com\">A@example.com</a>", "A@example.com")]
    [InlineData("<a href=\"mailto:a@example.com\">a@example.com</a> <a href=\"#x\">Top</a>", "a@example.com Top")]
    [InlineData("<a href=\"/\"><img src=\"/a.png\" alt=\"Shop\"></a>", "Shop (https://example.com/shop/)")]
    [InlineData("<table><tr><th>Item</th><td>1&nbsp;kg</td></tr><tr><th>Tax</th><td>2</td></tr></table>", "Item 1 kg\nTax 2")]
    [InlineData("<pre>a\n\n  b</pre>c<hr>d", "a\n\n  b\n\nc\n\n---\n\nd")]
    [InlineData("<style>.p { display: none }</style><span class=\"p\">Preview</span><p hidden>x</p><p>a</p>", "a")]
    public void Plain_Text_Is_Made_From_The_Html(string html, string expected) =>
        Assert.Equal(expected.Replace("two\nthree", "two three"), MailHtml.Finish(html, "TestMail", BaseUrl).Text);

    private static string Finish(string html) => MailHtml.Finish(html, "TestMail", BaseUrl).Html;
}
