using System.Collections.Generic;
using UnityEngine;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 羁绊定义目录（全部 SynergyDefinition 资产）。
    ///
    /// 为什么不挂在 GameManager 上：GameManager 挂在战斗面板里，布阵阶段那个面板是
    /// SetActive(false)，Instance 还是 null。而布阵盘必须在这时就把"桃园结义"这类
    /// 羁绊的连线画出来，所以定义的加载要独立于战斗阶段的组件。
    ///
    /// 走 Resources 而不是 AssetDatabase，打包后同样能加载。
    /// </summary>
    public static class SynergyCatalog
    {
        const string ResourcePath = "GameData/Synergies";

        static List<SynergyDefinition> all;

        /// <summary>全部羁绊定义（首次访问时从 Resources 加载并缓存）。</summary>
        public static IReadOnlyList<SynergyDefinition> All
        {
            get
            {
                if (all == null)
                {
                    all = new List<SynergyDefinition>();
                    foreach (var syn in Resources.LoadAll<SynergyDefinition>(ResourcePath))
                        if (syn != null) all.Add(syn);
                }
                return all;
            }
        }
    }
}
