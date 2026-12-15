using System;
using System.Linq;
using NUnit.Framework;
using RogueLikeGame.Gameplay.Run;
using RogueLikeGame.UI;
using UnityEngine;

namespace RogueLikeGame.Tests.EditMode
{
    public sealed class ManorPlanTests
    {
        [Test]
        public void FogRevealsOnlyVisitedRoomsExitsAndBoss()
        {
            var map = ManorMap.Generate(128);
            for (int round = 1; round < 22; round++)
            {
                string route = new string('0', round);
                var exits = map[round].Exits(0);
                foreach (var column in map.Act(map[round + 1].Act))
                for (int i = 0; i < column.Doors.Count; i++)
                {
                    bool visible = column.Round is 7 or 14 or 22 ||
                        (column.Round <= round && i == 0) || (column.Round == round + 1 && exits.Contains(i));
                    Assert.AreEqual(visible, ManorPlan.Revealed(column, i, round, route, exits),
                        $"Après R{round}, salle {column.Round}/{i}");
                }
            }
        }

        [Test]
        public void LayoutIsDeterministicAcrossSeedsAndActs()
        {
            foreach (ulong seed in new ulong[] { 1, 42, 128, 132, 1203, 99999 })
            {
                var mapA = ManorMap.Generate(seed);
                var mapB = ManorMap.Generate(seed);
                for (int act = 0; act < ManorMap.Acts; act++)
                {
                    var a = ManorPlan.Build(mapA, act);
                    var b = ManorPlan.Build(mapB, act);
                    Assert.AreEqual(a.Rooms.Count, b.Rooms.Count);
                    Assert.AreEqual(a.Corridors.Count, b.Corridors.Count);
                    Assert.AreEqual(a.Windows.Count, b.Windows.Count);
                    for (int i = 0; i < a.Rooms.Count; i++)
                    {
                        Assert.AreEqual(a.Rooms[i].X, b.Rooms[i].X);
                        Assert.AreEqual(a.Rooms[i].Y, b.Rooms[i].Y);
                        Assert.AreEqual(a.Rooms[i].Width, b.Rooms[i].Width);
                        Assert.AreEqual(a.Rooms[i].Height, b.Rooms[i].Height);
                        Assert.AreEqual(a.Rooms[i].Style, b.Rooms[i].Style);
                        Assert.AreEqual(a.Rooms[i].Doors.Count, b.Rooms[i].Doors.Count);
                    }
                    for (int i = 0; i < a.Corridors.Count; i++)
                    {
                        Assert.AreEqual(a.Corridors[i].Points.Count, b.Corridors[i].Points.Count);
                        for (int p = 0; p < a.Corridors[i].Points.Count; p++)
                        {
                            Assert.AreEqual(a.Corridors[i].Points[p].X, b.Corridors[i].Points[p].X);
                            Assert.AreEqual(a.Corridors[i].Points[p].Y, b.Corridors[i].Points[p].Y);
                        }
                    }
                }
            }

            // Deux graines différentes doivent produire des plans distincts.
            var plan1 = ManorPlan.Build(ManorMap.Generate(132), 0);
            var plan2 = ManorPlan.Build(ManorMap.Generate(133), 0);
            bool anyDiff = Enumerable.Range(0, Math.Min(plan1.Rooms.Count, plan2.Rooms.Count))
                .Any(i => Math.Abs(plan1.Rooms[i].X - plan2.Rooms[i].X) > 0.005f ||
                          Math.Abs(plan1.Rooms[i].Y - plan2.Rooms[i].Y) > 0.005f);
            Assert.IsTrue(anyDiff, "Deux graines distinctes doivent donner des plans différents.");
        }

        [Test]
        public void NoRoomsOrCorridorsOverlapAndAllStayInBounds()
        {
            // Vérification exhaustive sur 200 graines × 3 actes = 600 plans d'étage.
            for (ulong seed = 1; seed <= 200; seed++)
            {
                var map = ManorMap.Generate(seed);
                for (int act = 0; act < ManorMap.Acts; act++)
                {
                    var layout = ManorPlan.Build(map, act);
                    string error = ManorPlan.ValidateLayout(layout);
                    Assert.IsNull(error, $"Graine {seed}, acte {act + 1} : {error}");

                    // Vérifier les tailles minimales lisibles/cliquables sur PC (856 px) et mobile (517 px).
                    float graphH = ManorPlan.GraphHeight(layout.ColumnCount);
                    foreach (var room in layout.Rooms)
                    {
                        Assert.GreaterOrEqual(room.Width * 517f, 44f,
                            $"Graine {seed}, acte {act + 1}, R{room.Round}/{room.DoorIndex} trop étroite sur mobile");
                        Assert.GreaterOrEqual(room.Height * graphH, 44f,
                            $"Graine {seed}, acte {act + 1}, R{room.Round}/{room.DoorIndex} trop basse");
                        Assert.GreaterOrEqual(room.Doors.Count, 1,
                            $"Graine {seed}, acte {act + 1}, R{room.Round}/{room.DoorIndex} sans porte");
                    }
                    Assert.GreaterOrEqual(layout.Windows.Count, 8,
                        $"Graine {seed}, acte {act + 1} : fenêtres insuffisantes sur le contour");
                    Assert.AreEqual(layout.ColumnCount, layout.RoundMarkerY.Count);
                }
            }
        }

        [Test]
        public void RoomsHaveVariedProportionsAsymmetryAndVerticalStagger()
        {
            var map = ManorMap.Generate(132);
            for (int act = 0; act < 2; act++)
            {
                var layout = ManorPlan.Build(map, act);
                var treasure = layout.Rooms.Single(r => r.Kind == RoomKind.Treasure);
                var boss = layout.Rooms.Single(r => r.Kind == RoomKind.MiniBoss);
                Assert.Less(treasure.Width, boss.Width * 0.55f, "Le Trésor doit être nettement plus petit que le boss/escalier.");
                Assert.Less(treasure.Width * treasure.Height, boss.Width * boss.Height * 0.45f,
                    "La surface du Trésor doit être nettement inférieure à celle du boss/escalier.");

                // Proportions variées : au moins des pièces larges et des pièces étroites.
                float minW = layout.Rooms.Min(r => r.Width);
                float maxW = layout.Rooms.Max(r => r.Width);
                Assert.Greater(maxW / minW, 2.0f, "Les largeurs de pièces doivent varier nettement.");

                // Asymétrie : l'Entrée et le Boss/Escalier ne sont pas empilés au centre en pyramide.
                var entry = layout.Room(0, 0);
                Assert.Greater(Math.Abs(entry.CenterX - boss.CenterX), 0.12f,
                    "L'Entrée et le Boss/Escalier doivent être décalés d'une aile à l'autre.");

                // Décalage vertical : les colonnes multi-salles ne s'alignent plus sur une ligne horizontale.
                int staggeredColumns = 0;
                for (int col = 1; col < layout.ColumnCount - 1; col++)
                {
                    var colRooms = layout.Rooms.Where(r => r.ColumnIndex == col).ToArray();
                    if (colRooms.Length < 2) continue;
                    float spanY = colRooms.Max(r => r.CenterY) - colRooms.Min(r => r.CenterY);
                    if (spanY >= 0.012f) staggeredColumns++;
                }
                Assert.GreaterOrEqual(staggeredColumns, 4,
                    $"Acte {act + 1} : les colonnes doivent présenter un décalage vertical marqué.");

                // Couloirs coudés présents et accrochés exactement sur les murs des pièces.
                Assert.IsTrue(layout.Corridors.Any(c => c.Points.Count >= 3),
                    $"Acte {act + 1} : des couloirs coudés sont attendus.");
                foreach (var c in layout.Corridors)
                {
                    var from = layout.Room(c.FromColumn, c.FromDoor);
                    var to = layout.Room(c.ToColumn, c.ToDoor);
                    var pStart = c.Points[0];
                    var pEnd = c.Points[c.Points.Count - 1];
                    Assert.IsTrue(OnRoomWall(from, pStart), "Le couloir doit partir d'un mur de la pièce source.");
                    Assert.IsTrue(OnRoomWall(to, pEnd), "Le couloir doit arriver sur un mur de la pièce cible.");
                }
            }
        }

        [Test]
        public void PawnPathFollowsCorridorFromStartToEnd()
        {
            var map = ManorMap.Generate(132);
            var layout = ManorPlan.Build(map, 0);
            var corridor = layout.Corridors[0];
            var from = layout.Room(corridor.FromColumn, corridor.FromDoor);
            var to = layout.Room(corridor.ToColumn, corridor.ToDoor);

            var p0 = layout.SamplePawnPath(corridor.FromColumn, corridor.FromDoor, corridor.ToColumn, corridor.ToDoor, 0f);
            var pMid = layout.SamplePawnPath(corridor.FromColumn, corridor.FromDoor, corridor.ToColumn, corridor.ToDoor, 0.5f);
            var p1 = layout.SamplePawnPath(corridor.FromColumn, corridor.FromDoor, corridor.ToColumn, corridor.ToDoor, 1f);

            Assert.AreEqual(from.CenterX, p0.X, 1e-4f);
            Assert.AreEqual(from.CenterY, p0.Y, 1e-4f);
            Assert.AreEqual(to.CenterX, p1.X, 1e-4f);
            Assert.AreEqual(to.CenterY, p1.Y, 1e-4f);
            Assert.Greater(Math.Abs(pMid.X - p0.X) + Math.Abs(pMid.Y - p0.Y), 0.01f);
            Assert.Greater(Math.Abs(pMid.X - p1.X) + Math.Abs(pMid.Y - p1.Y), 0.01f);
        }

        [TestCase(RoomKind.Mystery)]
        [TestCase(RoomKind.Rest)]
        [TestCase(RoomKind.Merchant)]
        [TestCase(RoomKind.Treasure)]
        public void SceneLoadsWithoutCompression(RoomKind kind)
        {
            var texture = ManorPlan.Scene(kind);
            Assert.IsNotNull(texture);
            Assert.AreEqual("Scene" + kind, texture.name);
            Assert.AreEqual(FilterMode.Point, texture.filterMode);
            Assert.IsFalse(UnityEngine.Experimental.Rendering.GraphicsFormatUtility.IsCompressedFormat(texture.graphicsFormat));
        }

        private static bool OnRoomWall(PlanRoom room, PlanPoint pt)
        {
            const float eps = 1e-3f;
            bool onHoriz = (Math.Abs(pt.Y - room.Top) < eps || Math.Abs(pt.Y - room.Bottom) < eps) &&
                pt.X >= room.Left - eps && pt.X <= room.Right + eps;
            bool onVert = (Math.Abs(pt.X - room.Left) < eps || Math.Abs(pt.X - room.Right) < eps) &&
                pt.Y >= room.Top - eps && pt.Y <= room.Bottom + eps;
            return onHoriz || onVert;
        }
    }
}
