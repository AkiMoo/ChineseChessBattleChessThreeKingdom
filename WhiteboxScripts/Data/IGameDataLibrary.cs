namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 资产注册表接口：按名字回查 ScriptableObject。
    /// 由具体实现（如 Resources 加载 / 资产列表）提供。
    ///
    /// 抽成独立接口是为了让存档逻辑可离线测试（不依赖 Unity 的 PlayerPrefs）。
    /// </summary>
    public interface IGameDataLibrary
    {
        LordDefinition FindLord(string name);
        CharacterDefinition FindCharacter(string name);
        LevelDefinition FindLevel(string name);
    }
}
