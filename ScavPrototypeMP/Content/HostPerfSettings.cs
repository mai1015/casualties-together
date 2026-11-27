namespace Together;

// host-only performance knobs, shown on their own tab in the multiplayer settings menu.
// only the host reads these. clients always simulate their own local 3x3.
public static class HostPerfSettings {

    internal const int MinSimRadius = 1;
    internal const int MaxSimRadius = 4;

    // chunks the host keeps simulated around EACH player, counted each way from the player's chunk.
    // the choice index is radius - 1: 0 = 3x3 (5.5.4), 1 = 5x5 (about what a client can see),
    // 2 = 7x7, 3 = 9x9 (the 5.5.5 default, kept as the default here so nothing changes until the host picks).
    [SettingDeclarerThingyChoice("setting_host_simradius", new string[] {
        "setting_host_simradius_choice_1",
        "setting_host_simradius_choice_2",
        "setting_host_simradius_choice_3",
        "setting_host_simradius_choice_4",
    })]
    public static int simRadiusChoice = MaxSimRadius - 1;

    internal static int SimRadius {
        get {
            int r = simRadiusChoice + 1;
            if (r < MinSimRadius)
                return MinSimRadius;
            if (r > MaxSimRadius)
                return MaxSimRadius;
            return r;
        }
    }
}
