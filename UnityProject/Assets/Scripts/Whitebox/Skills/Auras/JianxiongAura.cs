using UnityEngine;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 魏·曹操「奸雄」：友军每击杀一个敌方，本局累计攻击力提升。
    /// 越战越强，体现魏国侵略性的战术风格。
    /// </summary>
    [CreateAssetMenu(fileName = "Aura_奸雄", menuName = "武侠象棋/主君光环/奸雄", order = 2)]
    public class JianxiongAura : LordAura
    {
        [Tooltip("每次击杀提升的攻击力")]
        public int attackPerKill = 1;

        [Tooltip("攻击力提升上限")]
        public int maxBonus = 5;

        // 运行时累计（本局内有效）
        [System.NonSerialized] int accumulated;

        public override void OnAllyCapture(ChessPiece killer, ChessPiece victim, GameManager gm)
        {
            if (accumulated >= maxBonus) return;
            accumulated += attackPerKill;
            Debug.Log($"[奸雄] 主君曹操因 {killer.displayName} 斩杀 {victim.displayName} 而振奋，攻击力 +{accumulated}");
        }

        public override int BonusAttack(GameManager gm)
        {
            return accumulated;
        }

        /// <summary>每关开始时重置累计（由 GameManager.StartLevel 调用）。</summary>
        public override void OnLevelStart(GameManager gm)
        {
            accumulated = 0;
        }
    }
}
