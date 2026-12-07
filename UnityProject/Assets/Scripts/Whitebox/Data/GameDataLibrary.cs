using System.Collections.Generic;
using UnityEngine;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 资产注册表实现：从 Resources 目录按名字回查 ScriptableObject。
    ///
    /// 约定目录（首次使用需在 Unity 里把资产放入对应文件夹）：
    ///   Assets/Resources/GameData/Lords/       LordDefinition
    ///   Assets/Resources/GameData/Characters/  CharacterDefinition
    ///   Assets/Resources/GameData/Levels/      LevelDefinition
    ///
    /// 缓存首次加载结果，避免反复 Resources.LoadAll。
    /// </summary>
    public class GameDataLibrary : IGameDataLibrary
    {
        public const string LordsPath = "GameData/Lords";
        public const string CharactersPath = "GameData/Characters";
        public const string LevelsPath = "GameData/Levels";

        static GameDataLibrary instance;
        /// <summary>全局单例（懒加载）。</summary>
        public static GameDataLibrary Instance => instance ??= new GameDataLibrary();

        readonly Dictionary<string, LordDefinition> lords = new Dictionary<string, LordDefinition>();
        readonly Dictionary<string, CharacterDefinition> characters = new Dictionary<string, CharacterDefinition>();
        readonly Dictionary<string, LevelDefinition> levels = new Dictionary<string, LevelDefinition>();

        bool loaded;

        /// <summary>加载（或重新加载）所有资产索引。</summary>
        public void EnsureLoaded()
        {
            if (loaded) return;
            loaded = true;

            foreach (var a in Resources.LoadAll<LordDefinition>(LordsPath))
                if (a != null && !lords.ContainsKey(a.displayName)) lords[a.displayName] = a;

            foreach (var a in Resources.LoadAll<CharacterDefinition>(CharactersPath))
                if (a != null && !characters.ContainsKey(a.displayName)) characters[a.displayName] = a;

            foreach (var a in Resources.LoadAll<LevelDefinition>(LevelsPath))
                if (a != null && !levels.ContainsKey(a.levelName)) levels[a.levelName] = a;

            Debug.Log($"[资产库] 主君 {lords.Count} / 角色 {characters.Count} / 关卡 {levels.Count}");
        }

        /// <summary>强制重新加载（资产变动后调用）。</summary>
        public void Reload()
        {
            lords.Clear(); characters.Clear(); levels.Clear();
            loaded = false;
            EnsureLoaded();
        }

        public LordDefinition FindLord(string name)
        {
            EnsureLoaded();
            if (string.IsNullOrEmpty(name)) return null;
            return lords.TryGetValue(name, out var d) ? d : null;
        }

        public CharacterDefinition FindCharacter(string name)
        {
            EnsureLoaded();
            if (string.IsNullOrEmpty(name)) return null;
            return characters.TryGetValue(name, out var d) ? d : null;
        }

        public LevelDefinition FindLevel(string name)
        {
            EnsureLoaded();
            if (string.IsNullOrEmpty(name)) return null;
            return levels.TryGetValue(name, out var d) ? d : null;
        }

        // ===== 便捷查询（供 UI 列表用）=====

        public IEnumerable<LordDefinition> AllLords { get { EnsureLoaded(); return lords.Values; } }
        public IEnumerable<CharacterDefinition> AllCharacters { get { EnsureLoaded(); return characters.Values; } }
        public IEnumerable<LevelDefinition> AllLevels { get { EnsureLoaded(); return levels.Values; } }
    }
}
