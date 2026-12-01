using System;
using AFRM.Core;
using Xunit;

namespace AFRM.Tests
{
    public class FuelCalculatorTests
    {
        [Fact]
        public void FR03_WorkedExampleComponents()
        {
            FuelResult result =
                FuelCalculator.Calculate(CreateFlight(), CreateAircraft());

            Assert.Equal(150m, result.GroundFuelKg);
            Assert.Equal(4800m, result.TripFuelKg);
            Assert.Equal(240m, result.SpareFuelKg);
            Assert.Equal(480m, result.BackupFuelKg);
            Assert.Equal(1000m, result.ReserveFuelKg);
            Assert.Equal(100m, result.ExtraFuelKg);
            Assert.Equal(6770m, result.RequiredFuelKg);
            Assert.Equal(500m, result.LeftoverFuelKg);
            decimal expectedRange = 5540m / 1.05m / 2400m * 450m;
            Assert.InRange(result.EstimatedRangeNm, expectedRange - 0.01m, expectedRange);
            Assert.Equal(FuelStatus.OK, result.Status);
        }

        [Fact]
        public void FR03_ShortFlightUsesSpareMinimum()
        {
            AircraftConfig aircraft = CreateAircraft();
            Flight flight = CreateFlight();
            flight.DistanceNm = 225;
            aircraft.WaitingFuelKgph = 2400;
            flight.FuelLoadedKg = 3330;

            FuelResult result =
                FuelCalculator.Calculate(flight, aircraft);

            Assert.Equal(1200m, result.TripFuelKg);
            Assert.Equal(200m, result.SpareFuelKg);
            Assert.Equal(3330m, result.RequiredFuelKg);
            Assert.InRange(result.EstimatedRangeNm, 224.99m, 225m);
        }

        [Fact]
        public void FR03_UsesConfiguredSpareMinimum()
        {
            AircraftConfig aircraft = CreateAircraft();
            Flight flight = CreateFlight();
            flight.DistanceNm = 225;
            aircraft.WaitingFuelKgph = 2400;

            aircraft.MinSpareMins = 10;

            FuelResult result = FuelCalculator.Calculate(flight, aircraft);

            Assert.Equal(400m, result.SpareFuelKg);
        }

        [Fact]
        public void FR03_HeadwindIncreasesTripFuel()
        {
            Flight flight = CreateFlight();
            flight.WindKt = -90;

            FuelResult result =
                FuelCalculator.Calculate(flight, CreateAircraft());

            Assert.Equal(6000m, result.TripFuelKg);
        }

        [Fact]
        public void FR03_BackupUsesMainLegGroundSpeed()
        {
            Flight flight = CreateFlight();
            flight.WindKt = -90;

            FuelResult result =
                FuelCalculator.Calculate(flight, CreateAircraft());

            Assert.Equal(600m, result.BackupFuelKg);
        }

        [Fact]
        public void FR03_RangeNeverNegative()
        {
            Flight flight = CreateFlight();
            flight.FuelLoadedKg = 0;

            FuelResult result =
                FuelCalculator.Calculate(flight, CreateAircraft());

            Assert.Equal(0m, result.EstimatedRangeNm);
            Assert.Equal(FuelStatus.INSUFFICIENT_FUEL, result.Status);
        }

        [Theory]
        [InlineData(6769, FuelStatus.INSUFFICIENT_FUEL)]
        [InlineData(6770, FuelStatus.MARGINAL)]
        [InlineData(7269, FuelStatus.MARGINAL)]
        [InlineData(7270, FuelStatus.OK)]
        public void FR04_StatusBoundaries(int fuel, FuelStatus expected)
        {
            Flight flight = CreateFlight();
            flight.FuelLoadedKg = fuel;

            FuelResult result =
                FuelCalculator.Calculate(flight, CreateAircraft());

            Assert.Equal(expected, result.Status);
        }

        [Fact]
        public void FR04_UsesConfiguredBufferMinutes()
        {
            AircraftConfig aircraft = CreateAircraft();
            aircraft.WarningMins = 30;

            FuelResult result =
                FuelCalculator.Calculate(CreateFlight(), aircraft);

            Assert.Equal(500m, result.LeftoverFuelKg);
            Assert.Equal(FuelStatus.MARGINAL, result.Status);
        }

        [Theory]
        [InlineData(2000, 7270, FuelStatus.OK)]
        [InlineData(2400, 7470, FuelStatus.MARGINAL)]
        public void FR04_BufferUsesWaitingFuel(
            int waitingFuel, int fuel, FuelStatus expected)
        {
            AircraftConfig aircraft = CreateAircraft();
            Flight flight = CreateFlight();
            aircraft.WaitingFuelKgph = waitingFuel;
            flight.FuelLoadedKg = fuel;

            FuelResult result =
                FuelCalculator.Calculate(flight, aircraft);

            Assert.Equal(500m, result.LeftoverFuelKg);
            Assert.Equal(expected, result.Status);
        }

        [Theory]
        [InlineData("blank ID")]
        [InlineData("zero distance")]
        [InlineData("zero ground speed")]
        [InlineData("negative ground speed")]
        [InlineData("negative ground time")]
        [InlineData("negative backup distance")]
        [InlineData("negative extra fuel")]
        [InlineData("negative fuel")]
        [InlineData("over capacity")]
        public void FR02_RejectsInvalidFlight(string invalidCase)
        {
            Flight flight = CreateFlight();

            switch (invalidCase)
            {
                case "blank ID":
                    flight.Id = " ";
                    break;
                case "zero distance":
                    flight.DistanceNm = 0;
                    break;
                case "zero ground speed":
                    flight.WindKt = -450;
                    break;
                case "negative ground speed":
                    flight.WindKt = -451;
                    break;
                case "negative ground time":
                    flight.GroundTimeMins = -1;
                    break;
                case "negative backup distance":
                    flight.BackupDistanceNm = -1;
                    break;
                case "negative extra fuel":
                    flight.ExtraFuelKg = -1;
                    break;
                case "negative fuel":
                    flight.FuelLoadedKg = -1;
                    break;
                case "over capacity":
                    flight.FuelLoadedKg = 20001;
                    break;
                default:
                    throw new ArgumentException("Unknown test case.");
            }

            Assert.Throws<ArgumentException>(() =>
                FuelCalculator.Calculate(flight, CreateAircraft()));
        }

        [Theory]
        [InlineData("zero speed")]
        [InlineData("zero fuel per hour")]
        [InlineData("zero waiting fuel")]
        [InlineData("negative ground fuel")]
        [InlineData("missing ground fuel")]
        [InlineData("zero capacity")]
        [InlineData("negative percentage")]
        [InlineData("percentage above 100")]
        [InlineData("negative minimum minutes")]
        [InlineData("zero reserve")]
        [InlineData("zero buffer")]
        public void FR02_RejectsInvalidAircraft(string invalidCase)
        {
            AircraftConfig aircraft = CreateAircraft();

            switch (invalidCase)
            {
                case "zero speed":
                    aircraft.SpeedKt = 0;
                    break;
                case "zero fuel per hour":
                    aircraft.FuelKgph = 0;
                    break;
                case "zero waiting fuel":
                    aircraft.WaitingFuelKgph = 0;
                    break;
                case "negative ground fuel":
                    aircraft.GroundFuelKgph = -1;
                    break;
                case "missing ground fuel":
                    aircraft.GroundFuelKgph = 0;
                    break;
                case "zero capacity":
                    aircraft.FuelCapacityKg = 0;
                    break;
                case "negative percentage":
                    aircraft.SparePerc = -1;
                    break;
                case "percentage above 100":
                    aircraft.SparePerc = 101;
                    break;
                case "negative minimum minutes":
                    aircraft.MinSpareMins = -1;
                    break;
                case "zero reserve":
                    aircraft.ReserveMins = 0;
                    break;
                case "zero buffer":
                    aircraft.WarningMins = 0;
                    break;
                default:
                    throw new ArgumentException("Unknown test case.");
            }

            Assert.Throws<ArgumentException>(() =>
                FuelCalculator.Calculate(CreateFlight(), aircraft));
        }

        [Fact]
        public void FR02_RejectsNullInputs()
        {
            Assert.Throws<ArgumentException>(() =>
                FuelCalculator.Calculate(null!, CreateAircraft()));

            Assert.Throws<ArgumentException>(() =>
                FuelCalculator.Calculate(CreateFlight(), null!));
        }

        [Fact]
        public void NFR01_SameInputSameResult()
        {
            Flight flight = CreateFlight();
            AircraftConfig aircraft = CreateAircraft();

            FuelResult first = FuelCalculator.Calculate(flight, aircraft);
            FuelResult second = FuelCalculator.Calculate(flight, aircraft);

            Assert.Equal(first.GroundFuelKg, second.GroundFuelKg);
            Assert.Equal(first.TripFuelKg, second.TripFuelKg);
            Assert.Equal(first.SpareFuelKg, second.SpareFuelKg);
            Assert.Equal(first.BackupFuelKg, second.BackupFuelKg);
            Assert.Equal(first.ReserveFuelKg, second.ReserveFuelKg);
            Assert.Equal(first.ExtraFuelKg, second.ExtraFuelKg);
            Assert.Equal(first.RequiredFuelKg, second.RequiredFuelKg);
            Assert.Equal(first.LeftoverFuelKg, second.LeftoverFuelKg);
            Assert.Equal(first.EstimatedRangeNm, second.EstimatedRangeNm);
            Assert.Equal(first.Status, second.Status);
        }

        [Fact]
        public void FR03_A_Minimum()
        {
            Flight flight = CreateRangeFlight(5610);
            flight.Id = "S-020";
            flight.GroundTimeMins = 25;
            flight.BackupDistanceNm = 170;

            CheckRange(flight, 616.25m);
        }

        [Fact]
        public void FR03_B_Percentage()
        {
            Flight flight = CreateRangeFlight(7300);
            flight.Id = "S-005";
            flight.DistanceNm = 760;
            flight.WindKt = -20;
            flight.GroundTimeMins = 20;
            flight.BackupDistanceNm = 80;

            CheckRange(flight, 964.68m);
        }

        [Fact]
        public void FR03_C_Crossing()
        {
            Flight flight = CreateRangeFlight(5200);
            CheckRange(flight, 750m);
        }

        [Fact]
        public void FR03_D_LowFuel()
        {
            Flight flight = CreateRangeFlight(1100);
            FuelResult result = FuelCalculator.Calculate(flight, CreateAircraft());

            Assert.Equal(0m, result.EstimatedRangeNm);
            Assert.Equal(FuelStatus.INSUFFICIENT_FUEL, result.Status);
        }

        [Fact]
        public void FR03_E_Boundary()
        {
            Flight flight = CreateRangeFlight(4500);
            CheckRange(flight, 625m);
        }

        [Fact]
        public void FR03_F_RequiredFuel()
        {
            AircraftConfig aircraft = CreateAircraft();
            Flight flight = CreateRangeFlight(4500);

            flight.DistanceNm = 600;
            decimal fuelAt600 = FuelCalculator.Calculate(flight, aircraft).RequiredFuelKg;
            flight.DistanceNm = 625;
            decimal fuelAt625 = FuelCalculator.Calculate(flight, aircraft).RequiredFuelKg;
            flight.DistanceNm = 650;
            decimal fuelAt650 = FuelCalculator.Calculate(flight, aircraft).RequiredFuelKg;

            Assert.True(fuelAt625 >= fuelAt600,
                $"Required fuel dropped from {fuelAt600}kg at 600NM to {fuelAt625}kg at 625NM.");
            Assert.True(fuelAt650 >= fuelAt625,
                $"Required fuel dropped from {fuelAt625}kg at 625NM to {fuelAt650}kg at 650NM.");
        }

        [Theory]
        [InlineData("A", 6110, 616.25)]
        [InlineData("B", 7800, 964.68)]
        [InlineData("C", 5700, 750)]
        [InlineData("E", 5000, 625)]
        public void FR03_G_OkRange(string caseId, int fuelLoadedKg, double expectedRange)
        {
            const decimal fuelToleranceKg = 0.000001m;

            AircraftConfig aircraft = CreateAircraft();
            Flight flight = CreateOkRangeFlight(caseId, fuelLoadedKg);

            FuelResult result = FuelCalculator.Calculate(flight, aircraft);

            decimal expected = (decimal)expectedRange;
            Assert.InRange(result.OkRangeNm, expected - 0.01m, expected + 0.01m);

            flight.DistanceNm = result.OkRangeNm;
            FuelResult replanned = FuelCalculator.Calculate(flight, aircraft);

            Assert.True(replanned.LeftoverFuelKg >= 500m - fuelToleranceKg,
                $"At {result.OkRangeNm}NM the flight had {replanned.LeftoverFuelKg}kg remaining.");
            Assert.Equal(FuelStatus.OK, replanned.Status);
        }

        [Theory]
        [InlineData("A", 6110)]
        [InlineData("B", 7800)]
        [InlineData("C", 5700)]
        [InlineData("D", 1600)]
        [InlineData("E", 5000)]
        public void FR03_H_OkRangeLimit(string caseId, int fuelLoadedKg)
        {
            Flight flight = CreateOkRangeFlight(caseId, fuelLoadedKg);
            FuelResult result = FuelCalculator.Calculate(flight, CreateAircraft());

            if (caseId == "D")
            {
                Assert.Equal(0m, result.OkRangeNm);
            }

            Assert.True(result.OkRangeNm <= result.EstimatedRangeNm,
                $"OK range was {result.OkRangeNm}NM and estimated range was {result.EstimatedRangeNm}NM.");
        }

        [Fact]
        public void FR03_I_FallingRule()
        {
            Assert.Throws<InvalidOperationException>(() =>
                FuelCalculator.FindRange(distance => 100m - distance, 150m, 50m));
        }

        [Fact]
        public void FR03_J_MaximumRange()
        {
            const decimal fuelToleranceKg = 0.000001m;

            AircraftConfig aircraft = CreateAircraft();
            Flight flight = CreateRangeFlight(7300);
            flight.Id = "S-005";
            flight.DistanceNm = 760;
            flight.WindKt = -20;
            flight.GroundTimeMins = 20;
            flight.BackupDistanceNm = 80;

            FuelResult planned = FuelCalculator.Calculate(flight, aircraft);
            decimal range = planned.EstimatedRangeNm;

            flight.DistanceNm = range;
            FuelResult atRange = FuelCalculator.Calculate(flight, aircraft);

            flight.DistanceNm = range + 0.01m;
            FuelResult pastRange = FuelCalculator.Calculate(flight, aircraft);

            Assert.True(atRange.LeftoverFuelKg >= -fuelToleranceKg);

            Assert.True(pastRange.LeftoverFuelKg < -fuelToleranceKg);
        }

        [Fact]
        public void FR03_NegativeUpperBound()
        {
            Assert.Throws<ArgumentException>(() =>
                FuelCalculator.FindRange(distance => distance, 50m, -1m));
        }

        [Fact]
        public void FR03_FeasibleUpperBound()
        {
            decimal range = FuelCalculator.FindRange(distance => distance, 50m, 50m);

            Assert.Equal(50m, range);
        }

        [Theory]
        [InlineData(5)]
        [InlineData(35)]
        public void FR03_InvalidMiddleFuel(int middleFuel)
        {
            decimal FuelRule(decimal distance)
            {
                if (distance == 10m)
                {
                    return middleFuel;
                }

                return 10m + distance;
            }

            Assert.Throws<InvalidOperationException>(() =>
                FuelCalculator.FindRange(FuelRule, 20m, 20m));
        }

        [Fact]
        public void FR03_StepLimit()
        {
            InvalidOperationException error = Assert.Throws<InvalidOperationException>(() =>
                FuelCalculator.FindRange(distance => distance, 0m, decimal.MaxValue));

            Assert.Equal("Range search exceeded 100 steps.", error.Message);
        }

        private static Flight CreateRangeFlight(decimal fuelLoadedKg)
        {
            return new Flight
            {
                Id = "RANGE",
                DistanceNm = 450,
                WindKt = 0,
                GroundTimeMins = 0,
                BackupDistanceNm = 0,
                ExtraFuelKg = 0,
                FuelLoadedKg = fuelLoadedKg
            };
        }
        private static Flight CreateOkRangeFlight(string caseId, int fuelLoadedKg)
        {
            Flight flight = CreateRangeFlight(fuelLoadedKg);

            if (caseId == "A")
            {
                flight.Id = "S-020";
                flight.GroundTimeMins = 25;
                flight.BackupDistanceNm = 170;
            }
            else if (caseId == "B")
            {
                flight.Id = "S-005";
                flight.DistanceNm = 760;
                flight.WindKt = -20;
                flight.GroundTimeMins = 20;
                flight.BackupDistanceNm = 80;
            }

            return flight;
        }

        private static void CheckRange(Flight flight, decimal expectedRange)
        {
            AircraftConfig aircraft = CreateAircraft();
            FuelResult planned = FuelCalculator.Calculate(flight, aircraft);
            decimal range = planned.EstimatedRangeNm;

            flight.DistanceNm = range;
            FuelResult replanned = FuelCalculator.Calculate(flight, aircraft);

            const decimal fuelToleranceKg = 0.000001m;

            Assert.True(replanned.LeftoverFuelKg >= -fuelToleranceKg,
                $"At {range}NM the flight had {replanned.LeftoverFuelKg}kg remaining.");
            Assert.InRange(range, expectedRange - 0.01m, expectedRange + 0.01m);
        }
        private static AircraftConfig CreateAircraft()
        {
            return new AircraftConfig
            {
                SpeedKt = 450,
                FuelKgph = 2400,
                GroundFuelKgph = 600,
                WaitingFuelKgph = 2000,
                FuelCapacityKg = 20000,
                SparePerc = 5,
                MinSpareMins = 5,
                ReserveMins = 30,
                WarningMins = 15
            };
        }

        private static Flight CreateFlight()
        {
            return new Flight
            {
                Id = "TEST",
                DistanceNm = 900,
                WindKt = 0,
                GroundTimeMins = 15,
                BackupDistanceNm = 90,
                ExtraFuelKg = 100,
                FuelLoadedKg = 7270
            };
        }
    }
}