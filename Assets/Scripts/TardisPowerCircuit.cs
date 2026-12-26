using System;

namespace PupsGame
{
    internal sealed class TardisPowerCircuit
    {
        internal const int Size = 5;
        internal const int North = 1;
        internal const int East = 2;
        internal const int South = 4;
        internal const int West = 8;
        internal const int CoreSourceTile = 2 * Size;
        internal const int ControlCenterTile = Size - 1;
        internal const int DecoderTile = Size * Size - 1;

        internal enum TileKind { Fork, Parallel, Elbow, Straight }

        private const int NorthEast = North | East;
        private const int SouthWest = South | West;
        private const int AllPorts = North | East | South | West;

        private static readonly (TileKind Kind, int Turns)[][] Layouts =
        {
            new[]
            {
                (TileKind.Fork, 2),     (TileKind.Elbow, 1),    (TileKind.Straight, 1), (TileKind.Elbow, 1),    (TileKind.Straight, 1),
                (TileKind.Elbow, 0),    (TileKind.Elbow, 1),    (TileKind.Elbow, 2),    (TileKind.Straight, 0), (TileKind.Fork, 3),
                (TileKind.Fork, 0),     (TileKind.Parallel, 3), (TileKind.Parallel, 0), (TileKind.Parallel, 3), (TileKind.Elbow, 3),
                (TileKind.Straight, 1), (TileKind.Straight, 1), (TileKind.Elbow, 1),    (TileKind.Elbow, 2),    (TileKind.Straight, 1),
                (TileKind.Elbow, 1),    (TileKind.Elbow, 2),    (TileKind.Fork, 1),     (TileKind.Parallel, 1), (TileKind.Elbow, 2)
            },
            new[]
            {
                (TileKind.Parallel, 1), (TileKind.Elbow, 2), (TileKind.Elbow, 1), (TileKind.Straight, 3), (TileKind.Straight, 1),
                (TileKind.Fork, 3), (TileKind.Parallel, 2), (TileKind.Parallel, 1), (TileKind.Straight, 3), (TileKind.Parallel, 0),
                (TileKind.Elbow, 3), (TileKind.Elbow, 2), (TileKind.Straight, 3), (TileKind.Elbow, 0), (TileKind.Straight, 1),
                (TileKind.Straight, 0), (TileKind.Straight, 3), (TileKind.Elbow, 1), (TileKind.Straight, 2), (TileKind.Straight, 1),
                (TileKind.Elbow, 0), (TileKind.Parallel, 0), (TileKind.Parallel, 2), (TileKind.Straight, 0), (TileKind.Elbow, 1),
            },
            new[]
            {
                (TileKind.Parallel, 1), (TileKind.Elbow, 1), (TileKind.Elbow, 0), (TileKind.Parallel, 3), (TileKind.Straight, 1),
                (TileKind.Straight, 0), (TileKind.Straight, 3), (TileKind.Elbow, 2), (TileKind.Straight, 0), (TileKind.Parallel, 0),
                (TileKind.Elbow, 2), (TileKind.Elbow, 0), (TileKind.Parallel, 1), (TileKind.Parallel, 2), (TileKind.Elbow, 2),
                (TileKind.Elbow, 0), (TileKind.Elbow, 2), (TileKind.Elbow, 1), (TileKind.Fork, 0), (TileKind.Elbow, 3),
                (TileKind.Elbow, 1), (TileKind.Elbow, 0), (TileKind.Elbow, 3), (TileKind.Straight, 1), (TileKind.Straight, 0),
            }
        };

        // Each layout has a route to the control center and a separate route to the decoder.
        private static readonly (string Control, string Decoder)[] Routes =
        {
            ("2111112203000021102012103", "2112113203030021112012110"),
            ("1211110130323010312100201", "1123111010323000312000200"),
            ("1201100200300020200310310", "1203100110301130210310011")
        };

        private readonly int[] first = new int[Size * Size];
        private readonly int[] second = new int[Size * Size];
        private readonly int[] live = new int[Size * Size];
        private (TileKind Kind, int Turns)[] layout;

        internal static int SignalCount => Layouts.Length;
        private bool ReachesControlCenter => (live[ControlCenterTile] & East) != 0;
        private bool ReachesDecoder => (live[DecoderTile] & East) != 0;
        internal bool ControlCenterPowered => ReachesControlCenter && !ReachesDecoder;
        internal bool DecoderPowered => ReachesDecoder && !ReachesControlCenter;
        internal bool BothConnected => ReachesControlCenter && ReachesDecoder;

        internal TardisPowerCircuit() => SetSignal(0);

        internal void SetSignal(int index) => Configure(index, null);

        internal void RoutePower(int index, bool toDecoder) =>
            Configure(index, toDecoder ? Routes[index].Decoder : Routes[index].Control);

        private void Configure(int index, string route)
        {
            layout = Layouts[index];
            for (int i = 0; i < layout.Length; i++)
            {
                var (kind, turns) = layout[i];
                if (route != null)
                    turns = route[i] - '0';
                first[i] = kind switch
                {
                    TileKind.Fork => West | North | East,
                    TileKind.Straight => North | South,
                    _ => NorthEast
                };
                second[i] = kind == TileKind.Parallel ? SouthWest : 0;
                for (int turn = 0; turn < turns; turn++)
                    Turn(i);
            }
            TracePower();
        }

        internal TileKind KindAt(int index) => layout[index].Kind;
        internal int FirstWireAt(int index) => first[index];
        internal int SecondWireAt(int index) => second[index];
        internal bool IsLive(int index, int wire) => (live[index] & wire) != 0;

        internal void RotateClockwise(int index)
        {
            Turn(index);
            TracePower();
        }

        private void Turn(int index)
        {
            first[index] = Clockwise(first[index]);
            second[index] = Clockwise(second[index]);
        }

        private static int Clockwise(int ports) => ((ports << 1) | (ports >> 3)) & AllPorts;

        private void TracePower()
        {
            Array.Clear(live, 0, live.Length);
            Energize(CoreSourceTile, West);
        }

        private void Energize(int index, int entry)
        {
            int wire = (first[index] & entry) != 0 ? first[index] : second[index];
            if ((wire & entry) == 0 || IsLive(index, wire))
                return;

            // Each channel is visited separately, including both isolated bends on parallel tiles.
            live[index] |= wire;
            if ((wire & North) != 0 && index >= Size)
                Energize(index - Size, South);
            if ((wire & East) != 0 && index % Size < Size - 1)
                Energize(index + 1, West);
            if ((wire & South) != 0 && index < Size * (Size - 1))
                Energize(index + Size, North);
            if ((wire & West) != 0 && index % Size > 0)
                Energize(index - 1, East);
        }
    }
}
