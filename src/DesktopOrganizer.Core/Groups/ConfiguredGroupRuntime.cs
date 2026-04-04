using DesktopOrganizer.Shared.Configuration;

namespace DesktopOrganizer.Core.Groups;

public sealed record ConfiguredGroupRuntime(GroupSession Session, IReadOnlyList<ItemConfig> LaunchTargets, string DesktopFolder);
