namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 离线校验用的资产库：角色从 AssetCatalog（脚本导出的真实资产快照）里取，
    /// 关卡/主君返回 null（故事线是程序化构建的，用不到资产）。
    /// 这样 Reward() 能解析出真正的奖励池，缺资产的名字会按原样打警告暴露出来。
    /// </summary>
    public class GameDataLibrary : IGameDataLibrary
    {
        public static readonly GameDataLibrary Instance = new GameDataLibrary();

        public LordDefinition FindLord(string name) => null;

        public CharacterDefinition FindCharacter(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            return AssetCatalog.Characters.TryGetValue(name, out var def) ? def : null;
        }

        public LevelDefinition FindLevel(string name) => null;
    }
}
