using DB.Entities;
using FluentNHibernate.Mapping;

namespace DB.Mappings
{
    public class GemDropConfigMap : ClassMap<DbGemDropConfig>
    {
        public GemDropConfigMap()
        {
            Table(TableName.GEM_DROP_CONFIG);
            LazyLoad();
            Id(x => x.Identity).Column("id").GeneratedBy.Identity().Not.Nullable();
            Map(x => x.RuleName).Column("rule_name").Not.Nullable().Default("");
            Map(x => x.MinMonsterLevel).Column("min_monster_level").Not.Nullable().Default("1");
            Map(x => x.MaxMonsterLevel).Column("max_monster_level").Not.Nullable().Default("140");
            Map(x => x.BossOnly).Column("boss_only").Not.Nullable().Default("0");
            Map(x => x.Enabled).Column("enabled").Not.Nullable().Default("1");
            Map(x => x.DropChance).Column("drop_chance").Not.Nullable().Default("0.1");
            Map(x => x.NormalChance).Column("normal_chance").Not.Nullable().Default("75");
            Map(x => x.RefinedChance).Column("refined_chance").Not.Nullable().Default("20");
            Map(x => x.SuperChance).Column("super_chance").Not.Nullable().Default("5");
        }
    }
}
