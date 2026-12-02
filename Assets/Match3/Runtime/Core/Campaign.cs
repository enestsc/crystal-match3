using System;

namespace Match3Workshop.Core
{
    public static class Campaign
    {
        public const int Count = 3;
        public static readonly string[] Names = { "Ayışığı Serası", "Kehribar Avlusu", "Mavi Saat" };
        public static readonly string[] TargetNames = { "Zümrüt", "Kehribar", "Safir" };
        public static readonly string[] ShapeNames = { "Yeşil sekizgenler", "Altın altıgenler", "Mavi damlalar" };
        public static LevelDefinition Level(int index)
        {
            switch (index)
            {
                case 0: return new LevelDefinition(8, 8, 22, TileKind.Emerald, 18);
                case 1: return new LevelDefinition(8, 8, 22, TileKind.Amber, 24);
                case 2: return new LevelDefinition(8, 8, 24, TileKind.Azure, 30);
                default: throw new ArgumentOutOfRangeException("index");
            }
        }
    }
}
