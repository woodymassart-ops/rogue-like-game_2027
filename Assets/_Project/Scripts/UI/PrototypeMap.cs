using System;
using System.Collections.Generic;
using System.Linq;
using RogueLikeGame.Gameplay.Random;
using RogueLikeGame.Gameplay.Run;
using UnityEngine;
using UnityEngine.UIElements;
using static RogueLikeGame.UI.UiText;

namespace RogueLikeGame.UI
{
    public enum PlanWall { Top, Bottom, Left, Right }

    public enum PlanRoomStyle { Entry, Salon, Corridor, Chamber, Vault, Gallery, GrandHall, Throne }

    public readonly struct PlanPoint
    {
        public readonly float X;
        public readonly float Y;

        public PlanPoint(float x, float y)
        {
            X = x;
            Y = y;
        }
    }

    public readonly struct PlanDoor
    {
        public readonly PlanWall Wall;
        public readonly float Offset;
        public readonly float X;
        public readonly float Y;
        public readonly bool IsEntrance;

        public PlanDoor(PlanWall wall, float offset, float x, float y, bool isEntrance = false)
        {
            Wall = wall;
            Offset = offset;
            X = x;
            Y = y;
            IsEntrance = isEntrance;
        }
    }

    public sealed class PlanRoom
    {
        private readonly List<PlanDoor> _doors = new List<PlanDoor>();

        internal PlanRoom(int columnIndex, int doorIndex, int round, RoomKind kind, PlanRoomStyle style,
            float x, float y, float width, float height)
        {
            ColumnIndex = columnIndex;
            DoorIndex = doorIndex;
            Round = round;
            Kind = kind;
            Style = style;
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }

        public int ColumnIndex { get; }
        public int DoorIndex { get; }
        public int Round { get; }
        public RoomKind Kind { get; }
        public PlanRoomStyle Style { get; }
        public float X { get; internal set; }
        public float Y { get; internal set; }
        public float Width { get; }
        public float Height { get; }
        public float Left => X;
        public float Right => X + Width;
        public float Top => Y;
        public float Bottom => Y + Height;
        public float CenterX => X + Width * 0.5f;
        public float CenterY => Y + Height * 0.5f;
        public IReadOnlyList<PlanDoor> Doors => _doors;

        internal void ClearDoors() => _doors.Clear();
        internal void AddDoor(PlanDoor door) => _doors.Add(door);
    }

    public sealed class PlanCorridor
    {
        internal PlanCorridor(int fromColumn, int fromDoor, int toColumn, int toDoor,
            PlanDoor startDoor, PlanDoor endDoor, IReadOnlyList<PlanPoint> points)
        {
            FromColumn = fromColumn;
            FromDoor = fromDoor;
            ToColumn = toColumn;
            ToDoor = toDoor;
            StartDoor = startDoor;
            EndDoor = endDoor;
            Points = points;
        }

        public int FromColumn { get; }
        public int FromDoor { get; }
        public int ToColumn { get; }
        public int ToDoor { get; }
        public PlanDoor StartDoor { get; }
        public PlanDoor EndDoor { get; }
        public IReadOnlyList<PlanPoint> Points { get; }
    }

    public readonly struct PlanWindow
    {
        public readonly PlanWall Wall;
        public readonly float X;
        public readonly float Y;
        public readonly float Span;

        public PlanWindow(PlanWall wall, float x, float y, float span)
        {
            Wall = wall;
            X = x;
            Y = y;
            Span = span;
        }
    }

    public sealed class PlanLayout
    {
        private readonly PlanRoom[,] _grid;
        private readonly Dictionary<(int, int, int, int), PlanCorridor> _byEdge;

        internal PlanLayout(ulong seed, int act, int columnCount,
            float floorLeft, float floorTop, float floorRight, float floorBottom,
            IReadOnlyList<PlanRoom> rooms, PlanRoom[,] grid,
            IReadOnlyList<PlanCorridor> corridors, IReadOnlyList<PlanWindow> windows,
            IReadOnlyList<float> roundMarkerY)
        {
            Seed = seed;
            Act = act;
            ColumnCount = columnCount;
            FloorLeft = floorLeft;
            FloorTop = floorTop;
            FloorRight = floorRight;
            FloorBottom = floorBottom;
            Rooms = rooms;
            _grid = grid;
            Corridors = corridors;
            Windows = windows;
            RoundMarkerY = roundMarkerY;
            _byEdge = new Dictionary<(int, int, int, int), PlanCorridor>(corridors.Count);
            foreach (var corridor in corridors)
                _byEdge[(corridor.FromColumn, corridor.FromDoor, corridor.ToColumn, corridor.ToDoor)] = corridor;
        }

        public ulong Seed { get; }
        public int Act { get; }
        public int ColumnCount { get; }
        public float FloorLeft { get; }
        public float FloorTop { get; }
        public float FloorRight { get; }
        public float FloorBottom { get; }
        public IReadOnlyList<PlanRoom> Rooms { get; }
        public IReadOnlyList<PlanCorridor> Corridors { get; }
        public IReadOnlyList<PlanWindow> Windows { get; }
        public IReadOnlyList<float> RoundMarkerY { get; }

        public PlanRoom Room(int columnIndex, int doorIndex) => _grid[columnIndex, doorIndex];

        public PlanCorridor Corridor(int fromColumn, int fromDoor, int toColumn, int toDoor) =>
            _byEdge.TryGetValue((fromColumn, fromDoor, toColumn, toDoor), out var corridor) ? corridor : null;

        public PlanPoint SamplePawnPath(int fromColumn, int fromDoor, int toColumn, int toDoor, float fraction)
        {
            var endRoom = Room(toColumn, toDoor);
            if (fromColumn < 0)
            {
                var porch = new PlanPoint(endRoom.CenterX, Math.Min(FloorBottom, endRoom.Bottom + 0.045f));
                var center = new PlanPoint(endRoom.CenterX, endRoom.CenterY);
                return ManorPlan.SamplePolyline(new[] { porch, center }, fraction);
            }
            var startRoom = Room(fromColumn, fromDoor);
            var corridor = Corridor(fromColumn, fromDoor, toColumn, toDoor);
            var path = new List<PlanPoint>((corridor?.Points.Count ?? 0) + 2)
            {
                new PlanPoint(startRoom.CenterX, startRoom.CenterY)
            };
            if (corridor != null)
            {
                for (int i = 0; i < corridor.Points.Count; i++)
                    path.Add(corridor.Points[i]);
            }
            path.Add(new PlanPoint(endRoom.CenterX, endRoom.CenterY));
            return ManorPlan.SamplePolyline(path, fraction);
        }
    }

    public static class ManorPlan
    {
        public const float RowPitchPx = 122f;
        public const float FloorLeft = 0.056f;
        public const float FloorRight = 0.972f;
        public const float FloorTop = 0.026f;
        public const float FloorBottom = 0.974f;
        public const float WallPadX = 0.022f;
        public const float WallPadY = 0.015f;
        public const float MinRoomWidth = 0.095f;
        public const float MinRoomHeightRowUnits = 0.42f;
        public const float MinRoomGapX = 0.042f;
        public const float CorridorClearX = 0.019f;
        public const float CorridorHalfX = 0.0080f;
        public const float CorridorHalfRowUnits = 0.032f;

        private const float InnerLeft = FloorLeft + WallPadX;
        private const float InnerRight = FloorRight - WallPadX;
        private const float InnerWidth = InnerRight - InnerLeft;
        private const float InnerTop = FloorTop + WallPadY;
        private const float InnerBottom = FloorBottom - WallPadY;
        private const float InnerHeight = InnerBottom - InnerTop;
        private const float RoomCorridorClearRowUnits = 0.054f;
        private const float TrackPitchRowUnits = 0.080f;

        public static float GraphHeight(int columnCount) => columnCount * RowPitchPx;

        public static bool Revealed(MapColumn column, int index, int round, string route,
            IReadOnlyList<int> exits) =>
            column.Doors[index] is RoomKind.MiniBoss or RoomKind.FinalBoss ||
            (column.Round <= round && route[column.Round - 1] == '0' + index) ||
            (column.Round == round + 1 && exits.Contains(index));

        // Pourcentage horizontal de centre d'une salle, conservé pour compatibilité.
        public static int CenterPercent(ulong seed, MapColumn column, int index)
        {
            var layout = Build(ManorMap.Generate(seed), column.Act);
            var room = layout.Room(column.Local - 1, index);
            return (int)Math.Round(room.CenterX * 100f);
        }

        public static Texture2D Scene(RoomKind kind) =>
            kind is RoomKind.Mystery or RoomKind.Rest or RoomKind.Merchant or RoomKind.Treasure
                ? Resources.Load<Texture2D>("Manor/Scene" + kind) : null;

        public static PlanPoint SamplePolyline(IReadOnlyList<PlanPoint> points, float fraction)
        {
            if (points == null || points.Count == 0) return default;
            if (points.Count == 1 || fraction <= 0f) return points[0];
            if (fraction >= 1f) return points[points.Count - 1];

            float total = 0f;
            for (int i = 1; i < points.Count; i++)
                total += Distance(points[i - 1], points[i]);
            if (total <= 1e-6f) return points[points.Count - 1];

            float target = fraction * total;
            float walked = 0f;
            for (int i = 1; i < points.Count; i++)
            {
                float seg = Distance(points[i - 1], points[i]);
                if (walked + seg >= target && seg > 1e-6f)
                {
                    float t = (target - walked) / seg;
                    return new PlanPoint(
                        points[i - 1].X + (points[i].X - points[i - 1].X) * t,
                        points[i - 1].Y + (points[i].Y - points[i - 1].Y) * t);
                }
                walked += seg;
            }
            return points[points.Count - 1];
        }

        private static float Distance(PlanPoint a, PlanPoint b)
        {
            float dx = b.X - a.X;
            float dy = b.Y - a.Y;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        /// <summary>
        /// Construit un plan d'étage de manoir organique et déterministe (pièces de tailles variées,
        /// décalages sans symétrie, couloirs coudés sans chevauchement, portes sur les murs et fenêtres).
        /// </summary>
        public static PlanLayout Build(ManorMap map, int act)
        {
            var columns = map.Act(act).ToArray();
            int n = columns.Length;
            float rowUnit = InnerHeight / n;
            var rng = new Pcg32(map.Seed, 0x504C414E32UL).Fork("plan-acte-" + act);

            // Compter les degrés entrants et sortants de chaque pièce pour garantir l'espace des portes.
            var inDegree = new int[n, 4];
            var outDegree = new int[n, 4];
            for (int i = 0; i < n - 1; i++)
            {
                for (int a = 0; a < columns[i].Doors.Count; a++)
                {
                    var exits = columns[i].Exits(a);
                    outDegree[i, a] = exits.Count;
                    foreach (int b in exits) inDegree[i + 1, b]++;
                }
            }

            // 1. Tailles et styles architecturaux par nature de salle et par graine.
            var widths = new float[n][];
            var heightsRow = new float[n][];
            var styles = new PlanRoomStyle[n][];
            int combatToggle = rng.NextInt(2);

            for (int i = 0; i < n; i++)
            {
                int count = columns[i].Doors.Count;
                widths[i] = new float[count];
                heightsRow[i] = new float[count];
                styles[i] = new PlanRoomStyle[count];

                for (int j = 0; j < count; j++)
                {
                    var kind = columns[i].Doors[j];
                    var (w, h, style) = RoomMetrics(kind, i == 0, ref combatToggle, rng);
                    int maxDeg = Math.Max(inDegree[i, j], outDegree[i, j]);
                    if (maxDeg >= 3 && w < 0.114f) w = 0.114f;
                    widths[i][j] = w;
                    heightsRow[i][j] = h;
                    styles[i][j] = style;
                }

                // Ajuster uniquement l'excédent au-dessus du minimum si 4 pièces larges tombent ensemble.
                float maxSumW = InnerWidth - Math.Max(0, count - 1) * MinRoomGapX - 0.04f;
                float sumW = 0f;
                for (int j = 0; j < count; j++) sumW += widths[i][j];
                if (sumW > maxSumW)
                {
                    float baseSum = count * MinRoomWidth;
                    float ratio = Math.Max(0f, (maxSumW - baseSum) / Math.Max(0.001f, sumW - baseSum));
                    for (int j = 0; j < count; j++)
                        widths[i][j] = MinRoomWidth + (widths[i][j] - MinRoomWidth) * ratio;
                }
            }

            // 2. Placement horizontal asymétrique (aile ouest <-> aile est, jamais de pyramide).
            bool westToEast = rng.NextBool();
            var posX = new float[n][];
            for (int i = 0; i < n; i++)
            {
                int count = columns[i].Doors.Count;
                posX[i] = PlaceRowX(count, widths[i], i, n, westToEast, rng);
            }

            // 3. Décalage vertical marqué en vague architecturale (casse tout alignement en rangées).
            var colCenterRow = new float[n];
            for (int i = 0; i < n; i++)
                colCenterRow[i] = (n - 0.5f) - i;

            var grid = new PlanRoom[n, 4];
            var rooms = new List<PlanRoom>(24);
            var roomStagger = new float[n][];
            int wavePhase = rng.NextBool() ? 1 : -1;

            for (int i = 0; i < n; i++)
            {
                int count = columns[i].Doors.Count;
                roomStagger[i] = new float[count];

                for (int j = 0; j < count; j++)
                {
                    float h = heightsRow[i][j];
                    float maxDy = Math.Max(0.11f, Math.Min(0.195f, 0.425f - h * 0.5f));
                    float dy;
                    if (count == 1)
                    {
                        dy = (rng.NextInt(7) - 3) * 0.014f;
                        if (i == 0) dy = Math.Abs(dy);
                        if (i == n - 1) dy = -Math.Abs(dy);
                    }
                    else
                    {
                        // Vague cohérente d'une colonne à l'autre + décalage organique par pièce :
                        // les pièces d'une même colonne ne s'alignent jamais, tout en préservant l'espace des couloirs.
                        int sign = (j % 2 == 0) ? wavePhase : -wavePhase;
                        if (count == 4 && j == 3) sign = wavePhase;
                        float jitter = (rng.NextInt(21) - 10) * 0.004f;
                        dy = Clamp(sign * maxDy * (0.84f + rng.NextInt(16) * 0.01f) + jitter, -maxDy, maxDy);
                    }
                    roomStagger[i][j] = dy;
                }

                if (count >= 2)
                {
                    for (int j = 1; j < count; j++)
                    {
                        if (Math.Abs(roomStagger[i][j] - roomStagger[i][j - 1]) < 0.20f)
                        {
                            float h = heightsRow[i][j];
                            float maxDy = Math.Max(0.12f, Math.Min(0.195f, 0.425f - h * 0.5f));
                            roomStagger[i][j] = roomStagger[i][j - 1] >= 0 ? -maxDy * 0.92f : maxDy * 0.92f;
                        }
                    }
                }

                for (int j = 0; j < count; j++)
                {
                    float hNorm = heightsRow[i][j] * rowUnit;
                    float cy = InnerTop + (colCenterRow[i] + roomStagger[i][j]) * rowUnit;
                    float y = Clamp(cy - hNorm * 0.5f, InnerTop, InnerBottom - hNorm);
                    var room = new PlanRoom(i, j, columns[i].Round, columns[i].Doors[j], styles[i][j],
                        posX[i][j], y, widths[i][j], hNorm);
                    grid[i, j] = room;
                    rooms.Add(room);
                }
            }

            // 4. Relaxation déterministe ciblée, suivie d'une passe finale figée garantissant des portes exactes.
            for (int iter = 0; iter < 20; iter++)
            {
                var routeRng = new Pcg32(map.Seed, 0x524F555445UL).Fork("route-" + act);
                RouteCorridors(columns, grid, rowUnit, colCenterRow, routeRng, allowRelax: true, out bool relaxed);
                if (!relaxed) break;
            }
            var finalRng = new Pcg32(map.Seed, 0x524F555445UL).Fork("route-" + act);
            var corridors = RouteCorridors(columns, grid, rowUnit, colCenterRow, finalRng, allowRelax: false, out _);

            // 5. Repères discrets de rounds sur le bord gauche (moyenne verticale des pièces de la colonne).
            var roundMarkerY = new float[n];
            for (int i = 0; i < n; i++)
            {
                float sumY = 0f;
                int count = columns[i].Doors.Count;
                for (int j = 0; j < count; j++) sumY += grid[i, j].CenterY;
                roundMarkerY[i] = sumY / count;
            }

            // 6. Fenêtres architecturales sur le contour extérieur du manoir.
            var windows = BuildWindows(grid[0, 0], grid[n - 1, 0], rng);

            return new PlanLayout(map.Seed, act, n, FloorLeft, FloorTop, FloorRight, FloorBottom,
                rooms, grid, corridors, windows, roundMarkerY);
        }

        private static (float width, float heightRow, PlanRoomStyle style) RoomMetrics(
            RoomKind kind, bool isEntry, ref int combatToggle, Pcg32 rng)
        {
            switch (kind)
            {
                case RoomKind.Treasure:
                    return (0.095f + rng.NextInt(6) * 0.0010f,
                        0.42f + rng.NextInt(4) * 0.010f,
                        PlanRoomStyle.Vault);
                case RoomKind.MiniBoss:
                    return (0.250f + rng.NextInt(14) * 0.0025f,
                        0.60f + rng.NextInt(6) * 0.010f,
                        PlanRoomStyle.GrandHall);
                case RoomKind.FinalBoss:
                    return (0.268f + rng.NextInt(14) * 0.0025f,
                        0.62f + rng.NextInt(6) * 0.010f,
                        PlanRoomStyle.Throne);
                case RoomKind.Vigil:
                    return (0.210f + rng.NextInt(12) * 0.0025f,
                        0.48f + rng.NextInt(5) * 0.010f,
                        PlanRoomStyle.Gallery);
                case RoomKind.Elite:
                    return (0.168f + rng.NextInt(12) * 0.0025f,
                        0.52f + rng.NextInt(6) * 0.010f,
                        PlanRoomStyle.GrandHall);
                case RoomKind.Merchant:
                    return (0.164f + rng.NextInt(12) * 0.0024f,
                        0.44f + rng.NextInt(5) * 0.010f,
                        PlanRoomStyle.Salon);
                case RoomKind.Rest:
                    return (0.118f + rng.NextInt(10) * 0.0020f,
                        0.50f + rng.NextInt(5) * 0.010f,
                        PlanRoomStyle.Chamber);
                case RoomKind.Mystery:
                    return (0.096f + rng.NextInt(8) * 0.0012f,
                        0.58f + rng.NextInt(6) * 0.010f,
                        PlanRoomStyle.Corridor);
                default:
                    if (isEntry)
                    {
                        return (0.190f + rng.NextInt(13) * 0.0024f,
                            0.46f + rng.NextInt(5) * 0.010f,
                            PlanRoomStyle.Entry);
                    }
                    // Alterner salons larges et couloirs étroits de façon déterministe.
                    bool wideSalon = (combatToggle++ & 1) == 0 ? rng.NextInt(4) != 0 : rng.NextInt(4) == 0;
                    if (wideSalon)
                    {
                        return (0.176f + rng.NextInt(13) * 0.0024f,
                            0.42f + rng.NextInt(5) * 0.010f,
                            PlanRoomStyle.Salon);
                    }
                    return (0.096f + rng.NextInt(8) * 0.0012f,
                        0.58f + rng.NextInt(6) * 0.010f,
                        PlanRoomStyle.Corridor);
            }
        }

        private static float[] PlaceRowX(int count, float[] widths, int colIndex, int totalCols,
            bool westToEast, Pcg32 rng)
        {
            var xs = new float[count];
            if (count == 1)
            {
                // Entrée et Boss/Escalier décalés sur des ailes opposées, jamais centrés en pyramide.
                float w = widths[0];
                float minX = InnerLeft + 0.04f;
                float maxX = InnerRight - w - 0.04f;
                float targetCenter;
                if (colIndex == 0)
                    targetCenter = westToEast ? 0.28f + rng.NextInt(13) * 0.01f : 0.60f + rng.NextInt(13) * 0.01f;
                else if (colIndex == totalCols - 1)
                    targetCenter = westToEast ? 0.59f + rng.NextInt(13) * 0.01f : 0.29f + rng.NextInt(13) * 0.01f;
                else
                    targetCenter = westToEast ? 0.36f + rng.NextInt(12) * 0.01f : 0.52f + rng.NextInt(12) * 0.01f;
                xs[0] = Clamp(targetCenter - w * 0.5f, minX, maxX);
                return xs;
            }

            float sumW = 0f;
            for (int j = 0; j < count; j++) sumW += widths[j];
            float fixedGaps = (count - 1) * MinRoomGapX;
            float slack = Math.Max(0f, InnerWidth - sumW - fixedGaps);

            // Répartir le jeu horizontal en poches inégales (marges et écarts asymétriques).
            var weights = new float[count + 1];
            float progress = totalCols > 1 ? (float)colIndex / (totalCols - 1) : 0.5f;
            bool leanRight = westToEast ? (colIndex % 2 == 1 || progress > 0.55f) : (colIndex % 2 == 0 && progress < 0.45f);

            for (int k = 0; k < weights.Length; k++)
                weights[k] = 0.35f + rng.NextInt(100) * 0.012f;

            // Accentuer le décalage d'aile pour casser la symétrie gauche/droite.
            if (leanRight)
            {
                weights[0] *= 1.85f;
                weights[count] *= 0.45f;
            }
            else
            {
                weights[0] *= 0.45f;
                weights[count] *= 1.85f;
            }

            // Sur 2 salles, éviter un placement symétrique autour du centre.
            if (count == 2)
            {
                weights[1] = Math.Max(weights[1], 0.95f + rng.NextInt(45) * 0.01f);
                if (Math.Abs(weights[0] - weights[2]) < 0.55f)
                {
                    if (leanRight) weights[0] += 0.65f;
                    else weights[2] += 0.65f;
                }
            }
            else if (count == 3 && Math.Abs(weights[1] - weights[2]) < 0.35f)
            {
                if (rng.NextBool()) weights[1] += 0.55f;
                else weights[2] += 0.55f;
            }

            float weightSum = 0f;
            for (int k = 0; k < weights.Length; k++) weightSum += weights[k];

            float cursor = InnerLeft + slack * (weights[0] / weightSum);
            for (int j = 0; j < count; j++)
            {
                xs[j] = Clamp(cursor, InnerLeft, InnerRight - widths[j]);
                cursor = xs[j] + widths[j];
                if (j + 1 < count)
                    cursor += MinRoomGapX + slack * (weights[j + 1] / weightSum);
            }
            return xs;
        }

        private sealed class PendingEdge
        {
            public int FromDoor;
            public int ToDoor;
            public PlanRoom From;
            public PlanRoom To;
            public bool IsLeftElbow;
            public bool IsRightElbow;
            public PlanDoor StartDoor;
            public PlanDoor EndDoor;
            public float YCeiling;
            public float YFloor;
            public float YMid;
            public bool Straight;
        }

        private static List<PlanCorridor> RouteCorridors(MapColumn[] columns, PlanRoom[,] grid,
            float rowUnit, float[] colCenterRow, Pcg32 rng, bool allowRelax, out bool relaxed)
        {
            int n = columns.Length;
            relaxed = false;
            float clearY = RoomCorridorClearRowUnits * rowUnit;
            float pitchY = TrackPitchRowUnits * rowUnit;
            float sideClearX = CorridorClearX + 0.012f;

            for (int i = 0; i < n; i++)
            for (int j = 0; j < columns[i].Doors.Count; j++)
                grid[i, j].ClearDoors();

            // Porte d'entrée extérieure au bas de la première salle.
            var entryRoom = grid[0, 0];
            entryRoom.AddDoor(new PlanDoor(PlanWall.Bottom, 0.50f, entryRoom.CenterX, entryRoom.Bottom, isEntrance: true));

            var result = new List<PlanCorridor>(32);

            for (int i = 0; i < n - 1; i++)
            {
                var lowerCol = columns[i];
                var upperCol = columns[i + 1];
                int lowerCount = lowerCol.Doors.Count;
                int upperCount = upperCol.Doors.Count;

                // Lister les liaisons dans l'ordre lexicographique (a, b) : ordre strictement croissant des deux côtés.
                var edges = new List<PendingEdge>(6);
                for (int a = 0; a < lowerCount; a++)
                {
                    foreach (int b in lowerCol.Exits(a))
                    {
                        edges.Add(new PendingEdge
                        {
                            FromDoor = a,
                            ToDoor = b,
                            From = grid[i, a],
                            To = grid[i + 1, b]
                        });
                    }
                }

                // Calculer la limite haute des salles inférieures et basse des salles supérieures.
                float maxUpperBottom = InnerTop;
                for (int b = 0; b < upperCount; b++)
                    maxUpperBottom = Math.Max(maxUpperBottom, grid[i + 1, b].Bottom);
                float minLowerTop = InnerBottom;
                for (int a = 0; a < lowerCount; a++)
                    minLowerTop = Math.Min(minLowerTop, grid[i, a].Top);

                // Repérer les sorties latérales en L sur l'Entrée (col 0) et le Boss/Escalier (col unique haute).
                var outTopLists = new List<PendingEdge>[lowerCount];
                var inBotLists = new List<PendingEdge>[upperCount];
                for (int a = 0; a < lowerCount; a++) outTopLists[a] = new List<PendingEdge>(3);
                for (int b = 0; b < upperCount; b++) inBotLists[b] = new List<PendingEdge>(3);

                bool entryFanOut = i == 0 && lowerCount == 1 && edges.Count >= 2;
                bool bossFanIn = upperCount == 1 && lowerCount == 2 && edges.Count == 2;

                if (entryFanOut)
                {
                    var leftEdge = edges[0];
                    if (leftEdge.To.CenterX < leftEdge.From.Left - sideClearX &&
                        leftEdge.From.CenterY > maxUpperBottom + clearY)
                        leftEdge.IsLeftElbow = true;

                    var rightEdge = edges[edges.Count - 1];
                    if (rightEdge.To.CenterX > rightEdge.From.Right + sideClearX &&
                        rightEdge.From.CenterY > maxUpperBottom + clearY)
                        rightEdge.IsRightElbow = true;
                }
                else if (bossFanIn)
                {
                    var leftEdge = edges[0];
                    if (leftEdge.From.CenterX < leftEdge.To.Left - sideClearX &&
                        leftEdge.To.CenterY < minLowerTop - clearY)
                        leftEdge.IsLeftElbow = true;

                    var rightEdge = edges[1];
                    if (rightEdge.From.CenterX > rightEdge.To.Right + sideClearX &&
                        rightEdge.To.CenterY < minLowerTop - clearY)
                        rightEdge.IsRightElbow = true;
                }

                foreach (var edge in edges)
                {
                    bool fromSide = entryFanOut && (edge.IsLeftElbow || edge.IsRightElbow);
                    bool toSide = bossFanIn && (edge.IsLeftElbow || edge.IsRightElbow);
                    if (!fromSide) outTopLists[edge.FromDoor].Add(edge);
                    if (!toSide) inBotLists[edge.ToDoor].Add(edge);
                }

                // Assigner les positions exactes des portes sur les murs hauts et bas.
                for (int a = 0; a < lowerCount; a++)
                {
                    var list = outTopLists[a];
                    var room = grid[i, a];
                    for (int k = 0; k < list.Count; k++)
                    {
                        float offset = DoorWallOffset(list.Count, k, room, list[k].To.CenterX, rng);
                        float dx = room.Left + room.Width * offset;
                        list[k].StartDoor = new PlanDoor(PlanWall.Top, offset, dx, room.Top);
                    }
                }
                for (int b = 0; b < upperCount; b++)
                {
                    var list = inBotLists[b];
                    var room = grid[i + 1, b];
                    for (int k = 0; k < list.Count; k++)
                    {
                        float offset = DoorWallOffset(list.Count, k, room, list[k].From.CenterX, rng);
                        float dx = room.Left + room.Width * offset;
                        list[k].EndDoor = new PlanDoor(PlanWall.Bottom, offset, dx, room.Bottom);
                    }
                }

                // Assigner les portes latérales pour les couloirs en L (Entrée / Boss).
                foreach (var edge in edges)
                {
                    if (entryFanOut && (edge.IsLeftElbow || edge.IsRightElbow))
                    {
                        float vOff = 0.48f + (rng.NextInt(5) - 2) * 0.03f;
                        float dy = edge.From.Top + edge.From.Height * vOff;
                        var wall = edge.IsLeftElbow ? PlanWall.Left : PlanWall.Right;
                        float dx = edge.IsLeftElbow ? edge.From.Left : edge.From.Right;
                        edge.StartDoor = new PlanDoor(wall, vOff, dx, dy);
                    }
                    else if (bossFanIn && (edge.IsLeftElbow || edge.IsRightElbow))
                    {
                        float vOff = 0.50f + (rng.NextInt(5) - 2) * 0.03f;
                        float dy = edge.To.Top + edge.To.Height * vOff;
                        var wall = edge.IsLeftElbow ? PlanWall.Left : PlanWall.Right;
                        float dx = edge.IsLeftElbow ? edge.To.Left : edge.To.Right;
                        edge.EndDoor = new PlanDoor(wall, vOff, dx, dy);
                    }
                }

                // Séparer les couloirs en L et les couloirs en Z.
                var zEdges = new List<PendingEdge>(edges.Count);
                foreach (var edge in edges)
                {
                    bool isL = (entryFanOut || bossFanIn) && (edge.IsLeftElbow || edge.IsRightElbow);
                    if (!isL) zEdges.Add(edge);
                }

                // Ajuster les quasi-alignements pour éviter les micro-coudes disgracieux.
                foreach (var edge in zEdges)
                {
                    float dx = Math.Abs(edge.StartDoor.X - edge.EndDoor.X);
                    if (dx < 0.018f)
                    {
                        bool singleStart = outTopLists[edge.FromDoor].Count == 1;
                        bool singleEnd = inBotLists[edge.ToDoor].Count == 1;
                        if (singleStart && singleEnd)
                        {
                            float midX = (edge.StartDoor.X + edge.EndDoor.X) * 0.5f;
                            if (midX >= edge.From.Left + edge.From.Width * 0.20f &&
                                midX <= edge.From.Right - edge.From.Width * 0.20f &&
                                midX >= edge.To.Left + edge.To.Width * 0.20f &&
                                midX <= edge.To.Right - edge.To.Width * 0.20f)
                            {
                                edge.StartDoor = new PlanDoor(PlanWall.Top, (midX - edge.From.Left) / edge.From.Width, midX, edge.From.Top);
                                edge.EndDoor = new PlanDoor(PlanWall.Bottom, (midX - edge.To.Left) / edge.To.Width, midX, edge.To.Bottom);
                                edge.Straight = true;
                            }
                        }
                        else if (singleStart && edge.EndDoor.X >= edge.From.Left + edge.From.Width * 0.20f &&
                                 edge.EndDoor.X <= edge.From.Right - edge.From.Width * 0.20f)
                        {
                            float x = edge.EndDoor.X;
                            edge.StartDoor = new PlanDoor(PlanWall.Top, (x - edge.From.Left) / edge.From.Width, x, edge.From.Top);
                            edge.Straight = true;
                        }
                        else if (singleEnd && edge.StartDoor.X >= edge.To.Left + edge.To.Width * 0.20f &&
                                 edge.StartDoor.X <= edge.To.Right - edge.To.Width * 0.20f)
                        {
                            float x = edge.StartDoor.X;
                            edge.EndDoor = new PlanDoor(PlanWall.Bottom, (x - edge.To.Left) / edge.To.Width, x, edge.To.Bottom);
                            edge.Straight = true;
                        }
                    }
                }

                // Calculer la fenêtre verticale sans obstacle [YCeiling, YFloor] de chaque couloir en Z.
                float sepPad = (CorridorHalfRowUnits + 0.012f) * rowUnit;
                float upperSepY = InnerTop + colCenterRow[i + 1] * rowUnit + sepPad;
                float lowerSepY = InnerTop + colCenterRow[i] * rowUnit - sepPad;
                float padX = CorridorClearX * 0.75f;

                foreach (var edge in zEdges)
                {
                    float xMin = Math.Min(edge.StartDoor.X, edge.EndDoor.X) - padX;
                    float xMax = Math.Max(edge.StartDoor.X, edge.EndDoor.X) + padX;
                    float yCeiling = Math.Max(upperSepY, edge.To.Bottom + clearY);
                    float yFloor = Math.Min(lowerSepY, edge.From.Top - clearY);

                    for (int b = 0; b < upperCount; b++)
                    {
                        var room = grid[i + 1, b];
                        if (room.Right >= xMin && room.Left <= xMax)
                            yCeiling = Math.Max(yCeiling, room.Bottom + clearY);
                    }
                    for (int a = 0; a < lowerCount; a++)
                    {
                        var room = grid[i, a];
                        if (room.Right >= xMin && room.Left <= xMax)
                            yFloor = Math.Min(yFloor, room.Top - clearY);
                    }

                    edge.YCeiling = yCeiling;
                    edge.YFloor = yFloor;
                }

                // Routage rivière (River Routing) : ordre vertical acyclique sans croisement ni recouvrement.
                int m = zEdges.Count;
                var above = new List<int>[m];
                for (int k = 0; k < m; k++) above[k] = new List<int>(m);

                for (int k = 0; k < m; k++)
                {
                    var ek = zEdges[k];
                    if (ek.Straight) continue;
                    float dxk = ek.EndDoor.X - ek.StartDoor.X;
                    if (Math.Abs(dxk) <= 1e-4f) continue;

                    for (int l = k + 1; l < m; l++)
                    {
                        var el = zEdges[l];
                        if (el.Straight) continue;
                        float dxl = el.EndDoor.X - el.StartDoor.X;
                        if (Math.Abs(dxl) <= 1e-4f) continue;

                        if (dxk > 0f && dxl > 0f && ek.EndDoor.X + CorridorClearX >= el.StartDoor.X)
                        {
                            // Deux couloirs vers la droite : k passe au-dessus de l (yMid[k] < yMid[l]).
                            if (!CanReach(above, l, k)) above[k].Add(l);
                        }
                        else if (dxk < 0f && dxl < 0f && ek.StartDoor.X + CorridorClearX >= el.EndDoor.X)
                        {
                            // Deux couloirs vers la gauche : l passe au-dessus de k (yMid[l] < yMid[k]).
                            if (!CanReach(above, k, l)) above[l].Add(k);
                        }
                    }
                }

                // Propagation des bornes minY / maxY sur le DAG des pistes.
                var minY = new float[m];
                var maxY = new float[m];
                for (int k = 0; k < m; k++)
                {
                    minY[k] = zEdges[k].YCeiling;
                    maxY[k] = zEdges[k].YFloor;
                }
                for (int pass = 0; pass < m; pass++)
                {
                    for (int u = 0; u < m; u++)
                    {
                        foreach (int v in above[u])
                        {
                            if (minY[v] < minY[u] + pitchY) minY[v] = minY[u] + pitchY;
                            if (maxY[u] > maxY[v] - pitchY) maxY[u] = maxY[v] - pitchY;
                        }
                    }
                }

                // Si un canal manque de hauteur, ne décaler que les pièces en cause dans leur propre bande.
                if (allowRelax)
                {
                    float upperMinTop = Math.Max(InnerTop, InnerTop + (colCenterRow[i + 1] - 0.42f) * rowUnit);
                    float lowerMaxBot = Math.Min(InnerBottom, InnerTop + (colCenterRow[i] + 0.42f) * rowUnit);
                    float worstDeficit = 0f;
                    for (int k = 0; k < m; k++)
                    {
                        if (!zEdges[k].Straight && minY[k] > maxY[k])
                        {
                            float deficit = minY[k] - maxY[k];
                            worstDeficit = Math.Max(worstDeficit, deficit);
                            float push = deficit * 0.48f + 0.002f;
                            float xMin = Math.Min(zEdges[k].StartDoor.X, zEdges[k].EndDoor.X) - padX;
                            float xMax = Math.Max(zEdges[k].StartDoor.X, zEdges[k].EndDoor.X) + padX;
                            for (int b = 0; b < upperCount; b++)
                            {
                                var room = grid[i + 1, b];
                                if (room.Right >= xMin && room.Left <= xMax)
                                    room.Y = Math.Max(upperMinTop, room.Y - push);
                            }
                            for (int a = 0; a < lowerCount; a++)
                            {
                                var room = grid[i, a];
                                if (room.Right >= xMin && room.Left <= xMax)
                                    room.Y = Math.Min(lowerMaxBot - room.Height, room.Y + push);
                            }
                        }
                    }
                    if (worstDeficit > 0.0005f) relaxed = true;
                }

                // Choisir la cote Y de chaque coude dans son intervalle valide (compression douce en dernier recours).
                float effectivePitch = pitchY;
                if (!allowRelax)
                {
                    float minSafePitch = (CorridorHalfRowUnits * 2f + 0.004f) * rowUnit;
                    for (int k = 0; k < m; k++)
                    {
                        if (!zEdges[k].Straight && minY[k] > maxY[k])
                        {
                            effectivePitch = minSafePitch;
                            for (int u = 0; u < m; u++)
                            {
                                minY[u] = zEdges[u].YCeiling;
                                maxY[u] = zEdges[u].YFloor;
                            }
                            for (int pass = 0; pass < m; pass++)
                            for (int u = 0; u < m; u++)
                            foreach (int v in above[u])
                            {
                                if (minY[v] < minY[u] + effectivePitch) minY[v] = minY[u] + effectivePitch;
                                if (maxY[u] > maxY[v] - effectivePitch) maxY[u] = maxY[v] - effectivePitch;
                            }
                            break;
                        }
                    }
                }
                var order = TopologicalOrder(m, above);
                var assigned = new float[m];
                for (int idx = 0; idx < m; idx++)
                {
                    int k = order[idx];
                    float lo = minY[k];
                    float hi = Math.Max(lo, maxY[k]);
                    for (int p = 0; p < m; p++)
                        if (above[p].Contains(k))
                            lo = Math.Max(lo, assigned[p] + effectivePitch);
                    if (hi < lo) hi = lo;
                    float frac = 0.35f + rng.NextInt(31) * 0.01f;
                    assigned[k] = lo + (hi - lo) * frac;
                    zEdges[k].YMid = assigned[k];
                }

                // Construire les portes finales et les polylignes orthogonales.
                foreach (var edge in edges)
                {
                    edge.From.AddDoor(edge.StartDoor);
                    edge.To.AddDoor(edge.EndDoor);

                    var pts = new List<PlanPoint>(4);
                    var s = new PlanPoint(edge.StartDoor.X, edge.StartDoor.Y);
                    var e = new PlanPoint(edge.EndDoor.X, edge.EndDoor.Y);
                    pts.Add(s);

                    if (entryFanOut && (edge.IsLeftElbow || edge.IsRightElbow))
                    {
                        pts.Add(new PlanPoint(e.X, s.Y));
                    }
                    else if (bossFanIn && (edge.IsLeftElbow || edge.IsRightElbow))
                    {
                        pts.Add(new PlanPoint(s.X, e.Y));
                    }
                    else if (!edge.Straight)
                    {
                        pts.Add(new PlanPoint(s.X, edge.YMid));
                        pts.Add(new PlanPoint(e.X, edge.YMid));
                    }

                    pts.Add(e);
                    result.Add(new PlanCorridor(i, edge.FromDoor, i + 1, edge.ToDoor,
                        edge.StartDoor, edge.EndDoor, pts));
                }
            }

            return result;
        }

        private static bool CanReach(List<int>[] edges, int start, int target)
        {
            if (start == target) return true;
            var stack = new Stack<int>();
            var seen = new bool[edges.Length];
            stack.Push(start);
            seen[start] = true;
            while (stack.Count > 0)
            {
                int u = stack.Pop();
                foreach (int v in edges[u])
                {
                    if (v == target) return true;
                    if (!seen[v])
                    {
                        seen[v] = true;
                        stack.Push(v);
                    }
                }
            }
            return false;
        }

        private static int[] TopologicalOrder(int count, List<int>[] edges)
        {
            var indeg = new int[count];
            for (int u = 0; u < count; u++)
                foreach (int v in edges[u]) indeg[v]++;

            var order = new List<int>(count);
            var visited = new bool[count];
            for (int step = 0; step < count; step++)
            {
                int pick = -1;
                for (int u = 0; u < count; u++)
                {
                    if (!visited[u] && indeg[u] == 0)
                    {
                        pick = u;
                        break;
                    }
                }
                if (pick < 0)
                {
                    for (int u = 0; u < count; u++)
                    {
                        if (!visited[u]) { pick = u; break; }
                    }
                }
                visited[pick] = true;
                order.Add(pick);
                foreach (int v in edges[pick]) indeg[v]--;
            }
            return order.ToArray();
        }

        private static float DoorWallOffset(int total, int index, PlanRoom room, float targetCenterX, Pcg32 rng)
        {
            if (total == 1)
            {
                float toward = Clamp((targetCenterX - room.Left) / Math.Max(0.01f, room.Width), 0.28f, 0.72f);
                float jitter = (rng.NextInt(11) - 5) * 0.014f;
                return Clamp(0.50f * 0.55f + toward * 0.45f + jitter, 0.26f, 0.74f);
            }
            if (total == 2)
            {
                float jitter = (rng.NextInt(5) - 2) * 0.012f;
                return index == 0 ? Clamp(0.25f + jitter, 0.20f, 0.30f) : Clamp(0.75f + jitter, 0.70f, 0.80f);
            }
            return index == 0 ? 0.17f : index == 1 ? 0.50f : 0.83f;
        }

        private static IReadOnlyList<PlanWindow> BuildWindows(PlanRoom entry, PlanRoom boss, Pcg32 rng)
        {
            var windows = new List<PlanWindow>(12);
            // Fenêtres sur les murs ouest et est.
            float[] sideSlots = { 0.14f, 0.34f, 0.56f, 0.77f };
            for (int i = 0; i < sideSlots.Length; i++)
            {
                float yL = Clamp(sideSlots[i] + (rng.NextInt(7) - 3) * 0.012f, FloorTop + 0.07f, FloorBottom - 0.07f);
                float yR = Clamp(sideSlots[i] + (rng.NextInt(7) - 3) * 0.012f, FloorTop + 0.07f, FloorBottom - 0.07f);
                windows.Add(new PlanWindow(PlanWall.Left, FloorLeft, yL, 0.044f));
                windows.Add(new PlanWindow(PlanWall.Right, FloorRight, yR, 0.044f));
            }
            // Fenêtres sur les murs nord et sud (en évitant le perron d'entrée et le palier d'escalier).
            float[] horizSlots = { 0.16f, 0.36f, 0.56f, 0.76f, 0.88f };
            foreach (float baseX in horizSlots)
            {
                float xTop = Clamp(baseX + (rng.NextInt(7) - 3) * 0.010f, FloorLeft + 0.06f, FloorRight - 0.06f);
                if (Math.Abs(xTop - boss.CenterX) > boss.Width * 0.50f + 0.045f)
                    windows.Add(new PlanWindow(PlanWall.Top, xTop, FloorTop, 0.048f));

                float xBot = Clamp(baseX + (rng.NextInt(7) - 3) * 0.010f, FloorLeft + 0.06f, FloorRight - 0.06f);
                if (Math.Abs(xBot - entry.CenterX) > entry.Width * 0.50f + 0.045f)
                    windows.Add(new PlanWindow(PlanWall.Bottom, xBot, FloorBottom, 0.048f));
            }
            return windows;
        }

        private static float Clamp(float value, float min, float max) =>
            value < min ? min : value > max ? max : value;

        /// <summary>Vérifie toutes les contraintes géométriques du plan (cadre, tailles, aucun chevauchement).</summary>
        public static string ValidateLayout(PlanLayout layout)
        {
            if (layout == null) return "Plan nul";
            float rowUnit = InnerHeight / layout.ColumnCount;
            float halfY = CorridorHalfRowUnits * rowUnit;

            // 1. Toutes les pièces dans le cadre et au-dessus de la taille minimale.
            for (int i = 0; i < layout.Rooms.Count; i++)
            {
                var r = layout.Rooms[i];
                if (r.Left < layout.FloorLeft || r.Right > layout.FloorRight ||
                    r.Top < layout.FloorTop || r.Bottom > layout.FloorBottom)
                    return $"Pièce R{r.Round}/{r.DoorIndex} hors du cadre du manoir";
                if (r.Width < MinRoomWidth - 0.001f || r.Height < MinRoomHeightRowUnits * rowUnit - 0.001f)
                    return $"Pièce R{r.Round}/{r.DoorIndex} trop petite ({r.Width:F3}×{r.Height:F3})";
            }

            // 2. Aucun chevauchement entre pièces.
            for (int i = 0; i < layout.Rooms.Count; i++)
            {
                var a = layout.Rooms[i];
                for (int j = i + 1; j < layout.Rooms.Count; j++)
                {
                    var b = layout.Rooms[j];
                    if (RectsOverlap(a.Left, a.Top, a.Right, a.Bottom, b.Left, b.Top, b.Right, b.Bottom, 0.002f))
                        return $"Chevauchement de pièces : R{a.Round}/{a.DoorIndex} et R{b.Round}/{b.DoorIndex}";
                }
            }

            // 3. Tous les couloirs dans le cadre et sans chevauchement avec aucune pièce.
            for (int i = 0; i < layout.Corridors.Count; i++)
            {
                var c = layout.Corridors[i];
                if (c.Points.Count < 2) return "Couloir sans segments";
                for (int p = 0; p < c.Points.Count; p++)
                {
                    var pt = c.Points[p];
                    if (pt.X < layout.FloorLeft || pt.X > layout.FloorRight ||
                        pt.Y < layout.FloorTop || pt.Y > layout.FloorBottom)
                        return $"Couloir {c.FromColumn}/{c.FromDoor}->{c.ToColumn}/{c.ToDoor} hors cadre";
                }
                for (int s = 1; s < c.Points.Count; s++)
                {
                    var p0 = c.Points[s - 1];
                    var p1 = c.Points[s];
                    if (Math.Abs(p0.X - p1.X) > 1e-4f && Math.Abs(p0.Y - p1.Y) > 1e-4f)
                        return $"Couloir non orthogonal : {c.FromColumn}/{c.FromDoor}->{c.ToColumn}/{c.ToDoor}";
                }
                foreach (var room in layout.Rooms)
                {
                    bool endpointRoom = (room.ColumnIndex == c.FromColumn && room.DoorIndex == c.FromDoor) ||
                        (room.ColumnIndex == c.ToColumn && room.DoorIndex == c.ToDoor);
                    if (CorridorIntersectsRoom(c, room, endpointRoom, CorridorHalfX, halfY))
                        return $"Couloir {c.FromColumn}/{c.FromDoor}->{c.ToColumn}/{c.ToDoor} chevauche R{room.Round}/{room.DoorIndex}";
                }
            }

            // 4. Aucun chevauchement entre deux couloirs distincts.
            for (int i = 0; i < layout.Corridors.Count; i++)
            {
                var a = layout.Corridors[i];
                for (int j = i + 1; j < layout.Corridors.Count; j++)
                {
                    var b = layout.Corridors[j];
                    if (CorridorsOverlap(a, b, CorridorHalfX, halfY))
                        return $"Chevauchement de couloirs : ({a.FromColumn}/{a.FromDoor}->{a.ToColumn}/{a.ToDoor}) et ({b.FromColumn}/{b.FromDoor}->{b.ToColumn}/{b.ToDoor})";
                }
            }

            return null;
        }

        public static bool RectsOverlap(float ax0, float ay0, float ax1, float ay1,
            float bx0, float by0, float bx1, float by1, float margin = 0f) =>
            ax0 - margin < bx1 && ax1 + margin > bx0 && ay0 - margin < by1 && ay1 + margin > by0;

        public static bool CorridorIntersectsRoom(PlanCorridor corridor, PlanRoom room, bool endpointRoom,
            float halfX, float halfY)
        {
            float padX = endpointRoom ? -0.0025f : halfX * 0.7f;
            float padY = endpointRoom ? -0.0025f : halfY * 0.7f;
            float rx0 = room.Left - padX;
            float ry0 = room.Top - padY;
            float rx1 = room.Right + padX;
            float ry1 = room.Bottom + padY;

            for (int s = 1; s < corridor.Points.Count; s++)
            {
                var p0 = corridor.Points[s - 1];
                var p1 = corridor.Points[s];
                bool horiz = Math.Abs(p0.Y - p1.Y) <= 1e-4f;
                float sx0 = Math.Min(p0.X, p1.X) - (horiz ? 0f : (endpointRoom ? 0f : halfX * 0.5f));
                float sx1 = Math.Max(p0.X, p1.X) + (horiz ? 0f : (endpointRoom ? 0f : halfX * 0.5f));
                float sy0 = Math.Min(p0.Y, p1.Y) - (horiz ? (endpointRoom ? 0f : halfY * 0.5f) : 0f);
                float sy1 = Math.Max(p0.Y, p1.Y) + (horiz ? (endpointRoom ? 0f : halfY * 0.5f) : 0f);
                if (sx0 < rx1 && sx1 > rx0 && sy0 < ry1 && sy1 > ry0) return true;
            }
            return false;
        }

        public static bool CorridorsOverlap(PlanCorridor a, PlanCorridor b, float halfX, float halfY)
        {
            for (int sa = 1; sa < a.Points.Count; sa++)
            {
                var a0 = a.Points[sa - 1];
                var a1 = a.Points[sa];
                float ax0 = Math.Min(a0.X, a1.X) - halfX;
                float ax1 = Math.Max(a0.X, a1.X) + halfX;
                float ay0 = Math.Min(a0.Y, a1.Y) - halfY;
                float ay1 = Math.Max(a0.Y, a1.Y) + halfY;

                for (int sb = 1; sb < b.Points.Count; sb++)
                {
                    var b0 = b.Points[sb - 1];
                    var b1 = b.Points[sb];
                    float bx0 = Math.Min(b0.X, b1.X) - halfX;
                    float bx1 = Math.Max(b0.X, b1.X) + halfX;
                    float by0 = Math.Min(b0.Y, b1.Y) - halfY;
                    float by1 = Math.Max(b0.Y, b1.Y) + halfY;
                    if (ax0 < bx1 && ax1 > bx0 && ay0 < by1 && ay1 > by0) return true;
                }
            }
            return false;
        }
    }

    public sealed partial class PrototypeGameController
    {
        private VisualElement _mapOverlay;
        private System.Action<float> _positionMapPawn;
        private bool _mapMoving;

        private static string RoomName(RoomKind room) => VisitFlow.RoomName(room);

        private void CloseMap()
        {
            if (_mapMoving) return;
            HideTip();
            _positionMapPawn = null;
            _mapOverlay.RemoveFromHierarchy();
            _mapOverlay = null;
            _session.Page.SetEnabled(true);
            if (_mapBeforePreparation)
            {
                _mapBeforePreparation = false;
                PrepareAt(CurrentScene);
                return;
            }
            FocusFirst();
        }

        private int _mapPromptRound;

        private bool MapChoicePending => VisitFlow.PromptMap(_session.Run.Engine, State);

        private void OpenMap() => MapScreen.Show(this);

        private static class MapScreen
        {
            public static void Show(PrototypeGameController ui, int? previewDoor = null)
            {
                if (ui._mapOverlay != null || ui.State.Events.Pending != 0) return;
                ui._audio.Play(Sound.MetaPage, forcedTake: 0);
                ui.HideTip();
                ui._session.Page.SetEnabled(false);
                ui._mapOverlay = Box(ui._session.Page.parent, "veil");
                var panel = Box(ui._mapOverlay, "manorMap routePanel");
                ui._tip.BringToFront();
                var map = ui._session.Run.Engine.Map(ui.State);
                int next = ui.State.Round + 1;
                var target = map[next];
                var columns = map.Act(target.Act).ToArray();
                var layout = ManorPlan.Build(map, target.Act);
                var rival = ui.State.Rival;
                var exits = map[next - 1].Exits(ui.State.CurrentRoom);
                bool duo = ui.State.Players.Length == 2 &&
                    (exits.Count > 1 || target.Doors[exits[0]] == RoomKind.Merchant);
                bool online = ui._peer != null;
                bool agreement = online && exits.Count > 1;
                bool waiting = false;
                int confirmations = rival.DoorConfirmations;
                int player = online || previewDoor.HasValue ? ui.Me : 0;
                var votes = (int[])rival.Votes.Clone();
                var vetoes = (bool[])rival.Vetoes.Clone();
                var buys = ui.State.Players.Select(p => p.BuyAtMerchant).ToArray();
                if (previewDoor.HasValue && exits.Contains(previewDoor.Value)) votes[player] = previewDoor.Value;
                int choice = votes[player];
                string act = new[] { "Salon", "Bibliothèque", "Crypte" }[target.Act];
                var header = Box(panel, "row");
                Text(header, T(ui._mobile ? "ui.route.compact" : "ui.route.title", target.Act + 1, act),
                    ui._mobile ? "grow wrap" : "grow title");
                Text(header, "Voile  ", "gold");
                header.Add(HudControls.Number(ui.State.Veil.ToString(), "gold"));
                var purse = Text(header, "", "gold");
                Text(header, T("ui.route.interest", rival.Interest), "muted");
                string cause = string.Join(" · ", new[] { rival.LastCombatCauses, rival.Causes }.Where(x => !string.IsNullOrEmpty(x)));
                if (cause.Length > 0) Text(panel, cause, "center wrap");
                var floor = Box(panel, "planFloor grow");
                var scroll = Add(floor, new ScrollView(ScrollViewMode.Vertical), "grow routeScroll");
                var preview = Add(floor, new ScrollView(), "planPreview");
                ScrollOnFocus(scroll);
                var caption = Text(preview, "", "center gold wrap");
                var effectLabel = Text(preview, "", "center planSummary");
                var scene = Box(preview, "roomScene");
                var summary = Text(preview, "", "center planSummary");
                var terrain = Box(preview, "row planTerrain");
                var prices = Text(preview, "", "center planSummary");
                var milestone = Text(preview, "", "center planSummary gold");
                Text(preview, VisitFlow.Location(VisitFlow.Current(ui._session.Run.Engine, ui.State)), "center wrap muted");
                var controls = duo ? Box(panel, "row") : null;
                var graph = Box(scroll, "mapGraph");
                float minGraphHeight = ManorPlan.GraphHeight(columns.Length);
                graph.style.minHeight = minGraphHeight;
                scroll.contentViewport.RegisterCallback<GeometryChangedEvent>(e =>
                    graph.style.height = Mathf.Max(minGraphHeight, e.newRect.height));
                graph.style.backgroundImage = Resources.Load<Texture2D>("Manor/PlanPaper");
                int step = target.Local - 1;
                var markers = new VisualElement[target.Doors.Count, 2];
                var info = Box(panel, "row");
                var detail = Text(info, "", "center mapDetail grow");
                var alert = ui.Click(info, "", () => ui.ShowCounters(RunEngine.PreviewCounters(ui.State, choice), next,
                    RunEngine.ReservedFor(ui.State, choice)), "counterAlert");
                alert.style.height = 44;
                var nodes = new VisualElement[columns.Length, 4];
                Button merchant = null, confirm = null;
                Button switcher = null, veto = null;
                if (duo)
                {
                    switcher = ui.Click(controls, "", () =>
                    {
                        if (online) return;
                        player = 1 - player;
                        choice = votes[player];
                        Refresh();
                    }, "grow");
                    switcher.AddToClassList("voteSummary");
                    switcher.SetEnabled(!online);
                    veto = ui.Click(controls, "", () => { vetoes[player] = !vetoes[player]; Refresh(); }, "grow");
                }
                VisualElement pawn = null;
                var footer = Box(panel, "row");
                ui.Click(footer, "Retour", ui.CloseMap, "discreet grow");
                merchant = ui.Click(footer, "", () => { buys[player] = !buys[player]; Refresh(); }, "choice grow routeOrder");
                confirm = ui.Click(footer, "", () =>
                {
                    if (ui._mapMoving) return;
                    if (agreement)
                    {
                        waiting = true;
                        ui.Send(Command.ChooseDoor(player, ui.State.Round, choice));
                        Refresh();
                        return;
                    }
                    ui.StartCoroutine(ConfirmRoute());
                }, "primary grow routeConfirm", quiet: true);

                System.Collections.IEnumerator ConfirmRoute()
                {
                    ui._mapMoving = true;
                    panel.SetEnabled(false);
                    if (!agreement) choice = votes[Mathf.Max(0, rival.WinningPlayer(votes, vetoes))];
                    Refresh();
                    // Seule la destination est confirmée. Le pion reste dans la salle à résoudre.
                    var room = nodes[step, choice];
                    if (!ui._reduced)
                    {
                        for (float t = 0; t < .25f; t += Time.unscaledDeltaTime)
                        {
                            float pulse = 1 + .12f * Mathf.Sin(t / .25f * Mathf.PI);
                            room.style.scale = new Scale(new Vector3(pulse, pulse, 1));
                            yield return null;
                        }
                    }
                    if (panel.panel == null) yield break;
                    ui._mapMoving = false;
                    ui.CloseMap();
                    for (int i = 0; i < votes.Length; i++)
                    {
                        if ((online && i != player) || ui.State.Players[i].Ready) continue;
                        if (!agreement && (votes[i] != rival.Votes[i] || vetoes[i] != rival.Vetoes[i]))
                            ui.Send(Command.ChooseDoor(i, ui.State.Round, votes[i], vetoes[i]));
                        bool order = target.Doors[votes[i]] == RoomKind.Merchant && buys[i];
                        if (order != ui.State.Players[i].BuyAtMerchant) ui.Send(Command.ToggleMerchant(i, ui.State.Round));
                    }
                }

                bool Tavern(MapColumn column, int index) => column.Doors[index] == RoomKind.Mystery &&
                    ui._session.Run.Engine.PreviewTavern(ui.State, column);
                string TypeName(MapColumn column, int index) =>
                    Tavern(column, index) ? T("ui.route.tavern") : RoomName(column.Doors[index]);

                string MerchantRates()
                {
                    int discount = ui.State.Players[player].Tree.HasDomain(CampChoice.Spur) ? 1 : 0;
                    return T("ui.route.rates", RunEngine.MerchantCommonEnginePrice - discount,
                        RunEngine.MerchantRareEnginePrice - discount, RunEngine.MerchantRelicPrice);
                }

                string Description(MapColumn column, int index)
                {
                    var kind = column.Doors[index];
                    bool engineRooms = ui.State.RelicPool > 0;
                    string item = !engineRooms && kind is RoomKind.Merchant or RoomKind.Treasure
                        ? ui._session.Run.Engine.RoomItem(ui.State.Seed, column.Round, index).Name : "";
                    string effect = kind switch
                    {
                        RoomKind.Rest => "+2 Voile ou une relance si plein",
                        RoomKind.Merchant when engineRooms => MerchantRates(),
                        RoomKind.Treasure when engineRooms => "Trésor · choix 1 parmi 3",
                        RoomKind.Merchant => T("ui.route.price", item, RunEngine.MerchantPrice),
                        RoomKind.Treasure => item + " · offert",
                        RoomKind.Mystery when Tavern(column, index) => "Recrue ou sceau d’ascension",
                        RoomKind.Mystery => ui._session.Run.Engine.FollowUp(ui.State, column.Round) != 0
                            ? "Suite d’une rencontre" : "Rencontre au choix · départ possible",
                        RoomKind.Combat when column.IsFork => "Une relance gratuite",
                        RoomKind.MiniBoss => "Victoire · accès à l’acte suivant",
                        RoomKind.Vigil => "Dernière étape avant le duc",
                        RoomKind.FinalBoss => "Victoire · fin de la partie",
                        _ => "Butin du combat"
                    };
                    string risk = map.Audacious(column.Round, index, rival.Level) ? "\nRival +1 cran · +2 lueurs si gagné" : "";
                    return $"R{column.Round} · {TypeName(column, index)}\n{effect}{risk}";
                }

                // Repères de rounds discrets sur le bord gauche, hors de l'enceinte du manoir.
                for (int i = 0; i < columns.Length; i++)
                {
                    var tick = Text(graph, "R" + columns[i].Round,
                        columns[i] == target ? "mapRoundEdge current" : "mapRoundEdge");
                    tick.pickingMode = PickingMode.Ignore;
                    tick.style.top = Length.Percent(layout.RoundMarkerY[i] * 100f);
                }

                // Pièces positionnées librement sur le plan d'étage, sans rangées rigides.
                for (int i = columns.Length - 1; i >= 0; i--)
                {
                    var column = columns[i];
                    for (int j = 0; j < column.Doors.Count; j++)
                    {
                        int index = j;
                        var spec = layout.Room(i, j);
                        bool accessible = column == target && exits.Contains(j);
                        bool revealed = ManorPlan.Revealed(column, j, ui.State.Round, ui.State.Route, exits);
                        var node = accessible
                            ? ui.Click(graph, "", () =>
                            {
                                waiting = false;
                                votes[player] = choice = index;
                                int reward = RunEngine.Experience(target.Doors[index]);
                                ui._audio.Play(Sound.UiClick, pitch: 1 + .06f * reward);
                                Refresh();
                            }, "mapRoom", quiet: true)
                            : Box(graph, "mapRoom");
                        node.style.left = Length.Percent(spec.X * 100f);
                        node.style.top = Length.Percent(spec.Y * 100f);
                        node.style.width = Length.Percent(spec.Width * 100f);
                        if (ui._mobile) node.style.minWidth = 45; // 44 px même au creux de la pulsation (× 0,985).
                        node.style.height = Length.Percent(spec.Height * 100f);
                        node.AddToClassList(StyleClass(spec.Style));
                        nodes[i, j] = node;

                        // Décor intérieur discret dessiné en code (parquet, tapis, escalier, dais).
                        bool isRevealed = revealed;
                        int actIndex = target.Act;
                        node.generateVisualContent += ctx => PaintRoomInterior(ctx, spec, actIndex, isRevealed);

                        // Portes architecturales dessinées sur les murs où débouchent les couloirs.
                        foreach (var doorSpec in spec.Doors)
                        {
                            bool horizontal = doorSpec.Wall is PlanWall.Top or PlanWall.Bottom;
                            var door = Box(node, horizontal ? "planDoor planDoorH" : "planDoor planDoorV");
                            door.pickingMode = PickingMode.Ignore;
                            if (doorSpec.IsEntrance) door.AddToClassList("entranceDoor");
                            switch (doorSpec.Wall)
                            {
                                case PlanWall.Top:
                                    door.style.left = Length.Percent(doorSpec.Offset * 100f);
                                    door.style.top = -6;
                                    break;
                                case PlanWall.Bottom:
                                    door.style.left = Length.Percent(doorSpec.Offset * 100f);
                                    door.style.bottom = -6;
                                    break;
                                case PlanWall.Left:
                                    door.style.left = -6;
                                    door.style.top = Length.Percent(doorSpec.Offset * 100f);
                                    break;
                                case PlanWall.Right:
                                    door.style.right = -6;
                                    door.style.top = Length.Percent(doorSpec.Offset * 100f);
                                    break;
                            }
                        }

                        // Le brouillard masque uniquement les détails, jamais le type de salle.
                        if (!revealed) node.AddToClassList("fog");
                        var threats = accessible ? RunEngine.PreviewCounters(ui.State, j) : Array.Empty<Counter>();
                        ui.Tooltip(node, true, false, () =>
                        {
                            Text(ui._tip, revealed ? Description(column, index) : TypeName(column, index), "detail");
                            Text(ui._tip, ui.NextLevel(player), "gold wrap");
                            foreach (var counter in threats) Text(ui._tip, ManorRules.Describe(counter), "detail");
                        });
                        var art = Box(node, spec.Style is PlanRoomStyle.Vault or PlanRoomStyle.Corridor ? "mapArt compactArt" : "mapArt");
                        art.pickingMode = PickingMode.Ignore;
                        bool tavern = Tavern(column, j);
                        art.style.backgroundImage = Resources.Load<Texture2D>("Manor/Plan" + (tavern ? RoomKind.Rest : column.Doors[j]));
                        int xp = RunEngine.Experience(column.Doors[j]);
                        if (xp > 0) Text(node, $"+{xp} XP", "mapXp center").pickingMode = PickingMode.Ignore;
                        if (accessible) Text(node, TypeName(column, j), "exitName center").pickingMode = PickingMode.Ignore;
                        else if (tavern) Text(node, "Taverne", "mapBadge center").pickingMode = PickingMode.Ignore;
                        if (!revealed) continue;
                        bool suite = column.Doors[j] == RoomKind.Mystery && ui._session.Run.Engine.FollowUp(ui.State, column.Round) != 0;
                        string badge = map.Audacious(column.Round, j, rival.Level) ? "+1" : suite ? "?!" : threats.Length > 0 ? "!" : "";
                        if (!tavern && badge.Length > 0) Text(node, badge, "mapBadge center").pickingMode = PickingMode.Ignore;
                        if (i < step && ui.State.Route[column.Round - 1] == '0' + j)
                            node.AddToClassList("visited");
                        if (duo && accessible)
                        {
                            Text(node, (j + 1).ToString(), "mapIndex center").pickingMode = PickingMode.Ignore;
                            for (int p = 0; p < 2; p++)
                            {
                                var mark = Box(node, p == 0 ? "doorVote firstVote" : "doorVote secondVote");
                                mark.pickingMode = PickingMode.Ignore;
                                markers[j, p] = mark;
                            }
                        }
                    }
                }

                graph.schedule.Execute(() =>
                {
                    if (ui._mapMoving) return;
                    if (online && duo)
                    {
                        int other = 1 - player;
                        if (agreement && waiting && rival.DoorAgreed && rival.Votes[player] == choice)
                        {
                            votes[other] = choice;
                            ui.StartCoroutine(ConfirmRoute());
                            return;
                        }
                        if (confirmations != rival.DoorConfirmations || votes[other] != rival.Votes[other] ||
                            vetoes[other] != rival.Vetoes[other])
                        {
                            confirmations = rival.DoorConfirmations;
                            votes[other] = rival.Votes[other];
                            vetoes[other] = rival.Vetoes[other];
                            Refresh();
                        }
                    }
                    if (ui._reduced) return;
                    float pulse = 1.02f + 0.035f * Mathf.Sin(Time.unscaledTime * 4);
                    foreach (int j in exits)
                        nodes[step, j].style.scale = new Scale(new Vector3(pulse, pulse, 1));
                }).Every(40);

                pawn = Box(graph, "mapPawn");
                pawn.pickingMode = PickingMode.Ignore;
                Text(pawn, T("ui.route.here"), "pawnLabel center").pickingMode = PickingMode.Ignore;
                pawn.style.backgroundImage = Resources.Load<Texture2D>("Manor/PlanPawn");
                Vector2 ToLocal(PlanPoint p) => new Vector2(p.X * graph.layout.width, p.Y * graph.layout.height);
                Vector2 Center(VisualElement room) => graph.WorldToLocal(room.worldBound.center);
                float progress = 0;
                ui._positionMapPawn = fraction =>
                {
                    progress = fraction;
                    if (float.IsNaN(graph.layout.width) || graph.layout.width <= 0 ||
                        float.IsNaN(graph.layout.height) || graph.layout.height <= 0)
                        return;
                    var pt = layout.SamplePawnPath(step - 1, ui.State.CurrentRoom, step, choice, fraction);
                    var pos = ToLocal(pt);
                    pawn.style.left = Mathf.Round(pos.x) - 16;
                    pawn.style.top = Mathf.Round(pos.y) - 16;
                };
                graph.RegisterCallback<GeometryChangedEvent>(_ => ui._positionMapPawn?.Invoke(progress));

                graph.generateVisualContent += context =>
                    PaintFloorPlan(context, layout, nodes, target.Act, step, ui._mobile);

                void Refresh()
                {
                    for (int j = 0; j < target.Doors.Count; j++)
                        nodes[target.Local - 1, j].EnableInClassList("selectedRoom", j == choice);
                    if (duo)
                    {
                        foreach (int j in exits)
                        for (int p = 0; p < 2; p++)
                            markers[j, p].style.display = votes[p] == j &&
                                (!agreement || p == player || rival.DoorConfirmed(p)) ? DisplayStyle.Flex : DisplayStyle.None;
                    }
                    graph.MarkDirtyRepaint();
                    var room = target.Doors[choice];
                    string Destination(int i) => TypeName(target, i);
                    bool retained = rival.SelectedDoor == choice && (!agreement || rival.DoorAgreed);
                    bool proposed = agreement && (waiting || rival.DoorConfirmed(player) && rival.Votes[player] == choice);
                    caption.text = T(retained ? "ui.route.kept" : proposed ? "ui.route.proposed" : "ui.route.preview",
                        Destination(choice));
                    confirm.text = T("ui.route.confirm", Destination(choice));
                    confirm.SetEnabled(!ui.State.Players[player].Ready || duo && !online && ui.State.Players.Any(p => !p.Ready));
                    int xpToLevel = RunState.LevelCost - ui.State.HeroXp % RunState.LevelCost;
                    bool levelHere = ui.State.HeroXp < RunState.MaxHeroXp && RunEngine.Experience(room) >= xpToLevel;
                    milestone.text = ui.NextLevel(player, levelHere);
                    milestone.EnableInClassList("levelRibbon", levelHere);
                    scene.style.backgroundImage = ManorPlan.Scene(Tavern(target, choice) ? RoomKind.Rest : room) ?? Resources.Load<Texture2D>("Manor/Plan" + room);
                    var team = rival.Preview(next, choice);
                    string plan = T(ui._session.Run.Engine.Plan[next].Hand ? "door.boss" : "door.plan." + team.Plan);
                    var owner = ui.State.Players[player];
                    purse.text = $"    {owner.Lueurs} lueurs";
                    bool buy = buys[player];
                    if (agreement)
                    {
                        int other = 1 - player;
                        bool matching = rival.DoorConfirmed(other) && votes[other] == choice;
                        string ally = rival.DoorConfirmed(other) ? Destination(votes[other]) : T("ui.route.ally_pending");
                        switcher.text = T("ui.route.ally", Destination(choice), ally);
                        bool pending = proposed && !matching;
                        confirm.text = T(pending ? "ui.route.wait" : matching ? "ui.route.confirm" : "ui.route.propose",
                            Destination(choice));
                        confirm.SetEnabled(!pending && !waiting && !owner.Ready);
                        veto.style.display = DisplayStyle.None;
                    }
                    else if (duo)
                    {
                        int winner = rival.WinningPlayer(votes, vetoes);
                        string Vote(int i) => T("ui.route.vote", i + 1, Destination(votes[i])) + (vetoes[i] ? " (veto)" : "");
                        string turn = online ? $"Tu es J{player + 1}" : $"J{player + 1} · changer de joueur";
                        switcher.text = $"{Vote(0)}   {Vote(1)}\n{turn}";
                        confirm.text = T(winner < 0 ? "ui.route.agree" : "ui.route.confirm", Destination(votes[Mathf.Max(0, winner)]));
                        bool canVeto = rival.CanVeto(player);
                        veto.text = !canVeto ? "Veto déjà utilisé" :
                            vetoes[player] ? "Retirer mon veto" : "Utiliser mon veto";
                        veto.style.display = exits.Count > 1 ? DisplayStyle.Flex : DisplayStyle.None;
                        veto.SetEnabled(!owner.Ready && canVeto);
                    }
                    foreach (int j in exits) nodes[step, j].SetEnabled(!owner.Ready);
                    bool engineRooms = ui.State.RelicPool > 0;
                    bool full = owner.Chest.Count >= RunEngine.ChestSize;
                    bool trade = room == RoomKind.Merchant && !engineRooms;
                    merchant.style.display = trade ? DisplayStyle.Flex : DisplayStyle.None;
                    merchant.text = buy ? T("ui.route.cancel") : T("ui.route.buy", RunEngine.MerchantPrice);
                    merchant.SetEnabled(!owner.Ready && (buy || (!full && owner.Lueurs >= RunEngine.MerchantPrice)));
                    merchant.EnableInClassList("selected", buy);
                    string effect = room switch
                    {
                        RoomKind.Rest when ui.State.Veil < ui._session.Run.Engine.VeilLimit(ui.State.Threat) => "+2 Voile",
                        RoomKind.Rest or RoomKind.Combat when target.IsFork => "1 relance gratuite",
                        RoomKind.Merchant when engineRooms => "",
                        RoomKind.Treasure when engineRooms => "Trésor · choix 1 parmi 3",
                        RoomKind.Merchant or RoomKind.Treasure when full => "Malle pleine",
                        RoomKind.Merchant => T(owner.Lueurs < RunEngine.MerchantPrice ? "ui.route.short" : "ui.route.price",
                            ui._session.Run.Engine.RoomItem(ui.State.Seed, next, choice).Name, RunEngine.MerchantPrice),
                        RoomKind.Treasure => ui._session.Run.Engine.RoomItem(ui.State.Seed, next, choice).Name + " · offert",
                        RoomKind.Mystery when Tavern(target, choice) => "Recrue ou sceau d’ascension",
                        RoomKind.Mystery => ui._session.Run.Engine.FollowUp(ui.State, next) switch
                        {
                            9 => "?! Le duc attend ton coup",
                            17 => "?! Bertrande t’attend",
                            18 => "?! Pinchon t’attend",
                            _ => "Gain inconnu · tu pourras partir"
                        },
                        RoomKind.Elite => "Butin du combat",
                        _ => "Passage obligatoire"
                    };
                    string gain = map.Audacious(next, choice, rival.Level)
                        ? " · +1 cran · +2 si gagné" : " · sans surcoût";
                    var counters = RunEngine.PreviewCounters(ui.State, choice);
                    alert.style.display = counters.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
                    alert.text = counters.Length == 1 ? ManorRules.Describe(counters[0]).Split('·')[0] : $"{counters.Length} lots";
                    alert.tooltip = string.Join("\n", counters.Select(ManorRules.Describe));
                    summary.text = $"R{next} · {plan}\n{gain.TrimStart(' ', '·')}";
                    prices.style.display = room == RoomKind.Merchant && engineRooms ? DisplayStyle.Flex : DisplayStyle.None;
                    prices.text = room == RoomKind.Merchant && engineRooms ? MerchantRates() : "";
                    effectLabel.text = effect;
                    effectLabel.style.display = room == RoomKind.Merchant ? DisplayStyle.None : DisplayStyle.Flex;
                    detail.text = trade ? effect : "";
                    detail.style.display = trade ? DisplayStyle.Flex : DisplayStyle.None;
                    info.style.display = trade || counters.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
                    terrain.Clear();
                    foreach (var cell in ui._session.Run.Engine.PreviewTerrain(ui.State, choice))
                    {
                        var icon = Add(terrain, new Image { image = PrototypeGlyphs.TerrainIcon(cell.Kind),
                            scaleMode = ScaleMode.ScaleToFit }, "planTerrainIcon");
                        ui.Tooltip(icon, true, false, () => Text(ui._tip, TerrainStyle(cell.Kind).help, "detail wrap"));
                    }
                }
                Refresh();
                var selected = nodes[step, choice];
                selected.Focus();
                selected.RegisterCallback<GeometryChangedEvent>(_ =>
                {
                    scroll.scrollOffset = new Vector2(0, Mathf.Max(0, Center(selected).y - scroll.contentViewport.layout.height / 2));
                    ui._positionMapPawn?.Invoke(progress);
                });
            }

            private static string StyleClass(PlanRoomStyle style) => style switch
            {
                PlanRoomStyle.Entry => "roomEntry",
                PlanRoomStyle.Salon => "roomSalon",
                PlanRoomStyle.Corridor => "roomCorridor",
                PlanRoomStyle.Chamber => "roomChamber",
                PlanRoomStyle.Vault => "roomVault",
                PlanRoomStyle.Gallery => "roomGallery",
                PlanRoomStyle.GrandHall => "roomGrandHall",
                _ => "roomThrone"
            };

            private static void FillRect(Painter2D pen, float x, float y, float w, float h, Color32 color)
            {
                if (w <= 0 || h <= 0) return;
                pen.fillColor = color;
                pen.BeginPath();
                pen.MoveTo(new Vector2(x, y));
                pen.LineTo(new Vector2(x + w, y));
                pen.LineTo(new Vector2(x + w, y + h));
                pen.LineTo(new Vector2(x, y + h));
                pen.ClosePath();
                pen.Fill();
            }

            private static void StrokeRect(Painter2D pen, float x, float y, float w, float h, float width, Color32 color)
            {
                if (w <= 0 || h <= 0) return;
                pen.strokeColor = color;
                pen.lineWidth = width;
                pen.BeginPath();
                pen.MoveTo(new Vector2(x, y));
                pen.LineTo(new Vector2(x + w, y));
                pen.LineTo(new Vector2(x + w, y + h));
                pen.LineTo(new Vector2(x, y + h));
                pen.ClosePath();
                pen.Stroke();
            }

            private static void Line(Painter2D pen, float x0, float y0, float x1, float y1, float width, Color32 color)
            {
                pen.strokeColor = color;
                pen.lineWidth = width;
                pen.BeginPath();
                pen.MoveTo(new Vector2(x0, y0));
                pen.LineTo(new Vector2(x1, y1));
                pen.Stroke();
            }

            private static void PaintFloorPlan(MeshGenerationContext context, PlanLayout layout,
                VisualElement[,] nodes, int act, int activeStep, bool mobile)
            {
                var rect = context.visualElement.contentRect;
                if (rect.width <= 1 || rect.height <= 1) return;
                var pen = context.painter2D;
                float gw = rect.width;
                float gh = rect.height;

                float fl = layout.FloorLeft * gw;
                float ft = layout.FloorTop * gh;
                float fw = (layout.FloorRight - layout.FloorLeft) * gw;
                float fh = (layout.FloorBottom - layout.FloorTop) * gh;

                // 1. Ombre portée extérieure du bâtiment sur le parchemin.
                FillRect(pen, fl + 5, ft + 5, fw, fh, new Color32(18, 10, 24, 130));

                // 2. Sol de l'étage : parquet (Salon), dalles marquetées (Bibliothèque) ou dalles de pierre (Crypte).
                Color32 floorA = act == 0 ? new Color32(68, 41, 37, 215) :
                    act == 1 ? new Color32(55, 38, 52, 220) : new Color32(41, 35, 56, 228);
                Color32 floorB = act == 0 ? new Color32(78, 48, 42, 215) :
                    act == 1 ? new Color32(65, 45, 61, 220) : new Color32(49, 42, 66, 228);
                Color32 seam = act == 0 ? new Color32(34, 19, 22, 120) :
                    act == 1 ? new Color32(27, 17, 32, 120) : new Color32(20, 16, 32, 135);

                FillRect(pen, fl, ft, fw, fh, floorA);

                if (act == 0)
                {
                    // Parquet à l'anglaise : lames horizontales alternées avec joints décalés.
                    float plankH = mobile ? 12f : 14f;
                    float plankW = mobile ? 34f : 44f;
                    int row = 0;
                    for (float y = ft; y < ft + fh; y += plankH, row++)
                    {
                        float h = Mathf.Min(plankH, ft + fh - y);
                        if ((row & 1) == 1) FillRect(pen, fl, y, fw, h, floorB);
                        Line(pen, fl, y, fl + fw, y, 1f, seam);
                        float offset = (row % 3) * (plankW * 0.37f);
                        for (float x = fl + offset; x < fl + fw; x += plankW)
                        {
                            if (x > fl + 2 && x < fl + fw - 2)
                                Line(pen, x, y, x, y + h, 1f, seam);
                        }
                    }
                }
                else if (act == 1)
                {
                    // Dalles marquetées en damier discret pour la Bibliothèque.
                    float tile = mobile ? 22f : 28f;
                    int r = 0;
                    for (float y = ft; y < ft + fh; y += tile, r++)
                    {
                        float h = Mathf.Min(tile, ft + fh - y);
                        int c = 0;
                        for (float x = fl; x < fl + fw; x += tile, c++)
                        {
                            float w = Mathf.Min(tile, fl + fw - x);
                            if (((r + c) & 1) == 1) FillRect(pen, x, y, w, h, floorB);
                        }
                        Line(pen, fl, y, fl + fw, y, 1f, seam);
                    }
                    for (float x = fl + tile; x < fl + fw; x += tile)
                        Line(pen, x, ft, x, ft + fh, 1f, seam);
                }
                else
                {
                    // Dalles de pierre en appareil décalé pour la Crypte.
                    float stoneH = mobile ? 18f : 22f;
                    float stoneW = mobile ? 30f : 38f;
                    int r = 0;
                    for (float y = ft; y < ft + fh; y += stoneH, r++)
                    {
                        float h = Mathf.Min(stoneH, ft + fh - y);
                        float shift = (r & 1) == 1 ? stoneW * 0.5f : 0f;
                        int c = 0;
                        for (float x = fl - shift; x < fl + fw; x += stoneW, c++)
                        {
                            float sx = Mathf.Max(fl, x);
                            float ex = Mathf.Min(fl + fw, x + stoneW);
                            if (((r + c) & 1) == 1 && ex > sx) FillRect(pen, sx, y, ex - sx, h, floorB);
                            if (sx > fl + 1) Line(pen, sx, y, sx, y + h, 1f, seam);
                        }
                        Line(pen, fl, y, fl + fw, y, 1f, seam);
                    }
                }

                // 3. Murs extérieurs épais de l'étage + pilastres d'angle.
                Color32 wallDark = new Color32(28, 17, 36, 255);
                Color32 wallStone = act == 0 ? new Color32(152, 114, 86, 255) :
                    act == 1 ? new Color32(132, 108, 134, 255) : new Color32(106, 101, 128, 255);
                StrokeRect(pen, fl, ft, fw, fh, 8f, wallDark);
                StrokeRect(pen, fl, ft, fw, fh, 4f, wallStone);
                StrokeRect(pen, fl + 3f, ft + 3f, fw - 6f, fh - 6f, 1f, new Color32(28, 17, 36, 170));

                float pillar = mobile ? 8f : 10f;
                foreach (var corner in new[]
                {
                    new Vector2(fl, ft), new Vector2(fl + fw, ft),
                    new Vector2(fl, ft + fh), new Vector2(fl + fw, ft + fh)
                })
                {
                    FillRect(pen, corner.x - pillar * 0.5f, corner.y - pillar * 0.5f, pillar, pillar, wallDark);
                    FillRect(pen, corner.x - pillar * 0.5f + 2, corner.y - pillar * 0.5f + 2, pillar - 4, pillar - 4, wallStone);
                }

                // 4. Perron d'entrée sur le mur sud, aligné sur la première pièce, et palier d'escalier au nord.
                var entry = layout.Room(0, 0);
                float entryX = entry.CenterX * gw;
                float entryBot = entry.Bottom * gh;
                float porchW = Mathf.Clamp(entry.Width * gw * 0.44f, 24f, 44f);
                // Allée courte entre le mur extérieur et la porte sud de l'Entrée.
                if (ft + fh > entryBot)
                {
                    Line(pen, entryX, ft + fh, entryX, entryBot, mobile ? 8f : 10f, wallDark);
                    Line(pen, entryX, ft + fh, entryX, entryBot, mobile ? 5f : 6f, new Color32(142, 106, 82, 255));
                }
                // Marches du perron extérieur.
                FillRect(pen, entryX - porchW * 0.5f - 2, ft + fh - 3, porchW + 4, 11f, wallDark);
                for (int s = 0; s < 3; s++)
                    FillRect(pen, entryX - porchW * 0.5f + s * 2, ft + fh - 1 + s * 3, porchW - s * 4, 2f, new Color32(198, 160, 122, 230));

                // Petit palier architectural d'escalier sur le mur nord derrière le Gardien (Actes 1 & 2).
                var boss = layout.Room(layout.ColumnCount - 1, 0);
                if (act != 2)
                {
                    float bx = boss.CenterX * gw;
                    float stairW = Mathf.Clamp(boss.Width * gw * 0.36f, 26f, 46f);
                    FillRect(pen, bx - stairW * 0.5f - 2, ft - 7, stairW + 4, 10f, wallDark);
                    for (int s = 0; s < 3; s++)
                        FillRect(pen, bx - stairW * 0.5f + 1, ft - 5 + s * 3, stairW - 2, 2f, new Color32(230, 192, 134, 220));
                }

                // 5. Fenêtres dessinées sur le contour extérieur (baies vitrées + léger halo intérieur).
                Color32 glass = act == 2 ? new Color32(138, 168, 206, 220) : new Color32(182, 214, 232, 225);
                Color32 glow = act == 2 ? new Color32(138, 168, 206, 26) : new Color32(214, 232, 244, 28);
                foreach (var win in layout.Windows)
                {
                    bool vertical = win.Wall is PlanWall.Left or PlanWall.Right;
                    float wx = win.X * gw;
                    float wy = win.Y * gh;
                    float len = win.Span * (vertical ? gh : gw);
                    if (vertical)
                    {
                        float glowX = win.Wall == PlanWall.Left ? wx + 4 : wx - 14;
                        FillRect(pen, glowX, wy - len * 0.5f, 10f, len, glow);
                        FillRect(pen, wx - 4, wy - len * 0.5f - 1, 8f, len + 2, wallDark);
                        FillRect(pen, wx - 2, wy - len * 0.5f + 1, 4f, len - 2, glass);
                        Line(pen, wx - 3, wy, wx + 3, wy, 1.5f, wallDark);
                    }
                    else
                    {
                        float glowY = win.Wall == PlanWall.Top ? wy + 4 : wy - 14;
                        FillRect(pen, wx - len * 0.5f, glowY, len, 10f, glow);
                        FillRect(pen, wx - len * 0.5f - 1, wy - 4, len + 2, 8f, wallDark);
                        FillRect(pen, wx - len * 0.5f + 1, wy - 2, len - 2, 4f, glass);
                        Line(pen, wx, wy - 3, wx, wy + 3, 1.5f, wallDark);
                    }
                }

                // 6. Petits repères discrets sur la face extérieure ouest pour chaque round.
                for (int i = 0; i < layout.RoundMarkerY.Count; i++)
                {
                    float ty = layout.RoundMarkerY[i] * gh;
                    bool current = i == activeStep;
                    Line(pen, fl - 8, ty, fl - 3, ty, current ? 2f : 1f,
                        current ? new Color32(255, 218, 131, 225) : new Color32(198, 174, 146, 130));
                }

                // 7. Couloirs coudés sans chevauchement (4 passes : murs, sol, accès, trajet doré).
                float outerW = mobile ? 8f : 10f;
                float innerW = mobile ? 4.8f : 6f;
                for (int pass = 0; pass < 4; pass++)
                {
                    foreach (var corridor in layout.Corridors)
                    {
                        var from = nodes[corridor.FromColumn, corridor.FromDoor];
                        var to = nodes[corridor.ToColumn, corridor.ToDoor];
                        bool visited = from.ClassListContains("visited");
                        bool fogged = to.ClassListContains("fog") && !visited;
                        if (pass == 2 && !(visited && to is Button)) continue;
                        if (pass == 3 && !(visited && (to.ClassListContains("visited") ||
                            to.ClassListContains("selectedRoom")))) continue;

                        pen.strokeColor = pass == 0 ? new Color32(34, 20, 42, 255) :
                            pass == 1 ? (fogged ? new Color32(84, 70, 88, 255) : new Color32(118, 88, 102, 255)) :
                            pass == 2 ? new Color32(255, 232, 188, 255) : new Color32(255, 184, 57, 255);
                        pen.lineWidth = pass == 0 ? outerW : innerW;

                        pen.BeginPath();
                        var p0 = corridor.Points[0];
                        pen.MoveTo(new Vector2(p0.X * gw, p0.Y * gh));
                        for (int k = 1; k < corridor.Points.Count; k++)
                        {
                            var pk = corridor.Points[k];
                            pen.LineTo(new Vector2(pk.X * gw, pk.Y * gh));
                        }
                        pen.Stroke();

                        // Fin filet lumineux au centre du trajet doré.
                        if (pass == 3)
                        {
                            pen.strokeColor = new Color32(255, 242, 204, 210);
                            pen.lineWidth = 1.8f;
                            pen.BeginPath();
                            pen.MoveTo(new Vector2(p0.X * gw, p0.Y * gh));
                            for (int k = 1; k < corridor.Points.Count; k++)
                            {
                                var pk = corridor.Points[k];
                                pen.LineTo(new Vector2(pk.X * gw, pk.Y * gh));
                            }
                            pen.Stroke();
                        }
                    }
                }
            }

            private static void PaintRoomInterior(MeshGenerationContext context, PlanRoom spec, int act, bool revealed)
            {
                var rect = context.visualElement.contentRect;
                if (rect.width <= 4 || rect.height <= 4) return;
                var pen = context.painter2D;
                float w = rect.width;
                float h = rect.height;

                if (!revealed)
                {
                    // Trame discrète de dalles sous le brouillard.
                    StrokeRect(pen, 4, 4, w - 8, h - 8, 1f, new Color32(118, 112, 132, 55));
                    return;
                }

                // Lignes de parquet/dalles légères à l'intérieur de la pièce.
                Color32 grain = new Color32(36, 20, 26, 55);
                for (float y = 10f; y < h - 6f; y += 10f)
                    Line(pen, 3f, y, w - 3f, y, 1f, grain);

                switch (spec.Style)
                {
                    case PlanRoomStyle.Salon:
                    case PlanRoomStyle.Entry:
                        // Tapis central de salon encadré.
                        FillRect(pen, 8, 7, w - 16, h - 14, new Color32(142, 58, 52, 75));
                        StrokeRect(pen, 8, 7, w - 16, h - 14, 1.2f, new Color32(236, 194, 122, 110));
                        break;
                    case PlanRoomStyle.Corridor:
                        // Chemin de couloir étroit vertical.
                        FillRect(pen, w * 0.28f, 4, w * 0.44f, h - 8, new Color32(182, 134, 92, 48));
                        Line(pen, w * 0.28f, 4, w * 0.28f, h - 4, 1f, new Color32(236, 194, 122, 80));
                        Line(pen, w * 0.72f, 4, w * 0.72f, h - 4, 1f, new Color32(236, 194, 122, 80));
                        break;
                    case PlanRoomStyle.Vault:
                        // Double cadre de chambre forte / coffre.
                        StrokeRect(pen, 4, 4, w - 8, h - 8, 1.5f, new Color32(246, 204, 116, 130));
                        break;
                    case PlanRoomStyle.Chamber:
                        // Alcôve de cheminée sur un côté.
                        FillRect(pen, 4, h * 0.28f, 5, h * 0.44f, new Color32(230, 152, 84, 125));
                        break;
                    case PlanRoomStyle.GrandHall:
                    case PlanRoomStyle.Gallery:
                        // Colonnes intérieures aux angles.
                        Color32 pil = new Color32(228, 190, 136, 120);
                        FillRect(pen, 5, 5, 5, 5, pil);
                        FillRect(pen, w - 10, 5, 5, 5, pil);
                        FillRect(pen, 5, h - 10, 5, 5, pil);
                        FillRect(pen, w - 10, h - 10, 5, 5, pil);
                        // Grand escalier dessiné en code dans la salle du Gardien (Actes 1 & 2).
                        if (spec.Kind == RoomKind.MiniBoss && act != 2)
                        {
                            float sx = w - Mathf.Min(34f, w * 0.24f);
                            float sw = w - sx - 6f;
                            float sy = 8f;
                            float sh = h - 16f;
                            FillRect(pen, sx - 2, sy - 2, sw + 4, sh + 4, new Color32(36, 20, 32, 170));
                            int steps = 6;
                            float treadH = sh / steps;
                            for (int k = 0; k < steps; k++)
                            {
                                byte shade = (byte)(190 + k * 10);
                                FillRect(pen, sx, sy + k * treadH, sw, Mathf.Max(2f, treadH - 1.5f),
                                    new Color32(shade, (byte)(shade - 32), (byte)(shade - 76), 235));
                            }
                            Line(pen, sx - 1, sy, sx - 1, sy + sh, 1.5f, new Color32(255, 224, 156, 210));
                        }
                        break;
                    case PlanRoomStyle.Throne:
                        // Tapis cérémoniel et marches du dais du Duc (Acte 3).
                        FillRect(pen, 10, 8, w - 20, h - 16, new Color32(138, 36, 58, 105));
                        StrokeRect(pen, 10, 8, w - 20, h - 16, 1.5f, new Color32(255, 204, 104, 145));
                        for (int k = 0; k < 3; k++)
                            Line(pen, w * 0.16f, 10 + k * 4, w * 0.84f, 10 + k * 4, 1.5f, new Color32(246, 198, 118, 145));
                        break;
                }
            }
        }
    }
}
