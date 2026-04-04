using DesktopOrganizer.Core.Bootstrap;

namespace DesktopOrganizer.Core.Tests.Bootstrap;

public sealed class CoreRuntimeOptionsTests
{
    [Fact]
    public void Parse_without_arguments_defaults_to_core_mode()
    {
        var options = CoreRuntimeOptions.Parse([]);

        Assert.Equal(CoreRuntimeMode.Core, options.Mode);
        Assert.Null(options.ConfigPath);
        Assert.Null(options.ShortcutPath);
    }

    [Fact]
    public void Parse_create_group_from_shortcut_mode_reads_config_and_shortcut_paths()
    {
        var options = CoreRuntimeOptions.Parse([
            "create-group-from-shortcut",
            @"D:\config\desktop-organizer.json",
            @"C:\Users\Test\Desktop\Word.lnk"
        ]);

        Assert.Equal(CoreRuntimeMode.CreateGroupFromShortcut, options.Mode);
        Assert.Equal(@"D:\config\desktop-organizer.json", options.ConfigPath);
        Assert.Equal(@"C:\Users\Test\Desktop\Word.lnk", options.ShortcutPath);
    }

    [Fact]
    public void Parse_unknown_mode_throws_argument_exception()
    {
        var exception = Assert.Throws<ArgumentException>(() => CoreRuntimeOptions.Parse(["unknown-mode"]));

        Assert.Contains("Unknown runtime mode", exception.Message, StringComparison.Ordinal);
    }
}
