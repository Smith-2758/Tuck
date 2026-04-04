using DesktopOrganizer.Shared.Configuration;

namespace DesktopOrganizer.Core.Groups;

public static class GroupSessionFactory
{
    public static IReadOnlyList<ConfiguredGroupRuntime> CreateEnabled(AppConfig config)
    {
        return config.Groups
            .Where(candidate => candidate.Enabled)
            .Select(group =>
            {
                var orderedTargets = group.Items
                    .Where(item => item.Enabled)
                    .OrderBy(item => item.Order)
                    .ToArray();

                if (orderedTargets.Length == 0)
                {
                    return null;
                }

                var session = new GroupSession(group.Id, group.CollapseMode, group.ExpandDirection);
                var desktopFolder = Path.GetFullPath(Environment.ExpandEnvironmentVariables(group.DesktopBinding.DesktopFolder));
                return new ConfiguredGroupRuntime(session, orderedTargets, desktopFolder);
            })
            .Where(runtime => runtime is not null)
            .Cast<ConfiguredGroupRuntime>()
            .ToArray();
    }

    public static ConfiguredGroupRuntime? CreateFirstEnabled(AppConfig config)
    {
        return CreateEnabled(config).FirstOrDefault();
    }
}
