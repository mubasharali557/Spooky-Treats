using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SpookyTreats.Game
{
    /// <summary>
    /// Every sprite the game uses, painted procedurally at startup (see the Art folder).
    /// To use your own artwork instead (for example AI-generated PNGs), put a sprite with the same
    /// name in a Resources/SpookyTreatsArt folder: it replaces the painted one automatically.
    /// </summary>
    public class ArtLibrary
    {
        public const string OverrideFolder = "SpookyTreatsArt/";

        public readonly Sprite[] Treats = new Sprite[6];
        public Sprite Orb, LineOverlay, BombOverlay;
        public Sprite White, SoftDot, Sparkle, Confetti, Ring, Beam;
        public Sprite Panel, GemPurple, GemGreen, GemOrange, RoundButton, CountBadge, BarBack, BarFill, BarFillOrange, Ribbon;
        public Sprite HudPlank, LevelBadge, InsetPill, GearButton;
        public Sprite BoardFrame, TileA, TileB, Cobweb, Selection;
        public Sprite NodeOpen, NodeDone, NodeLocked, StarOn, StarOff;
        public readonly Sprite[] BoosterOrbs = new Sprite[4];
        public readonly Sprite[] BoosterIcons = new Sprite[4];
        public Sprite IconGear, IconLevels, IconRestart, IconHome, IconSoundOn, IconSoundOff, IconMusicOn, IconMusicOff;
        public Sprite IconBack, IconClose, IconCheck, IconLock;
        public Sprite Scene, SideScenery, SkyFiller, Fog, BatA, BatB, Eyes;
        public Font Font;

        /// <summary>Glow around each booster orb, as in the reference: fiery potion, plain broom, green bomb, violet hand.</summary>
        public static readonly Color[] BoosterGlows =
        {
            CandyPainter.Hex("FF8A2A"), new Color(0.7f, 0.6f, 1f, 0f), CandyPainter.Hex("6CFF3A"), CandyPainter.Hex("C070FF"),
        };

        static Sprite Use(Func<Sprite> painter, string name)
        {
            Sprite custom = Resources.Load<Sprite>(OverrideFolder + name);
            return custom != null ? custom : painter();
        }

        /// <summary>Paints everything, yielding between items so a loading bar can animate.</summary>
        public IEnumerator Build(Action<float> progress)
        {
            Font = LoadFont();
            List<Action> steps = new List<Action>();
            for (int i = 0; i < 6; i++)
            {
                int c = i;
                steps.Add(() => Treats[c] = Use(() => CandyPainter.Paint(c), "Treat_" + c));
            }
            steps.Add(() => Orb = Use(CandyPainter.PaintOrb, "Special_Orb"));
            steps.Add(() => LineOverlay = Use(CandyPainter.PaintLineOverlay, "Special_Line"));
            steps.Add(() => BombOverlay = Use(CandyPainter.PaintBombOverlay, "Special_Bomb"));
            steps.Add(() =>
            {
                White = UiPainter.White();
                SoftDot = UiPainter.SoftDot();
                Sparkle = UiPainter.Sparkle();
                Confetti = UiPainter.Confetti();
                Ring = UiPainter.Ring();
                Beam = UiPainter.Beam();
            });
            steps.Add(() =>
            {
                Panel = Use(UiPainter.Panel, "Panel");
                RoundButton = Use(UiPainter.RoundButton, "RoundButton");
                CountBadge = Use(UiPainter.CountBadge, "CountBadge");
            });
            steps.Add(() =>
            {
                GemPurple = Use(() => UiPainter.Gem("GemPurple", CandyPainter.Hex("B56CFF"), CandyPainter.Hex("4A159C")), "GemPurple");
                GemGreen = Use(() => UiPainter.Gem("GemGreen", CandyPainter.Hex("8CF04A"), CandyPainter.Hex("1E7A10")), "GemGreen");
                GemOrange = Use(() => UiPainter.Gem("GemOrange", CandyPainter.Hex("FFB04A"), CandyPainter.Hex("C2400A")), "GemOrange");
            });
            steps.Add(() =>
            {
                BarBack = Use(UiPainter.BarBack, "BarBack");
                BarFill = Use(UiPainter.BarFill, "BarFill");
                BarFillOrange = Use(UiPainter.BarFillOrange, "BarFillOrange");
                Ribbon = Use(UiPainter.Ribbon, "Ribbon");
            });
            steps.Add(() => HudPlank = Use(UiPainter.HudPlank, "HudPlank"));
            steps.Add(() =>
            {
                LevelBadge = Use(UiPainter.LevelBadge, "LevelBadge");
                InsetPill = Use(UiPainter.InsetPill, "InsetPill");
                GearButton = Use(UiPainter.GearButton, "GearButton");
            });
            steps.Add(() => BoardFrame = Use(UiPainter.BoardFrame, "BoardFrame"));
            steps.Add(() =>
            {
                TileA = Use(() => UiPainter.Tile(false), "TileA");
                TileB = Use(() => UiPainter.Tile(true), "TileB");
                Cobweb = Use(UiPainter.Cobweb, "Cobweb");
                Selection = UiPainter.Selection();
            });
            steps.Add(() =>
            {
                NodeOpen = Use(() => UiPainter.LevelNode(UiPainter.NodeStyle.Open), "NodeOpen");
                NodeDone = Use(() => UiPainter.LevelNode(UiPainter.NodeStyle.Done), "NodeDone");
                NodeLocked = Use(() => UiPainter.LevelNode(UiPainter.NodeStyle.Locked), "NodeLocked");
                StarOn = Use(() => UiPainter.Star(true), "StarOn");
                StarOff = Use(() => UiPainter.Star(false), "StarOff");
            });
            steps.Add(() =>
            {
                for (int i = 0; i < 4; i++)
                {
                    BoosterOrbs[i] = Use(() => UiPainter.BoosterOrb("BoosterOrb" + i, BoosterGlows[i]), "BoosterOrb" + i);
                }
            });
            steps.Add(() =>
            {
                BoosterIcons[0] = Use(IconPainter.Potion, "BoosterPotion");
                BoosterIcons[1] = Use(IconPainter.Broom, "BoosterBroom");
            });
            steps.Add(() =>
            {
                BoosterIcons[2] = Use(IconPainter.PumpkinBomb, "BoosterPumpkinBomb");
                BoosterIcons[3] = Use(IconPainter.GhostHand, "BoosterHand");
            });
            steps.Add(() =>
            {
                IconGear = IconPainter.Gear();
                IconLevels = IconPainter.Levels();
                IconRestart = IconPainter.Restart();
                IconHome = IconPainter.Home();
                IconSoundOn = IconPainter.Sound(true);
                IconSoundOff = IconPainter.Sound(false);
            });
            steps.Add(() =>
            {
                IconMusicOn = IconPainter.Music(true);
                IconMusicOff = IconPainter.Music(false);
                IconBack = IconPainter.Back();
                IconClose = IconPainter.Close();
                IconCheck = IconPainter.Check();
                IconLock = IconPainter.Lock();
            });
            steps.Add(() => Scene = Use(ScenePainter.Scene, "Scene"));
            steps.Add(() => SideScenery = Use(ScenePainter.SideScenery, "SideScenery"));
            steps.Add(() =>
            {
                SkyFiller = ScenePainter.SkyFiller();
                Fog = ScenePainter.Fog();
                BatA = ScenePainter.Bat(0);
                BatB = ScenePainter.Bat(1);
                Eyes = ScenePainter.Eyes();
            });

            for (int i = 0; i < steps.Count; i++)
            {
                steps[i]();
                if (progress != null) progress((i + 1) / (float)steps.Count);
                yield return null;
            }
        }

        public Sprite SpriteFor(SpookyTreats.Core.Piece p)
        {
            if (p.Special == SpookyTreats.Core.SpecialType.Rainbow || p.Color == SpookyTreats.Core.Piece.RainbowColor) return Orb;
            if (p.Color < 0 || p.Color >= Treats.Length) return null;
            return Treats[p.Color];
        }

        /// <summary>Rounded display font matching the reference art (Lilita One, SIL Open Font License, see Resources/Fonts/OFL.txt).</summary>
        public const string DisplayFont = "Fonts/LilitaOne-Regular";

        public static Font LoadFont()
        {
            Font f = Resources.Load<Font>(DisplayFont);
            if (f != null) return f;
            try { f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch (Exception) { f = null; }
            if (f == null)
            {
                try { f = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch (Exception) { f = null; }
            }
            if (f == null) f = Font.CreateDynamicFontFromOSFont(new[] { "Arial", "Roboto", "Helvetica" }, 32);
            return f;
        }
    }

    public static class SaveSystem
    {
        const string Key = "spooky_treats_progress_v1";

        public static bool HasSave { get { return PlayerPrefs.HasKey(Key); } }

        public static SpookyTreats.Core.ProgressData Load()
        {
            return SpookyTreats.Core.ProgressData.Deserialize(PlayerPrefs.GetString(Key, ""));
        }

        public static void Save(SpookyTreats.Core.ProgressData data)
        {
            PlayerPrefs.SetString(Key, data.Serialize());
            PlayerPrefs.Save();
        }

        public static void Reset()
        {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }
    }
}
