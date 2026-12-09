using System;

// Demo mode for presentation recordings, set from the player's command line. It is off in
// every measurement run.
//
//   TermProject.exe -demo Settings -demoScene Load_120    one run of one condition, then quit
//   TermProject.exe -demoScene Load_004 -photo C:\x.png   one screenshot of the intact scene, then quit
//
// A demo run writes no CSV, so it never mixes with the measurement results.
public static class DemoMode
{
    public static bool Active { get; }
    public static string Condition { get; } = "Baseline";
    public static string Scene { get; } = "Load_120";
    public static string PhotoPath { get; }

    static DemoMode()
    {
        string[] args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
        {
            switch (args[i])
            {
                case "-demo":
                    Active = true;
                    Condition = args[i + 1];
                    break;
                case "-demoScene":
                    Active = true;
                    Scene = args[i + 1];
                    break;
                case "-photo":
                    Active = true;
                    PhotoPath = args[i + 1];
                    break;
            }
        }
    }

    // "Load_120" -> "120 buildings".
    public static string LoadLabel(string sceneName)
    {
        int separator = sceneName.LastIndexOf('_');
        return separator >= 0 && int.TryParse(sceneName.Substring(separator + 1), out int load)
            ? $"{load} buildings"
            : sceneName;
    }
}
