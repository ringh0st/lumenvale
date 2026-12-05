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
                name = "The Sleeping Crystal",
                parTurns = 5,
                rows = new[]
                {
                    @".o.......o.",
                    @"...R.|#.#-.",
                    @"..o...###..",
                    @".|#..\*.#.o",
                    @"..#####.*C.",
                    @"R.*.o...#..",
                    @"..#..*..G.o",
                    @".^S###..X..",
                    @"o..L...oL..",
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
