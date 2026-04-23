DROP TABLE IF EXISTS `cq_gem_drop_config`;

CREATE TABLE `cq_gem_drop_config` (
  `id` int(10) unsigned NOT NULL AUTO_INCREMENT,
  `rule_name` varchar(64) NOT NULL DEFAULT '',
  `min_monster_level` tinyint(3) unsigned NOT NULL DEFAULT '1',
  `max_monster_level` tinyint(3) unsigned NOT NULL DEFAULT '140',
  `boss_only` tinyint(1) unsigned NOT NULL DEFAULT '0',
  `enabled` tinyint(1) unsigned NOT NULL DEFAULT '1',
  `drop_chance` float NOT NULL DEFAULT '0.1',
  `normal_chance` float NOT NULL DEFAULT '75',
  `refined_chance` float NOT NULL DEFAULT '20',
  `super_chance` float NOT NULL DEFAULT '5',
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8;

INSERT INTO `cq_gem_drop_config`
(`rule_name`, `min_monster_level`, `max_monster_level`, `boss_only`, `enabled`, `drop_chance`, `normal_chance`, `refined_chance`, `super_chance`)
VALUES
('Normal Low', 1, 69, 0, 1, 0.20, 92, 7, 1),
('Normal Mid', 70, 119, 0, 1, 0.35, 82, 14, 4),
('Normal High', 120, 140, 0, 1, 0.60, 72, 20, 8),
('Boss Any', 1, 140, 1, 1, 2.00, 55, 30, 15);
