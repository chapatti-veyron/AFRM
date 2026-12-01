using System.Diagnostics;
using System.Text.Json;
using AFRM.Core;

namespace AFRM.Timing
{
    public class Program
    {
        public static void Main()
        {
            string folder = Path.Combine("AFRM.App", "data");
            string aircraftJson = File.ReadAllText(Path.Combine(folder, "aircraft.json"));
            string flightsJson = File.ReadAllText(Path.Combine(folder, "flights.json"));

            AircraftConfig? aircraft = JsonSerializer.Deserialize<AircraftConfig>(aircraftJson);
            List<Flight>? flights = JsonSerializer.Deserialize<List<Flight>>(flightsJson);

            if (aircraft == null || flights == null || flights.Count == 0)
            {
                Console.WriteLine("missing data.");
                return;
            }

            RunPasses(flights, aircraft, 100);

            int passes = 1000;
            int calls = passes * flights.Count;
            double[] times = new double[5];
            decimal totalRange = 0m;

            for (int run = 0; run < times.Length; run++)
            {
                Stopwatch timer = Stopwatch.StartNew();
                decimal runRange = RunPasses(flights, aircraft, passes);
                timer.Stop();

                times[run] = timer.Elapsed.TotalMilliseconds;
                totalRange += runRange;
            }

            for (int run = 0; run < times.Length; run++)
            {
                Console.WriteLine($"run {run + 1}: {times[run]:F3}ms, {times[run] / calls:F6}ms/call");
            }

            Console.WriteLine($"mean {times.Average():F3}ms/run");
            Console.WriteLine($"range {times.Min():F3} to {times.Max():F3}ms/run");
            Console.WriteLine($"total {totalRange:F2}nm");
        }

        private static decimal RunPasses(List<Flight> flights, AircraftConfig aircraft, int passes)
        {
            decimal totalRange = 0m;

            for (int pass = 0; pass < passes; pass++)
            {
                foreach (Flight flight in flights)
                {
                    FuelResult result = FuelCalculator.Calculate(flight, aircraft);
                    totalRange += result.EstimatedRangeNm;
                }
            }

            return totalRange;
        }
    }
}