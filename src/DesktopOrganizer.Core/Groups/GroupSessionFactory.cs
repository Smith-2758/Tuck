using DesktopOrganizer.Shared.Configuration;

namespace DesktopOrganizer.Core.Groups;

public static class GroupSessionFactory
{
    public static ConfiguredGroupRuntime? CreateFirstEnabled(AppConfig config)
    {
        foreach (var group in config.Groups.Where(candidate => candidate.Enabled))
        {
            var orderedTargets = group.Items
                .Where(item => item.Enabled)
                .OrderBy(item => item.Order)
                .ToArray();

            if (orderedTargets.Length == 0)
            {
                continue;
            }

            var session = new GroupSession(group.Id, group.CollapseMode, group.ExpandDirection);
            var desktopFolder = Path.GetFullPath(Environment.ExpandEnvironmentVariables(group.DesktopBinding.DesktopFolder));
            return new ConfiguredGroupRuntime(session, orderedTargets, desktopFolder);
        }

        return null;
    }
}
