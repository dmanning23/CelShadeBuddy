using System;

namespace CelShadeBuddy.Tests
{
    /// <summary>
    /// Runs the tests on the main thread, which macOS requires for a game window.
    /// </summary>
    public static class Program
    {
        public static int Main()
        {
            SettingsTests.Run();
            RunEffectTests();

            Console.WriteLine(Check.Failures == 0 ? "All tests passed." : $"{Check.Failures} test(s) failed.");
            return Check.Failures == 0 ? 0 : 1;
        }

        static void RunEffectTests()
        {
            try
            {
                using var game = new TestGame();
                game.Run();
                Check.That("effect tests ran to the end", game.Finished);
            }
            catch (Exception ex)
            {
                Check.That("effect tests", false, ex.ToString());
            }
        }
    }

    /// <summary>
    /// Tiny assertion helper, used in place of a test framework.
    /// </summary>
    public static class Check
    {
        public static int Failures { get; private set; }

        public static void That(string name, bool ok, string detail = "")
        {
            if (!ok)
            {
                Failures++;
            }

            var suffix = string.IsNullOrEmpty(detail) ? "" : $": {detail}";
            Console.WriteLine($"{(ok ? "PASS" : "FAIL")} {name}{suffix}");
        }
    }
}
