namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 角色技能逻辑接口。
    /// 两套实现共用同一组钩子：
    ///   ① CharacterSkill（ScriptableObject 资产，在编辑器里配到 skillLogic）
    ///   ② SkillLibrary 里按 skillName 注册的纯代码技能（无需美术/资源，改文本即可生效）
    ///
    /// 全部方法都有默认空实现，具体技能只覆写它需要的那一两个。
    /// </summary>
    public interface ISkillLogic
    {
        /// <summary>该角色所在阵营的回合开始（仅在场时）。</summary>
        void OnTurnStart(ChessPiece self, GameManager gm) { }

        /// <summary>该角色移动后。</summary>
        void OnMove(ChessPiece self, MoveInfo move, GameManager gm) { }

        /// <summary>该角色击杀敌方单位后。</summary>
        void OnCapture(ChessPiece self, ChessPiece victim, GameManager gm) { }

        /// <summary>主动技能：条件是否满足（行动机会、目标等）。</summary>
        bool CanActivate(ChessPiece self, GameManager gm) => false;

        /// <summary>主动技能：执行。返回 false 表示未生效、不消耗行动。</summary>
        bool OnActivate(ChessPiece self, GameManager gm) => false;

        /// <summary>
        /// 攻击力修正。在羁绊、主君光环、士近卫之后应用，
        /// 是「咆哮」这类"看场上局势改数值"的技能的落脚点。
        /// </summary>
        int ModifyAttack(ChessPiece self, GameManager gm, int atk) => atk;

        /// <summary>一次攻击结算完毕（击杀与否都会调用），溅射类技能挂这里。</summary>
        void OnAttackResolved(ChessPiece self, ChessPiece victim, GameManager gm) { }
    }
}
