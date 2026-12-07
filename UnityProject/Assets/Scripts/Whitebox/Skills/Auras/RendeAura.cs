using System.Linq;
using UnityEngine;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 蜀·刘备「仁德」：每回合开始时，最虚弱的友军恢复气血。
    /// 体现刘备仁厚、庇护部下的定位。
    /// </summary>
    [CreateAssetMenu(fileName = "Aura_仁德", menuName = "武侠象棋/主君光环/仁德", order = 0)]
    public class RendeAura : LordAura
    {
        [Tooltip("每回合恢复的气血量")]
        public int healAmount = 2;

        public override void OnPlayerTurnStart(GameManager gm)
        {
            var allies = gm.Board.GetCamp(Camp.Player);
            if (allies == null || allies.Count == 0) return;

            // 找到气血比例最低的友军
            var weakest = allies
                .Where(p => p.currentHealth < p.maxHealth)
                .OrderBy(p => (float)p.currentHealth / Mathf.Max(1, p.maxHealth))
                .FirstOrDefault();

            if (weakest == null) return;   // 全员满血

            gm.HealPiece(weakest, healAmount);
            Debug.Log($"[仁德] 主君刘备庇护最虚弱的 {weakest.displayName}");
        }
    }
}
