using System;
using System.Collections.Generic;
using System.Numerics;

namespace RogueLikeGame.UI
{
    // Mesures et distances en pixels du dessin, indépendantes du format de l'écran.
    public static class DomainPaths
    {
        public const int Width = 1536, Height = 1024, DoorCount = 7, Center = 7;
        public const float Radius = 14;
        private static Vector2 UV(int x, int y) => new Vector2((float)x / Width, (float)y / Height);

        // Cinq premières portes dans l'ordre de CampPlace, puis manoir et taverne.
        private static readonly Vector2[] Points =
        {
            UV(780,830), UV(330,330), UV(399,540), UV(1290,430), UV(446,760),
            UV(780,320), UV(1175,756),
            UV(780,546), UV(780,380), UV(780,686),
            UV(615,546), UV(600,663), UV(545,671), UV(552,738), UV(500,752),
            UV(955,546), UV(970,670), UV(1040,726),
            UV(1050,546), UV(1090,442), UV(1060,380),
            UV(510,380), UV(445,345), UV(365,345),
            UV(690,697), UV(880,697)
        };

        private static readonly (int a, int b)[] Edges =
        {
            (0,9), (9,7), (7,8), (8,5),
            (8,21), (21,22), (22,23), (23,1),
            (8,20), (20,19), (19,3), (19,18), (18,15), (15,7),
            (7,10), (10,2), (10,11), (11,12), (12,13), (13,14), (14,4),
            (11,24), (24,9), (9,25), (25,16), (16,15), (16,17), (17,6)
        };

        public static Vector2 Node(int i) => Points[i] * new Vector2(Width, Height);

        private static (int edge, Vector2 foot) Nearest(Vector2 point)
        {
            float best = float.PositiveInfinity;
            var result = (0, Vector2.Zero);
            for (int i = 0; i < Edges.Length; i++)
            {
                var (a, b) = Edges[i];
                var start = Node(a);
                var axis = Node(b) - start;
                float t = Vector2.Dot(point - start, axis) / axis.LengthSquared();
                var foot = start + axis * Math.Max(0, Math.Min(1, t));
                float distance = Vector2.DistanceSquared(point, foot);
                if (distance >= best) continue;
                best = distance;
                result = (i, foot);
            }
            return result;
        }

        public static Vector2 Project(Vector2 point)
        {
            var foot = Nearest(point).foot;
            var offset = point - foot;
            return offset.LengthSquared() <= Radius * Radius ? point : foot + Vector2.Normalize(offset) * Radius;
        }

        // Dijkstra avec deux sommets temporaires sur les axes des allées.
        public static List<Vector2> Route(Vector2 from, Vector2 to)
        {
            var start = Nearest(from);
            var end = Nearest(to);
            int source = Points.Length, target = source + 1;
            var distance = new float[target + 1];
            var previous = new int[target + 1];
            var visited = new bool[target + 1];
            Array.Fill(distance, float.PositiveInfinity);
            distance[source] = 0;
            Vector2 Position(int i) => i == source ? start.foot : i == target ? end.foot : Node(i);
            while (!visited[target])
            {
                int current = -1;
                for (int i = 0; i <= target; i++)
                    if (!visited[i] && (current < 0 || distance[i] < distance[current])) current = i;
                if (float.IsInfinity(distance[current])) return new List<Vector2>();
                visited[current] = true;

                void Relax(int next)
                {
                    float cost = distance[current] + Vector2.Distance(Position(current), Position(next));
                    if (cost >= distance[next]) return;
                    distance[next] = cost;
                    previous[next] = current;
                }

                if (current == source)
                {
                    Relax(Edges[start.edge].a);
                    Relax(Edges[start.edge].b);
                    if (start.edge == end.edge) Relax(target);
                }
                else
                {
                    foreach (var (a, b) in Edges)
                    {
                        if (current == a) Relax(b);
                        if (current == b) Relax(a);
                    }
                    if (current == Edges[end.edge].a || current == Edges[end.edge].b) Relax(target);
                }
            }

            var path = new List<Vector2> { Project(to) };
            for (int i = target; ; i = previous[i])
            {
                if (path[path.Count - 1] != Position(i)) path.Add(Position(i));
                if (i == source) break;
            }
            path.Reverse();
            return path;
        }
    }
}
