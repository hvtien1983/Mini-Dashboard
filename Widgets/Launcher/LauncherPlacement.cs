using System.Windows;

namespace MiniDashboard.Widgets.Launcher;

public sealed record LauncherZone(Rect Bounds, IReadOnlyList<Rect> Tiles);
public readonly record struct LauncherPlacement(int GroupIndex, int Slot, Rect Marker)
{
    // Mọi hình cùng hệ toạ độ viewport. Tiles theo thứ tự trong collection, bao gồm margin.
    public static LauncherPlacement Find(IReadOnlyList<LauncherZone> zones, Point p, bool moving)
    {
        if (zones.Count == 0) throw new ArgumentException("Thiếu vùng thả.", nameof(zones));
        int group = 0;
        while (group + 1 < zones.Count && p.Y >= (zones[group].Bounds.Bottom + zones[group + 1].Bounds.Top) / 2)
            group++;
        var (bounds, tiles) = zones[group];
        if (!moving || tiles.Count == 0 || p.Y < tiles[0].Top || p.Y > tiles[^1].Bottom)
            return new(group, tiles.Count, bounds);

        int first = 0;
        while (first < tiles.Count)
        {
            int end = first + 1;
            double bottom = tiles[first].Bottom;
            while (end < tiles.Count && tiles[end].Top < bottom - 0.5)
            {
                bottom = Math.Max(bottom, tiles[end].Bottom);
                end++;
            }
            if (end < tiles.Count)
            {
                double nextTop = tiles[end].Top;
                // Khe ngang giữa hai hàng trỏ tới đúng một vị trí trong danh sách.
                if (p.Y >= bottom - 1 && p.Y <= nextTop + 1)
                    return new(group, end, new Rect(bounds.Left, (bottom + nextTop) / 2 - 1, bounds.Width, 2));
                if (p.Y > nextTop) { first = end; continue; }
            }

            int slot = first;
            while (slot < end && p.X >= tiles[slot].Left + tiles[slot].Width / 2) slot++;
            double x = slot == first ? tiles[first].Left : slot == end ? tiles[end - 1].Right
                : (tiles[slot - 1].Right + tiles[slot].Left) / 2;
            return new(group, slot, new Rect(x - 1, tiles[first].Top, 2, bottom - tiles[first].Top));
        }
        return new(group, tiles.Count, bounds);
    }
}
