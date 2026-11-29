using System.Collections.Generic;
namespace AOC.ModernWarfare
{
    public interface IGameApiAdapter
    {
        IEnumerable<NationState> ReadNations();
        IEnumerable<FrontSnapshot> ReadFronts();
        IReadOnlyDictionary<string, TerritoryNode> ReadTerritories();
        bool TryApplyManpowerState(string nationId, int active, int reserve);
        bool TrySubmitAiOrder(AiAssessment assessment);
    }
    public static class GameApiNames
    {
        public const string Nation = "Nation";
        public const string NationBase = "NationBase";
        public const string War = "War";
        public const string BattleLogic = "BattleLogic";
        public const string WarBorder = "WarBorder";
        public const string NationLogic = "NationLogic";
        public const string Map = "Map";
        public const string NationWars = "wars";
        public const string NationTiles = "tiles";
        public const string NationOccupiedTiles = "occupiedTiles";
        public const string NationCities = "cities";
        public const string NationNeighbours = "neighbours";
        public const string WarAttackers = "attackers";
        public const string WarDefenders = "defenders";
        public const string WarBorderUnitsByTile = "unitsByTile";
    }
}