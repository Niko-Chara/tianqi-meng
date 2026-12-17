namespace Tianqi.Core.Battle
{
    /// <summary>四维。力量 a、体质 b、敏捷 c、精神 d</summary>
    public struct Stats
    {
        public int Strength;
        public int Constitution;
        public int Agility;
        public int Spirit;

        public Stats(int strength, int constitution, int agility, int spirit)
        {
            Strength = strength;
            Constitution = constitution;
            Agility = agility;
            Spirit = spirit;
        }
    }

    /// <summary>由四维换算出来的面板。法术三项等法师规则确定后再补</summary>
    public readonly struct Panel
    {
        public readonly int Attack;
        public readonly int MaxHp;
        public readonly int Speed;

        public Panel(int attack, int maxHp, int speed)
        {
            Attack = attack;
            MaxHp = maxHp;
            Speed = speed;
        }

        public static Panel FromStats(Stats s)
            => new Panel(6 + s.Strength, 20 + 4 * s.Constitution, 10 + 2 * s.Agility);

        public override string ToString()
            => $"攻击伤害 {Attack} / 生命 {MaxHp} / 速度 {Speed}";
    }
}
