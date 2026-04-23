namespace DB.Entities
{
    public class DbGemDropConfig
    {
        public virtual uint Identity { get; set; }
        public virtual string RuleName { get; set; }
        public virtual byte MinMonsterLevel { get; set; }
        public virtual byte MaxMonsterLevel { get; set; }
        public virtual byte BossOnly { get; set; }
        public virtual byte Enabled { get; set; }
        public virtual float DropChance { get; set; }
        public virtual float NormalChance { get; set; }
        public virtual float RefinedChance { get; set; }
        public virtual float SuperChance { get; set; }
    }
}
