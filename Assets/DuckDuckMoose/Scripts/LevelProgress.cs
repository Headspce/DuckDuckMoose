using UnityEngine;

namespace DuckDuckMoose
{
    /// <summary>
    /// Remembers finished levels and where the duck was last. World and level both count from 1.
    /// A level should call LevelProgress.Finish(1, 1) when the player wins it.
    /// </summary>
    public static class LevelProgress
    {
        static string Key(int world, int level) { return "DDM.Finished." + world + "." + level; }

        /// <summary>Saves made before Crescent Clouds moved ahead of Gale Grasslands have worlds 4 and 5 the other way round.</summary>
        static void MatchWorldOrder()
        {
            if (PlayerPrefs.GetInt("DDM.WorldOrder", 1) >= 2) return;
            for (int level = 1; level <= 9; level++)
            {
                int four = PlayerPrefs.GetInt(Key(4, level), 0), five = PlayerPrefs.GetInt(Key(5, level), 0);
                if (four == five) continue;
                PlayerPrefs.SetInt(Key(4, level), five);
                PlayerPrefs.SetInt(Key(5, level), four);
            }
            // Pucks 7 and 8 were in Gale Grasslands, and 9 to 11 in Crescent Clouds.
            int last = PlayerPrefs.GetInt("DDM.LastPuck", 0);
            if (last >= 9) PlayerPrefs.SetInt("DDM.LastPuck", last - 2);
            else if (last >= 7) PlayerPrefs.SetInt("DDM.LastPuck", last + 3);
            PlayerPrefs.SetInt("DDM.WorldOrder", 2);
            PlayerPrefs.Save();
        }

        public static bool IsFinished(int world, int level)
        {
            if (AutoPlay.On) return AutoPlay.IsFinished(AutoPlay.Place(world, level));
            MatchWorldOrder();
            return PlayerPrefs.GetInt(Key(world, level), 0) == 1;
        }

        public static void Finish(int world, int level)
        {
            // Demo mode keeps its own progress.
            if (AutoPlay.On)
            {
                AutoPlay.Finish(AutoPlay.Place(world, level));
                return;
            }
            MatchWorldOrder();
            PlayerPrefs.SetInt(Key(world, level), 1);
            PlayerPrefs.Save();
        }

        /// <summary>The last level of each world, where that world's lost duck hides.</summary>
        static readonly int[] LastLevels = { 3, 2, 2, 3, 2 };

        /// <summary>Whether the lost duck of a world has been found. Worlds count from 1.</summary>
        public static bool FoundDuck(int world)
        {
            return world >= 1 && world <= LastLevels.Length && IsFinished(world, LastLevels[world - 1]);
        }

        /// <summary>How many of the five lost ducks ride along.</summary>
        public static int FoundDucks
        {
            get
            {
                int found = 0;
                for (int world = 1; world <= LastLevels.Length; world++) if (FoundDuck(world)) found++;
                return found;
            }
        }

        /// <summary>The puck to start on, counted across all worlds from 0.</summary>
        public static int LastPuck
        {
            get
            {
                if (AutoPlay.On) return AutoPlay.LastPuck;
                MatchWorldOrder();
                return PlayerPrefs.GetInt("DDM.LastPuck", 0);
            }
            set
            {
                if (AutoPlay.On)
                {
                    AutoPlay.LastPuck = value;
                    return;
                }
                MatchWorldOrder();
                PlayerPrefs.SetInt("DDM.LastPuck", value);
                PlayerPrefs.Save();
            }
        }
    }
}
