using System;
using System.Text;

namespace SpookyTreats.Core
{
    /// <summary>Everything the game remembers between sessions. Serialised to a compact string.</summary>
    public class ProgressData
    {
        public const int LevelCount = 50;
        public const int BoosterTypes = 4;
        public const int StartingBoosters = 3;

        public int UnlockedLevel = 1;
        public int[] Stars = new int[LevelCount + 1];
        public int[] BestScores = new int[LevelCount + 1];
        public int[] Boosters = { StartingBoosters, StartingBoosters, StartingBoosters, StartingBoosters };
        public bool SoundOn = true;
        public bool MusicOn = true;
        /// <summary>0..1 volume sliders.</summary>
        public float SfxVolume = 1f;
        public float MusicVolume = 0.8f;
        public bool VibrationOn = true;
        /// <summary>Graphics quality: false = low (fewer effects, for weak phones), true = high.</summary>
        public bool HighQuality = true;

        public bool IsUnlocked(int level) { return level >= 1 && level <= UnlockedLevel && level <= LevelCount; }

        public int TotalStars
        {
            get
            {
                int t = 0;
                for (int i = 1; i <= LevelCount; i++) t += Stars[i];
                return t;
            }
        }

        /// <summary>Records a win; returns true if this unlocked a new level.</summary>
        public bool RecordWin(int level, int stars, int score)
        {
            if (level < 1 || level > LevelCount) return false;
            if (stars > Stars[level]) Stars[level] = stars;
            if (score > BestScores[level]) BestScores[level] = score;
            if (level + 1 > UnlockedLevel && level < LevelCount)
            {
                UnlockedLevel = level + 1;
                return true;
            }
            return false;
        }

        public string Serialize()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("v2|").Append(UnlockedLevel).Append('|');
            sb.Append(Join(Stars)).Append('|');
            sb.Append(Join(BestScores)).Append('|');
            sb.Append(Join(Boosters)).Append('|');
            sb.Append(SoundOn ? 1 : 0).Append('|').Append(MusicOn ? 1 : 0).Append('|');
            sb.Append(Percent(SfxVolume)).Append('|').Append(Percent(MusicVolume)).Append('|');
            sb.Append(VibrationOn ? 1 : 0).Append('|').Append(HighQuality ? 1 : 0);
            return sb.ToString();
        }

        public static ProgressData Deserialize(string s)
        {
            ProgressData d = new ProgressData();
            if (string.IsNullOrEmpty(s)) return d;
            try
            {
                string[] parts = s.Split('|');
                // v1 saves (before the settings panel) have 7 fields; v2 adds volumes, vibration and quality.
                if (parts.Length < 7 || (parts[0] != "v1" && parts[0] != "v2")) return d;
                d.UnlockedLevel = Clamp(int.Parse(parts[1]), 1, LevelCount);
                Fill(d.Stars, parts[2], 0, 3);
                Fill(d.BestScores, parts[3], 0, int.MaxValue);
                Fill(d.Boosters, parts[4], 0, 99);
                d.SoundOn = parts[5] == "1";
                d.MusicOn = parts[6] == "1";
                if (parts[0] == "v2" && parts.Length >= 11)
                {
                    d.SfxVolume = Clamp(int.Parse(parts[7]), 0, 100) / 100f;
                    d.MusicVolume = Clamp(int.Parse(parts[8]), 0, 100) / 100f;
                    d.VibrationOn = parts[9] == "1";
                    d.HighQuality = parts[10] == "1";
                }
            }
            catch (FormatException)
            {
                return new ProgressData();
            }
            return d;
        }

        static string Join(int[] values)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < values.Length; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append(values[i]);
            }
            return sb.ToString();
        }

        static void Fill(int[] target, string csv, int min, int max)
        {
            string[] items = csv.Split(',');
            for (int i = 0; i < target.Length && i < items.Length; i++)
                target[i] = Clamp(int.Parse(items[i]), min, max);
        }

        static int Percent(float v) { return Clamp((int)Math.Round(v * 100f), 0, 100); }

        static int Clamp(int v, int min, int max) { return v < min ? min : v > max ? max : v; }
    }
}
