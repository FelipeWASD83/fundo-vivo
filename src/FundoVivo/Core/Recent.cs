using System.Text.Json;

namespace FundoVivo.Core;

/// <summary>A wallpaper that was on a monitor not long ago, ready to go back, and the picture that shows it.</summary>
public sealed class RecentWallpaper : MonitorAssignment
{
    public string Preview { get; set; }
}

/// <summary>
/// The last wallpapers, newest first: what another program of the same person (Leme) offers to put back. Only what is
/// on this list can be asked for, so nobody can hand the engine a file.
/// </summary>
public static class Recents
{
    public const int Most = 12;

    /// <summary>What is on the monitors now is not at the top of the list yet.</summary>
    public static bool IsOld(AppConfig c)
    {
        var now = Now(c).Select(a => a.ItemId).ToHashSet();
        return now.Count > 0 && !now.SetEquals(c.Recent.Take(now.Count).Select(r => r.ItemId));
    }

    static IEnumerable<MonitorAssignment> Now(AppConfig c) =>
        c.Monitors.Values.Where(a => a?.ItemId != null && a.File != null).DistinctBy(a => a.ItemId);

    /// <summary>The ones on the monitors go to the top; one that was already there keeps its place among them.</summary>
    public static void Note(AppConfig c)
    {
        var now = Now(c).ToList();
        var ids = now.Select(a => a.ItemId).ToList();
        var before = c.Recent;
        var top = now.Select(a =>
        {
            int at = before.FindIndex(r => r.ItemId == a.ItemId);
            // one that comes back may be another version of itself (a new video of the scene, a new title)
            return (at: at < 0 ? -1 : at, item: Copy<RecentWallpaper>(a, r => r.Preview = PreviewOf(a)));
        }).OrderBy(x => x.at).Select(x => x.item);
        c.Recent = top.Concat(before.Where(r => r.ItemId != null && !ids.Contains(r.ItemId))).Take(Most).ToList();
    }

    /// <summary>What goes on this monitor; null when the wallpaper is not on the list or its file is gone.</summary>
    public static MonitorAssignment For(AppConfig c, string itemId, MonitorInfo m)
    {
        if (c.Recent.FirstOrDefault(r => r.ItemId == itemId) is not { } recent) return null;
        var a = Copy<MonitorAssignment>(recent, _ => { });
        a.MonitorName = m.Label;
        // a scene is a video made for one size: the one of this monitor when there is one, the one it had otherwise
        if (a.SceneId != null && c.ConvertedScenes.FirstOrDefault(x => x.SceneId == a.SceneId && x.MonitorWidth == m.Bounds.Width
                && x.MonitorHeight == m.Bounds.Height && File.Exists(x.Output)) is { } made)
            (a.File, a.ParallaxMargin, a.Audio) = (made.Output, made.Margin, made.Audio);
        return File.Exists(a.File) ? a : null;
    }

    static T Copy<T>(MonitorAssignment a, Action<T> then) where T : MonitorAssignment
    {
        var t = JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(a, a.GetType(), ConfigStore.Json), ConfigStore.Json);
        then(t);
        return t;
    }

    static string PreviewOf(MonitorAssignment a)
    {
        try
        {
            if (a.Type == WallpaperType.Image) return a.File;
            if (a.Package != null) return Packages.Inspect(a.Package)?.Preview;
            string folder = Path.GetDirectoryName(a.File);
            if (a.SceneId == null && WeProject.Load(folder)?.Preview is { Length: > 0 } name && Path.Combine(folder, name) is var file && File.Exists(file)) return file;
        }
        catch (Exception e) { Log.Write("no preview: " + e.Message); }
        return null;
    }
}
