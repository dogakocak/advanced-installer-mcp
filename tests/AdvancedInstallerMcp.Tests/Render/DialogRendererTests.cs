using System.Drawing;
using System.Drawing.Imaging;
using AdvancedInstallerMcp.Dialogs;
using AdvancedInstallerMcp.Render;
using AdvancedInstallerMcp.Tests.Fixtures;

namespace AdvancedInstallerMcp.Tests.Render;

// ADR 0006: no stored reference images (themes and ClearType differ per machine); these check what is drawn where.
public sealed class DialogRendererTests
{
    private static readonly Color Background = ColorTranslator.FromWin32(GetSysColor(15));

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern int GetSysColor(int index);

    private static (RenderedDialog Result, Bitmap Image) Render(
        TestPackage fixture, string dialog, int dpi = 96, Dictionary<string, string?>? properties = null)
    {
        using var database = fixture.Build();
        var package = DialogPackage.Load(database);
        var result = DialogRenderer.Render(package, package.FindDialog(dialog)!, dpi, properties ?? []);
        return (result, new Bitmap(new MemoryStream(result.Png)));
    }

    private static Rectangle Pixels(int x, int y, int width, int height, int dpi = 96)
    {
        var left = InstallerUnits.ToPixels(x, dpi);
        var top = InstallerUnits.ToPixels(y, dpi);
        return Rectangle.FromLTRB(left, top, InstallerUnits.ToPixels(x + width, dpi), InstallerUnits.ToPixels(y + height, dpi));
    }

    // Rows of the area that have at least one pixel other than the dialog background.
    private static List<int> InkRows(Bitmap image, Rectangle area) =>
        Enumerable.Range(area.Top, area.Height)
            .Where(y => Enumerable.Range(area.Left, area.Width).Any(x => image.GetPixel(x, y).ToArgb() != Background.ToArgb()))
            .ToList();

    [Theory]
    [InlineData(96)]
    [InlineData(144)]
    public void Image_is_the_dialog_client_area_in_pixels(int dpi)
    {
        using var fixture = ConnectionDialogs.Create();

        var (result, image) = Render(fixture, ConnectionDialogs.Fixed, dpi);

        image.Width.ShouldBe(InstallerUnits.ToPixels(370, dpi));
        image.Height.ShouldBe(InstallerUnits.ToPixels(270, dpi));
        result.Report.Width.ShouldBe(image.Width);
        result.Report.Dpi.ShouldBe(dpi);
    }

    // The broken hint is 18 units (24 px) high and needs two 13 px lines: msiexec shows the first line only, and
    // lint_dialog reports it as cut off. The picture must agree.
    [Fact]
    public void A_cut_off_label_shows_whole_lines_only()
    {
        using var fixture = ConnectionDialogs.Create();
        var font = FontResolver.Resolve(null, new Dictionary<string, TextStyle> { ["DlgFont8"] = new("DlgFont8", "Tahoma", 8, null, 0) }, "DlgFont8");
        var lineHeight = TextMeasurer.Measure("x", font, 96, 1000, MeasureOptions.None).LineHeight;

        var (_, image) = Render(fixture, ConnectionDialogs.Broken);
        var hint = Pixels(20, 60, 230, 18);

        var rows = InkRows(image, hint);
        rows.ShouldNotBeEmpty();
        rows.Max().ShouldBeLessThan(hint.Top + lineHeight);
    }

    [Fact]
    public void A_label_that_fits_shows_both_lines()
    {
        using var fixture = ConnectionDialogs.Create();

        var (_, image) = Render(fixture, ConnectionDialogs.Fixed);
        var hint = Pixels(20, 60, 230, 20);

        InkRows(image, hint).Max().ShouldBeGreaterThan(hint.Top + 14);
    }

    [Fact]
    public void A_control_hidden_by_its_condition_is_not_drawn()
    {
        using var fixture = ConnectionDialogs.Create()
            .WithControlCondition(ConnectionDialogs.Fixed, "Hint", "Hide", "NOT DB_SERVER");

        var (hidden, hiddenImage) = Render(fixture, ConnectionDialogs.Fixed);
        InkRows(hiddenImage, Pixels(20, 60, 230, 20)).ShouldBeEmpty();
        hidden.Report.Conditions.Single().Result.ShouldBe(true);
    }

    [Fact]
    public void Caller_properties_change_what_is_drawn()
    {
        using var fixture = ConnectionDialogs.Create()
            .WithControlCondition(ConnectionDialogs.Fixed, "Hint", "Hide", "NOT DB_SERVER");

        var (_, image) = Render(fixture, ConnectionDialogs.Fixed, properties: new() { ["DB_SERVER"] = "sql01" });

        InkRows(image, Pixels(20, 60, 230, 20)).ShouldNotBeEmpty();
    }

    // Transparent text blends its smoothed edges with what is under it. Blended with anything but the picture,
    // every edge pixel comes out dark and the text looks bold.
    [Fact]
    public void Transparent_text_over_a_picture_is_as_thin_as_on_the_dialog_face()
    {
        using var white = new Bitmap(8, 8);
        using (var g = Graphics.FromImage(white))
        {
            g.Clear(Color.White);
        }

        using var png = new MemoryStream();
        white.Save(png, ImageFormat.Png);

        const string label = "Enter the values written to the settings file.";
        using var fixture = ConnectionDialogs.Create()
            .WithBinary("Banner", png.ToArray())
            .WithControl(ConnectionDialogs.Fixed, "BannerBitmap", "Bitmap", 0, 0, 370, 44, "Banner", attributes: 1)
            .WithControl(ConnectionDialogs.Fixed, "OverPicture", "Text", 25, 25, 280, 12, label, attributes: 65539)
            .WithControl(ConnectionDialogs.Fixed, "OnFace", "Text", 25, 200, 280, 12, label, attributes: 3);

        var (_, image) = Render(fixture, ConnectionDialogs.Fixed);

        var overPicture = Dark(image, Pixels(25, 25, 280, 12));
        var onFace = Dark(image, Pixels(25, 200, 280, 12));
        onFace.ShouldBeGreaterThan(0);
        overPicture.ShouldBeLessThan(onFace * 13 / 10);

        static int Dark(Bitmap image, Rectangle area) =>
            Enumerable.Range(area.Top, area.Height)
                .Sum(y => Enumerable.Range(area.Left, area.Width).Count(x => image.GetPixel(x, y).GetBrightness() < 0.5f));
    }

    // Advanced Installer's separator lines are Line rows of height 0.
    [Fact]
    public void A_line_of_height_zero_is_drawn()
    {
        using var plain = ConnectionDialogs.Create();
        using var withLine = ConnectionDialogs.Create()
            .WithControl(ConnectionDialogs.Fixed, "Rule", "Line", 0, 266, 370, 0, attributes: 1);
        var area = Pixels(0, 265, 370, 3);

        var (_, before) = Render(plain, ConnectionDialogs.Fixed);
        var (_, after) = Render(withLine, ConnectionDialogs.Fixed);

        InkRows(before, area).ShouldBeEmpty();
        InkRows(after, area).ShouldNotBeEmpty();
    }

    // A disabled edit box shows the dialog's colour inside, as the real control does; the theme's disabled text
    // part is a selection colour on Windows 11.
    [Theory]
    [InlineData("Edit")]
    [InlineData("ComboBox")]
    public void A_disabled_input_box_has_the_dialog_colour_inside(string type)
    {
        using var fixture = ConnectionDialogs.Create()
            .WithControl(ConnectionDialogs.Fixed, "Off", type, 25, 200, 150, 18, attributes: 1, property: "OFF_VALUE");

        var (_, image) = Render(fixture, ConnectionDialogs.Fixed);

        var box = Pixels(25, 200, 150, 18);
        image.GetPixel(box.Left + 20, box.Top + box.Height / 2).ToArgb().ShouldBe(Background.ToArgb());
        InkRows(image, box).ShouldNotBeEmpty();
    }

    private static int Count(Bitmap image, Rectangle area, int sysColor)
    {
        var color = ColorTranslator.FromWin32(GetSysColor(sysColor)).ToArgb();
        return Enumerable.Range(area.Top, area.Height)
            .Sum(y => Enumerable.Range(area.Left, area.Width).Count(x => image.GetPixel(x, y).ToArgb() == color));
    }

    // Lines of text inside a white box: runs of rows that have dark pixels.
    private static int TextLines(Bitmap image, Rectangle area)
    {
        var rows = Enumerable.Range(area.Top, area.Height)
            .Where(y => Enumerable.Range(area.Left, area.Width).Any(x => image.GetPixel(x, y).GetBrightness() < 0.5f))
            .ToList();
        return rows.Count == 0 ? 0 : 1 + rows.Zip(rows.Skip(1)).Count(pair => pair.Second > pair.First + 1);
    }

    private static TestPackage WithEnvironmentList(TestPackage fixture) => fixture
        .WithControl(ConnectionDialogs.Fixed, "Environment", "ListBox", 25, 190, 150, 50, property: "ENVIRONMENT")
        .WithListBoxItem("ENVIRONMENT", 1, "dev", "Development")
        .WithListBoxItem("ENVIRONMENT", 2, "test", "Test")
        .WithListBoxItem("ENVIRONMENT", 3, "prod", "Production");

    [Fact]
    public void A_list_box_shows_its_entries_one_per_line()
    {
        using var fixture = WithEnvironmentList(ConnectionDialogs.Create());

        var (result, image) = Render(fixture, ConnectionDialogs.Fixed);

        result.Report.Placeholders.ShouldBeEmpty();
        TextLines(image, Rectangle.Inflate(Pixels(25, 190, 150, 50), -6, -6)).ShouldBe(3);
        Count(image, Pixels(25, 190, 150, 50), 13).ShouldBe(0);
    }

    [Fact]
    public void List_entries_are_sorted_by_text_unless_the_control_keeps_their_order()
    {
        ListItem[] inOrder = [new("1", "Test"), new("2", "development"), new("3", "Production")];

        DialogRenderer.ListEntries(inOrder, keepOrder: false).Select(i => i.Text).ShouldBe(["development", "Production", "Test"]);
        DialogRenderer.ListEntries(inOrder, keepOrder: true).ShouldBe(inOrder);
    }

    [Fact]
    public void A_list_box_highlights_the_entry_its_property_selects()
    {
        using var fixture = WithEnvironmentList(ConnectionDialogs.Create()).WithProperty("ENVIRONMENT", "test");

        var (_, image) = Render(fixture, ConnectionDialogs.Fixed);

        Count(image, Pixels(25, 190, 150, 50), 13).ShouldBeGreaterThan(100);
    }

    [Fact]
    public void A_hyperlink_shows_its_link_text_in_the_link_colour()
    {
        using var fixture = ConnectionDialogs.Create()
            .WithControl(ConnectionDialogs.Fixed, "Docs", "Hyperlink", 25, 200, 250, 12,
                "See <a href=\"https://example.com/docs\">the documentation</a> first.");

        var (result, image) = Render(fixture, ConnectionDialogs.Fixed);

        result.Report.Placeholders.ShouldBeEmpty();
        var area = Pixels(25, 200, 250, 12);
        Count(image, area, 26).ShouldBeGreaterThan(20);
        // "See " comes before the link and is not in the link colour.
        Count(image, area with { Width = 12 }, 26).ShouldBe(0);
        InkRows(image, area with { Width = 12 }).ShouldNotBeEmpty();
    }

    [Fact]
    public void A_progress_bar_is_an_empty_bar()
    {
        using var fixture = ConnectionDialogs.Create()
            .WithControl(ConnectionDialogs.Fixed, "Progress", "ProgressBar", 25, 200, 250, 10);

        var (result, image) = Render(fixture, ConnectionDialogs.Fixed);

        result.Report.Placeholders.ShouldBeEmpty();
        var bar = Pixels(25, 200, 250, 10);
        InkRows(image, bar).ShouldNotBeEmpty();
        Count(image, bar, 17).ShouldBe(0);
    }

    [Fact]
    public void Scrollable_text_shows_the_words_of_its_rich_text()
    {
        using var fixture = ConnectionDialogs.Create()
            .WithControl(ConnectionDialogs.Fixed, "License", "ScrollableText", 25, 190, 250, 50,
                @"{\rtf1\ansi{\fonttbl{\f0 Arial;}}\f0\fs20 First paragraph.\par Second paragraph.}");

        var (result, image) = Render(fixture, ConnectionDialogs.Fixed);

        result.Report.Placeholders.ShouldBeEmpty();
        TextLines(image, Rectangle.Inflate(Pixels(25, 190, 250, 50), -8, -8)).ShouldBe(2);
    }

    [Fact]
    public void Pictures_come_from_the_Binary_table()
    {
        using var red = new Bitmap(8, 8);
        using (var g = Graphics.FromImage(red))
        {
            g.Clear(Color.Red);
        }

        using var png = new MemoryStream();
        red.Save(png, ImageFormat.Png);

        using var fixture = ConnectionDialogs.Create()
            .WithBinary("Banner", png.ToArray())
            .WithControl(ConnectionDialogs.Fixed, "BannerBitmap", "Bitmap", 0, 0, 370, 44, "Banner", attributes: 1);

        var (result, image) = Render(fixture, ConnectionDialogs.Fixed);

        // The middle of the banner, away from the edges where stretching blends in the background, and right of the title.
        image.GetPixel(InstallerUnits.ToPixels(300, 96), InstallerUnits.ToPixels(30, 96)).ToArgb().ShouldBe(Color.Red.ToArgb());
        result.Report.Problems.ShouldBeEmpty();
    }

    [Fact]
    public void A_missing_picture_is_reported()
    {
        using var fixture = ConnectionDialogs.Create()
            .WithControl(ConnectionDialogs.Fixed, "BannerBitmap", "Bitmap", 0, 0, 370, 44, "NoSuchBinary", attributes: 1);

        Render(fixture, ConnectionDialogs.Fixed).Result.Report.Problems.Single().ShouldContain("NoSuchBinary");
    }

    [Fact]
    public void The_report_says_what_the_picture_cannot_show()
    {
        using var fixture = ConnectionDialogs.Create()
            .WithControl(ConnectionDialogs.Fixed, "Features", "SelectionTree", 20, 130, 200, 80, attributes: 3)
            .WithEventMapping(ConnectionDialogs.Fixed, "Title", "SelectionDescription", "Text");

        var report = Render(fixture, ConnectionDialogs.Fixed).Result.Report;

        report.Title.ShouldBe("[ProductName] Setup");
        report.UnresolvedProperties.ShouldBe(["ProductName"]);
        report.Placeholders.ShouldBe(["Features (SelectionTree)"]);
        report.RunTimeText.ShouldBe(["Title"]);
        report.Fonts.ShouldContain(f => f.Face == "Tahoma" && f.Size == 8);
    }

    [Fact]
    public void Edit_boxes_show_the_property_value()
    {
        using var fixture = ConnectionDialogs.Create();

        var (_, empty) = Render(fixture, ConnectionDialogs.Fixed);
        var (_, filled) = Render(fixture, ConnectionDialogs.Fixed, properties: new() { ["DB_SERVER"] = "sql01.contoso.local" });
        var edit = Pixels(20, 82, 200, 18);
        var inner = Rectangle.Inflate(edit, -4, -4);

        Count(filled, inner).ShouldBeGreaterThan(Count(empty, inner));

        static int Count(Bitmap image, Rectangle area) =>
            Enumerable.Range(area.Top, area.Height)
                .Sum(y => Enumerable.Range(area.Left, area.Width).Count(x => image.GetPixel(x, y).GetBrightness() < 0.5f));
    }

    [Fact]
    public void A_combo_box_shows_the_text_of_the_selected_item()
    {
        using var fixture = new TestPackage().WithComboItem("MODE", 1, "pfx", "PFX file").WithComboItem("MODE", 2, "raw");
        using var database = fixture.Build();
        var package = DialogPackage.Load(database);

        DialogRenderer.ComboText(package, "MODE", "pfx").ShouldBe("PFX file");
        DialogRenderer.ComboText(package, "MODE", "raw").ShouldBe("raw");      // no Text: the value
        DialogRenderer.ComboText(package, "MODE", "typed").ShouldBe("typed");  // editable combo: what was typed
    }
}
