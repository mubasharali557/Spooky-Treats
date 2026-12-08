using System.Collections.Generic;
using SpookyTreats.Game;

static class PreviewSets
{
    public static IEnumerable<UnityEngine.Sprite> Get(string which)
    {
        List<UnityEngine.Sprite> l = new List<UnityEngine.Sprite>();
        if (which == "ui")
        {
            l.Add(UiPainter.Panel()); l.Add(UiPainter.Gem("GemPurple", CandyPainter.Hex("B56CFF"), CandyPainter.Hex("4A159C")));
            l.Add(UiPainter.Gem("GemGreen", CandyPainter.Hex("8CF04A"), CandyPainter.Hex("1E7A10"))); l.Add(UiPainter.RoundButton());
            l.Add(UiPainter.BoosterOrb("OrbP", CandyPainter.Hex("C86CFF"))); l.Add(UiPainter.CountBadge());
            l.Add(UiPainter.BarBack()); l.Add(UiPainter.BarFill()); l.Add(UiPainter.Ribbon()); l.Add(UiPainter.BoardFrame());
            l.Add(UiPainter.Tile(false)); l.Add(UiPainter.Tile(true)); l.Add(UiPainter.Cobweb()); l.Add(UiPainter.Selection());
            l.Add(UiPainter.LevelNode(UiPainter.NodeStyle.Open)); l.Add(UiPainter.LevelNode(UiPainter.NodeStyle.Done)); l.Add(UiPainter.LevelNode(UiPainter.NodeStyle.Locked));
            l.Add(UiPainter.SoftDot()); l.Add(UiPainter.Sparkle()); l.Add(UiPainter.Ring()); l.Add(UiPainter.Beam());
            l.Add(UiPainter.Star(true)); l.Add(UiPainter.Star(false));
        }
        else if (which == "icons")
        {
            l.Add(IconPainter.Gear()); l.Add(IconPainter.Levels()); l.Add(IconPainter.Restart());
            l.Add(IconPainter.Home()); l.Add(IconPainter.Sound(true)); l.Add(IconPainter.Sound(false)); l.Add(IconPainter.Music(true));
            l.Add(IconPainter.Music(false)); l.Add(IconPainter.Back()); l.Add(IconPainter.Close());
            l.Add(IconPainter.Check()); l.Add(IconPainter.Lock());
            l.Add(IconPainter.Potion()); l.Add(IconPainter.Broom()); l.Add(IconPainter.PumpkinBomb()); l.Add(IconPainter.GhostHand());
        }
        else if (which == "scene")
        {
            foreach (UnityEngine.Sprite s in ScenePainter.PreviewAll()) l.Add(s);
        }
        return l;
    }
}
