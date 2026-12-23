using System;
using System.Linq;
using DiploMna;

namespace DiploMna.GodotApp
{
    public class SimulationBridge
    {
        private const int MaxStepsPerFrame = 20;

        public Simulation Simulation { get; private set; }
        public Settlement TrackedCity { get; private set; }
        public int CurrentSeed { get; private set; }
        public string CurrentTraitsPreset { get; private set; }
        public bool IsPaused { get; private set; }
        public int SpeedMultiplier { get; private set; } = 1;

        private double _accumulator;

        public SimulationBridge(int seed = 42, string traitsPreset = "cautious")
        {
            Restart(seed, traitsPreset);
        }

        public void Restart(int seed, string traitsPreset)
        {
            CurrentSeed = seed;
            CurrentTraitsPreset = NormalizePreset(traitsPreset);
            _accumulator = 0.0;

            LeaderTraits traits = ResolveTraits(CurrentTraitsPreset);
            Simulation = new Simulation(CurrentSeed);
            Simulation.Initialize(traits);
            TrackedCity = Simulation.Settlements.FirstOrDefault();
        }

        public void SetPaused(bool paused)
        {
            IsPaused = paused;
            if (paused)
            {
                _accumulator = 0.0;
            }
        }

        public void TogglePause()
        {
            SetPaused(!IsPaused);
        }

        public void SetSpeed(int multiplier)
        {
            SpeedMultiplier = multiplier switch
            {
                <= 1 => 1,
                <= 5 => 5,
                _ => 10
            };
            IsPaused = false;
        }

        public void StepOnce()
        {
            _accumulator = 0.0;
            Simulation.Step();
            RefreshTrackedCity();
        }

        public int Advance(double delta)
        {
            if (IsPaused)
            {
                return 0;
            }

            double clampedDelta = Math.Min(delta, 0.25);
            double baseIntervalSeconds = GameConfig.TickRateMs / 1000.0;
            double stepInterval = baseIntervalSeconds / SpeedMultiplier;

            _accumulator += clampedDelta;

            int steps = 0;
            while (_accumulator >= stepInterval && steps < MaxStepsPerFrame)
            {
                _accumulator -= stepInterval;
                Simulation.Step();
                steps++;
            }

            if (steps >= MaxStepsPerFrame)
            {
                _accumulator = 0.0;
            }

            if (steps > 0)
            {
                RefreshTrackedCity();
            }

            return steps;
        }

        private void RefreshTrackedCity()
        {
            if (Simulation.Settlements.Count > 0)
            {
                TrackedCity = Simulation.Settlements[0];
            }
        }

        public static string NormalizePreset(string preset)
        {
            return (preset ?? "cautious").Trim().ToLowerInvariant() switch
            {
                "ambitious" => "ambitious",
                "greedy" => "greedy",
                _ => "cautious"
            };
        }

        public static LeaderTraits ResolveTraits(string traitsName)
        {
            return NormalizePreset(traitsName) switch
            {
                "ambitious" => new LeaderTraits(0.5f, 0.95f, 0.25f, 0.6f, 0.6f),
                "greedy" => new LeaderTraits(0.95f, 0.7f, 0.2f, 0.4f, 0.4f),
                _ => new LeaderTraits(0.2f, 0.3f, 0.9f, 0.8f, 0.1f)
            };
        }
    }
}
