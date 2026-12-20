using System;
using System.IO;
using Microsoft.Win32;

namespace Visualizer
{
    internal static class YouTubeSetupTests
    {
        // Only exercise the ownership and package checks. No real browser
        // registration, folder launch or user profile is needed.
        public static void Run()
        {
            string root = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "browser");
            string chrome = Path.Combine(root, @"host\local.taskbarlive.youtube.json");
            string firefox = Path.Combine(root, @"host\local.taskbarlive.youtube.firefox.json");
            string host = Path.Combine(root, @"host\TaskbarLive.YouTube.exe");
            string[] unpacked = { chrome, host,
                Path.Combine(root, @"extension\manifest.json"), Path.Combine(root, @"extension\worker.js"),
                Path.Combine(root, @"extension\bridge.js"), Path.Combine(root, @"extension\player.js") };
            Check("Chrome", chrome, firefox, unpacked);
            Check("Edge", chrome, firefox, unpacked);
            Check("Firefox", firefox, chrome, new[] { firefox, host, Path.Combine(root, "TaskbarLive-Firefox.xpi") });
        }

        private static void Check(string browser, string manifest, string other, string[] files)
        {
            if (YouTubeSetup.Manifest(browser) != manifest ||
                !YouTubeSetup.Owns(browser, RegistryValueKind.String, manifest.ToUpperInvariant()) ||
                YouTubeSetup.Owns(browser, RegistryValueKind.String, other) ||
                YouTubeSetup.Owns(browser, RegistryValueKind.ExpandString, manifest) ||
                YouTubeSetup.Owns(browser, RegistryValueKind.DWord, 1) ||
                YouTubeSetup.Owns(browser, RegistryValueKind.String, null) ||
                YouTubeSetup.Owns(browser, RegistryValueKind.String, manifest + ".old") ||
                YouTubeSetup.Owns(browser, RegistryValueKind.String, Path.GetFileName(manifest)))
                throw new InvalidOperationException(browser + " host registration ownership");

            if (YouTubeSetup.MissingFile(browser, path => Array.IndexOf(files, path) >= 0) != null)
                throw new InvalidOperationException("Complete " + browser + " package rejected");
            foreach (string file in files)
                if (YouTubeSetup.MissingFile(browser, path => path != file) != file)
                    throw new InvalidOperationException("Incomplete " + browser + " package accepted");
        }
    }
}
