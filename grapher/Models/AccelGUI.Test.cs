using grapher.Controls;
using grapher.Models.Mouse;
using System;
using System.Diagnostics;
using System.Linq;

namespace grapher
{
    public partial class AccelGUI
    {
        /// <summary>Checks that the driver runs the current settings and changes the mouse's movement.</summary>
        public void TestDriver()
        {
            if (Status != DriverStatus.Applied)
            {
                AccelForm.Notify("Turn acceleration on before testing it.", true, "Turn on", TurnOn);
                return;
            }

            // The same settings, with the driver option that tags each move with the original movement.
            var tagging = DriverConfig.Convert(Settings.ActiveConfig.ToJSON()).Item1;
            tagging.defaultDeviceConfig.setExtraInfo = true;
            foreach (var device in tagging.devices) device.config.setExtraInfo = true;

            var test = new DriverTest();
            var clock = Stopwatch.StartNew();
            var ready = false;
            string problem = null;

            void Sample(int x, int y, uint tag)
            {
                if (ready) test.Add(x, y, tag, clock.Elapsed.TotalMilliseconds);
            }

            MouseWatcher.Moved += Sample;
            try
            {
                Settings.WriteToDriver(() =>
                {
                    try
                    {
                        tagging.Activate();
                        if (SameProfiles(tagging, DriverConfig.GetActive())) ready = true;
                        else problem = "The driver is running different settings from the ones the app sent. Click Apply, then test again.";
                    }
                    catch (Exception e)
                    {
                        problem = $"The driver didn't answer: {e.Message}\n\nInstall the official Raw Accel 1.7.0 driver and restart your PC.";
                    }
                });
                AppDialog.Live(AccelForm, "Test Raw Accel", () => problem ?? (ready ? Describe(test) : "Sending your settings to the driver..."));
            }
            finally
            {
                MouseWatcher.Moved -= Sample;
                // Turns the tags off again.
                Settings.WriteToDriver(Settings.ActiveConfig.Activate);
                ButtonDelay();
            }
        }

        private static bool SameProfiles(DriverConfig a, DriverConfig b) =>
            a.profiles.Select(p => p.name + Fingerprint(p)).SequenceEqual(b.profiles.Select(p => p.name + Fingerprint(p)));

        private static string Describe(DriverTest test)
        {
            const string running = "The driver is running your settings.\n\n";

            if (test.Tagged == 0)
            {
                return running + (test.Untagged < 200
                    ? "Now move your mouse, slowly and then fast."
                    : "Raw Accel isn't changing this mouse. If you just installed it, restart your PC. " +
                      "Otherwise, check that this mouse isn't disabled in Mouse settings.");
            }

            var result = test.Result;
            if (result == null) return running + "Raw Accel is handling this mouse. Keep moving it, slowly and then fast.";

            var (slow, fast) = result.Value;
            var unchanged = Math.Abs(slow - 1) < 0.02 && Math.Abs(fast - 1) < 0.02;
            return "It works: Raw Accel is running your settings on this mouse.\n\n" +
                $"Slow moves: {slow:0.00}x\nFast moves: {fast:0.00}x\n\n" +
                (unchanged
                    ? "1x means unchanged. That's right for a profile without acceleration. Otherwise, move faster."
                    : "1x means unchanged. The numbers follow your mouse as you keep moving it.");
        }
    }
}
