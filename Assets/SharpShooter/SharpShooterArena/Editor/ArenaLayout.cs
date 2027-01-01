// Generated from the renderer differences between MainLevel and the approved bridge study.
// Each entry targets one material slot. Renderer IDs disambiguate repeated object names.
namespace SharpShooter.Arena.Editor
{
    internal static partial class ArenaTransfer
    {
        internal enum Finish { Floor, Platform, Wall, Pillar, Structure, Trim, Riser, Lamp }

        private readonly struct Slot
        {
            public readonly ulong RendererId;
            public readonly int Index;
            public readonly int Count;
            public readonly Finish Role;

            public Slot(ulong id, int index, int count, Finish role)
            {
                RendererId = id;
                Index = index;
                Count = count;
                Role = role;
            }
        }

        private static string OriginalGuid(Finish role)
        {
            switch (role)
            {
                case Finish.Floor: return "e9d076cb30f2ebe49a370434dbe1873b";
                case Finish.Lamp: return "1604800c20c81504a83910d93e840155";
                case Finish.Pillar: return "4714a817999fb8544a446377db6c4b4a";
                case Finish.Platform: return "9afbfee400ccfb8468586c8b8df5ff7f";
                case Finish.Riser: return "c22777d6e868e4f2fb421913386b154e";
                case Finish.Structure: return "373f0c420f7247448958dc733c0f0732";
                case Finish.Trim: return "c5c35d4b45e003c4186c4c140e546eb2";
                case Finish.Wall: return "4714a817999fb8544a446377db6c4b4a";
                default: throw new System.ArgumentOutOfRangeException(nameof(role));
            }
        }

        private static readonly Slot[] Layout =
        {
            new Slot(22427189UL, 0, 1, Finish.Trim), // Pipe (38)
            new Slot(25931633UL, 0, 1, Finish.Trim), // Pipe (46)
            new Slot(60411426UL, 0, 1, Finish.Trim), // Pipe (9)
            new Slot(73664739UL, 0, 1, Finish.Trim), // Pipe (48)
            new Slot(86178701UL, 0, 1, Finish.Trim), // Pipe (19)
            new Slot(107437231UL, 0, 1, Finish.Trim), // Pipe (53)
            new Slot(117331255UL, 1, 2, Finish.Structure), // Cube (4)
            new Slot(136734538UL, 1, 2, Finish.Structure), // Cube (5)
            new Slot(162143140UL, 0, 1, Finish.Trim), // Pipe (32)
            new Slot(164631740UL, 0, 1, Finish.Trim), // Pipe (45)
            new Slot(224018255UL, 0, 1, Finish.Trim), // Pipe (39)
            new Slot(228132980UL, 1, 2, Finish.Wall), // Ceiling
            new Slot(240689169UL, 1, 3, Finish.Floor), // Base
            new Slot(240689169UL, 2, 3, Finish.Wall), // Base
            new Slot(254317193UL, 0, 1, Finish.Trim), // Pipe (52)
            new Slot(263016367UL, 0, 1, Finish.Trim), // Pipe (7)
            new Slot(281858573UL, 0, 1, Finish.Trim), // Pipe (12)
            new Slot(297196398UL, 0, 1, Finish.Trim), // Pipe (48)
            new Slot(302861554UL, 0, 1, Finish.Trim), // Pipe (11)
            new Slot(336768746UL, 0, 1, Finish.Trim), // Pipe (49)
            new Slot(348541016UL, 0, 1, Finish.Trim), // Pipe (13)
            new Slot(351075297UL, 0, 1, Finish.Trim), // Pipe (44)
            new Slot(355477695UL, 1, 3, Finish.Structure), // Cube (2)
            new Slot(355477695UL, 2, 3, Finish.Platform), // Cube (2)
            new Slot(366967909UL, 1, 3, Finish.Platform), // Cube (1)
            new Slot(366967909UL, 2, 3, Finish.Structure), // Cube (1)
            new Slot(373940253UL, 0, 1, Finish.Trim), // Pipe (22)
            new Slot(387042639UL, 0, 1, Finish.Trim), // Pipe (2)
            new Slot(404017961UL, 0, 1, Finish.Trim), // Pipe (42)
            new Slot(451021169UL, 1, 3, Finish.Structure), // Platform Bridge (1)
            new Slot(451021169UL, 2, 3, Finish.Platform), // Platform Bridge (1)
            new Slot(483186861UL, 0, 1, Finish.Trim), // Pipe (45)
            new Slot(489994781UL, 0, 1, Finish.Trim), // Pipe (5)
            new Slot(520187880UL, 0, 1, Finish.Trim), // Pipe (21)
            new Slot(566955073UL, 0, 1, Finish.Trim), // Pipe (27)
            new Slot(595861290UL, 0, 1, Finish.Trim), // Pipe (57)
            new Slot(600463146UL, 0, 1, Finish.Trim), // Pipe (40)
            new Slot(622249847UL, 0, 3, Finish.Riser), // Probuilder Stairs Mesh
            new Slot(622249847UL, 1, 3, Finish.Platform), // Probuilder Stairs Mesh
            new Slot(622249847UL, 2, 3, Finish.Structure), // Probuilder Stairs Mesh
            new Slot(653251261UL, 0, 1, Finish.Trim), // Pipe (4)
            new Slot(690667191UL, 1, 3, Finish.Platform), // Cube (1)
            new Slot(690667191UL, 2, 3, Finish.Structure), // Cube (1)
            new Slot(704068050UL, 0, 1, Finish.Trim), // Pipe (18)
            new Slot(727107714UL, 0, 1, Finish.Trim), // Pipe (3)
            new Slot(766613910UL, 0, 1, Finish.Trim), // Pipe (46)
            new Slot(804598158UL, 0, 1, Finish.Trim), // Pipe (49)
            new Slot(828307137UL, 0, 1, Finish.Trim), // Pipe
            new Slot(828876459UL, 1, 2, Finish.Structure), // Cylinder (3)
            new Slot(840237465UL, 0, 1, Finish.Trim), // Pipe (35)
            new Slot(862535717UL, 0, 1, Finish.Trim), // Pipe (41)
            new Slot(865304297UL, 1, 3, Finish.Structure), // Cube
            new Slot(865304297UL, 2, 3, Finish.Platform), // Cube
            new Slot(878139502UL, 0, 1, Finish.Trim), // Pipe (25)
            new Slot(905805669UL, 0, 1, Finish.Trim), // Pipe (17)
            new Slot(917403765UL, 0, 1, Finish.Trim), // Pipe (10)
            new Slot(952382135UL, 1, 2, Finish.Structure), // Door
            new Slot(999601982UL, 0, 1, Finish.Trim), // Pipe (55)
            new Slot(1061948260UL, 0, 1, Finish.Trim), // Pipe (30)
            new Slot(1087991313UL, 0, 1, Finish.Trim), // Pipe (23)
            new Slot(1093250541UL, 0, 1, Finish.Trim), // Pipe (31)
            new Slot(1118197045UL, 0, 1, Finish.Trim), // Pipe (50)
            new Slot(1158127332UL, 0, 1, Finish.Trim), // Pipe (44)
            new Slot(1192845271UL, 0, 1, Finish.Trim), // Pipe (51)
            new Slot(1195723823UL, 0, 1, Finish.Trim), // Pipe (29)
            new Slot(1253102829UL, 0, 1, Finish.Trim), // Pipe (33)
            new Slot(1295226542UL, 0, 1, Finish.Trim), // Pipe (47)
            new Slot(1305445515UL, 0, 1, Finish.Trim), // Pipe (24)
            new Slot(1331420921UL, 0, 1, Finish.Trim), // Pipe (44)
            new Slot(1337140522UL, 1, 2, Finish.Structure), // Cylinder (4)
            new Slot(1404564303UL, 1, 2, Finish.Structure), // Cylinder (1)
            new Slot(1427031161UL, 0, 1, Finish.Trim), // Pipe (59)
            new Slot(1429646554UL, 0, 1, Finish.Trim), // Pipe (49)
            new Slot(1448966341UL, 0, 1, Finish.Trim), // Pipe (26)
            new Slot(1493525515UL, 0, 1, Finish.Trim), // Pipe (34)
            new Slot(1563041475UL, 0, 1, Finish.Trim), // Pipe (20)
            new Slot(1573803835UL, 0, 1, Finish.Trim), // Pipe (16)
            new Slot(1629105123UL, 0, 1, Finish.Trim), // Pipe (50)
            new Slot(1629125291UL, 1, 2, Finish.Pillar), // Cylinder (7)
            new Slot(1632501132UL, 0, 1, Finish.Trim), // Pipe (48)
            new Slot(1654401258UL, 0, 1, Finish.Trim), // Pipe (50)
            new Slot(1662426489UL, 0, 1, Finish.Trim), // Pipe (45)
            new Slot(1721778871UL, 0, 1, Finish.Trim), // Pipe (45)
            new Slot(1730882938UL, 1, 2, Finish.Structure), // Cylinder (2)
            new Slot(1738104796UL, 1, 3, Finish.Structure), // Cube
            new Slot(1738104796UL, 2, 3, Finish.Platform), // Cube
            new Slot(1740795054UL, 0, 1, Finish.Trim), // Pipe (49)
            new Slot(1790067549UL, 1, 3, Finish.Structure), // Platform Bridge (2)
            new Slot(1790067549UL, 2, 3, Finish.Platform), // Platform Bridge (2)
            new Slot(1794279911UL, 0, 1, Finish.Trim), // Pipe (49)
            new Slot(1796041260UL, 0, 1, Finish.Trim), // Pipe (6)
            new Slot(1823272370UL, 0, 1, Finish.Trim), // Pipe (48)
            new Slot(1850078155UL, 0, 1, Finish.Trim), // Pipe (56)
            new Slot(1884904322UL, 0, 1, Finish.Trim), // Pipe (28)
            new Slot(1899188915UL, 0, 1, Finish.Trim), // Pipe (44)
            new Slot(1915454351UL, 0, 1, Finish.Trim), // Pipe (49)
            new Slot(1920752390UL, 0, 1, Finish.Trim), // Pipe (36)
            new Slot(1929135212UL, 0, 1, Finish.Trim), // Pipe (50)
            new Slot(1978830180UL, 1, 3, Finish.Structure), // Platform Bridge
            new Slot(1978830180UL, 2, 3, Finish.Platform), // Platform Bridge
            new Slot(2005507472UL, 0, 1, Finish.Trim), // Pipe (43)
            new Slot(2018833907UL, 0, 1, Finish.Trim), // Pipe (48)
            new Slot(2032937254UL, 0, 1, Finish.Trim), // Pipe (44)
            new Slot(2033712359UL, 0, 1, Finish.Trim), // Pipe (58)
            new Slot(2042068566UL, 0, 1, Finish.Trim), // Pipe (46)
            new Slot(2045066782UL, 1, 2, Finish.Structure), // Cube (3)
            new Slot(2054456527UL, 0, 1, Finish.Trim), // Pipe (37)
            new Slot(2058029753UL, 1, 2, Finish.Structure), // Cube (2)
            new Slot(2066147090UL, 0, 1, Finish.Trim), // Pipe (8)
            new Slot(2085411409UL, 0, 1, Finish.Trim), // Pipe (48)
            new Slot(2114978904UL, 0, 1, Finish.Trim), // Pipe (45)
            new Slot(2134908180UL, 1, 2, Finish.Pillar), // Cylinder (5)
            new Slot(2143063265UL, 1, 2, Finish.Pillar), // Cylinder (6)
            new Slot(7651116852422468248UL, 1, 2, Finish.Lamp), // Generator_Light_02
        };
    }
}
