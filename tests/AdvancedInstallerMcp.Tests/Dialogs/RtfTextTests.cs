using AdvancedInstallerMcp.Dialogs;

namespace AdvancedInstallerMcp.Tests.Dialogs;

public sealed class RtfTextTests
{
    [Fact]
    public void Text_that_is_not_rich_text_stays_as_it_is() =>
        RtfText.Plain("Plain {text} with \\ in it.").ShouldBe("Plain {text} with \\ in it.");

    [Fact]
    public void Paragraphs_become_lines_and_formatting_is_dropped() =>
        RtfText.Plain(@"{\rtf1\ansi\deff0{\fonttbl{\f0\fnil Arial;}}{\colortbl;\red0\green0\blue0;}\f0\fs20\b License\b0\par You may use it.\line Twice.}")
            .ShouldBe("License\nYou may use it.\nTwice.");

    [Fact]
    public void Escaped_characters_are_text() =>
        RtfText.Plain(@"{\rtf1 a \{b\} c\\d caf\'e9 \u8364? end}").ShouldBe("a {b} c\\d café € end");

    // \'fe is the Turkish s with cedilla in code page 1254 and the thorn in Latin-1.
    [Fact]
    public void Bytes_are_read_in_the_code_page_the_text_names() =>
        RtfText.Plain(@"{\rtf1\ansi\ansicpg1254 ko\'feul}").ShouldBe("koşul");

    [Fact]
    public void A_byte_that_stands_in_for_a_Unicode_character_is_not_shown_too() =>
        RtfText.Plain(@"{\rtf1\ansi ko\u351\'feul}").ShouldBe("koşul");

    [Fact]
    public void Optional_groups_are_skipped() =>
        RtfText.Plain(@"{\rtf1{\*\generator Riched20 10.0;}{\info{\title Hidden}}Shown}").ShouldBe("Shown");
}
