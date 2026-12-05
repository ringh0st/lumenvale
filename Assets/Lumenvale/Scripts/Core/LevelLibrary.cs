namespace Lumenvale
{
    /// <summary>
    /// All levels live here as letter pictures. To change a level, edit the picture.
    /// See LevelDefinition for what each letter means.
    /// </summary>
    public static class LevelLibrary
    {
        public static readonly LevelDefinition[] Levels =
        {
            new LevelDefinition
            {
                name = "The Enchanted Swamp",
                parTurns = 4,
                gateOpensAtCrystals = 1,
                rows = new[]
                {
                    @".T..r....#.T.",
                    @"..o..\*.CB.C.",
                    @"T..m..####L.r",
                    @".r.o...#..m..",
                    @".T...C.GL.T..",
                    @"..o.r..*...o.",
                    @".>...\.#..r..",
                    @"m.S#*###..T..",
                    @".o..L..r.o...",
                },
            },
        };

        public static LevelDefinition Get(int index)
        {
            if (index < 0) index = 0;
            return Levels[index % Levels.Length];
        }
    }
}
