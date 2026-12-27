using System;
using System.Collections.Generic;
using System.Linq;

namespace grapher.Models.Mouse
{
    /// <summary>
    /// Compares what the mouse sent with what Windows received. While testing, the driver tags each move with the
    /// original movement, so a tag also proves the driver is handling that mouse.
    /// </summary>
    public class DriverTest
    {
        private const double WindowMs = 50;
        private const int WindowsNeeded = 12;

        private readonly List<(double speed, double sent, double received)> windows = new List<(double, double, double)>();
        private double start, last = double.NegativeInfinity, sent, received;

        public int Tagged { get; private set; }

        public int Untagged { get; private set; }

        /// <summary>Adds one move: what Windows received, the driver's tag (x and y as two shorts), and the time.</summary>
        public void Add(int x, int y, uint tag, double ms)
        {
            if (tag == 0)
            {
                Untagged++;
                return;
            }
            Tagged++;

            // The mouse rested, so the time since the last window isn't part of a move.
            if (ms - last > WindowMs) (start, sent, received) = (ms, 0, 0);
            last = ms;

            // Single moves are rounded to whole counts, so only sums are compared.
            sent += Math.Abs((double)(short)tag) + Math.Abs((double)(short)(tag >> 16));
            received += Math.Abs((double)x) + Math.Abs((double)y);

            if (ms - start < WindowMs) return;
            windows.Add((sent / (ms - start), sent, received));
            (start, sent, received) = (ms, 0, 0);
        }

        /// <summary>How much the slowest and fastest third of the movement was changed, or null until there is enough.</summary>
        public (double slow, double fast)? Result
        {
            get
            {
                if (windows.Count < WindowsNeeded) return null;

                var bySpeed = windows.OrderBy(w => w.speed).ToList();
                var third = bySpeed.Count / 3;
                return (Ratio(bySpeed.Take(third)), Ratio(bySpeed.Skip(bySpeed.Count - third)));
            }
        }

        private static double Ratio(IEnumerable<(double speed, double sent, double received)> part) =>
            part.Sum(w => w.received) / part.Sum(w => w.sent);
    }
}
