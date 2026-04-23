using DB.Entities;
using DB.Repositories;
using MsgServer.Structures.Entities;
using MsgServer.Structures.Items;
using ServerCore.Common;
using ServerCore.Common.Enums;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MsgServer.Structures
{
    public sealed class HunterMissionState
    {
        public DbMonstertype Monster { get; set; }
        public int RequiredKills { get; set; }
        public int CurrentKills { get; set; }
        public int Tier { get; set; }
        public long ExperienceReward { get; set; }
        public int SilverReward { get; set; }

        public bool IsComplete => CurrentKills >= RequiredKills;
    }

    public static class HunterMissionService
    {
        public const uint HunterNpcId = 65050;

        private const uint MissionEventType = 9100;
        private const uint TargetMonsterDataType = 1;
        private const uint RequiredKillsDataType = 2;
        private const uint CurrentKillsDataType = 3;
        private const uint MissionTierDataType = 4;
        private const uint CompletedMissionsDataType = 5;
        private static readonly uint[] CuratedMonsterIds =
        {
            1,   // Pheasant
            2,   // Turtledove
            3,   // Robin
            4,   // Apparition
            5,   // Poltergeist
            8,   // Ratling
            9,   // FireSpirit
            10,  // Macaque
            11,  // GiantApe
            13,  // Snakeman
            14,  // SandMonster
            16,  // RockMonster
            17,  // BladeGhost
            18,  // Birdman
            20,  // TombBat
            56,  // BloodyBat
            58   // RedDevilL117
        };

        private static readonly int[] HeadgearBases = { 111000, 112000, 113000, 114000, 117000, 118000, 123000, 124000, 131000, 141000 };
        private static readonly int[] ArmorBases = { 130000, 131000, 132000, 133000, 134000, 135000 };
        private static readonly int[] WeaponBases =
        {
            410000, 420000, 421000, 430000, 440000, 450000, 460000, 480000, 481000,
            490000, 500000, 510000, 530000, 540000, 560000, 561000, 580000, 601000, 610000
        };

        public static HunterMissionState GetActiveMission(Character user)
        {
            uint monsterId = GetStatisticValue(user, TargetMonsterDataType);
            if (monsterId == 0 || !ServerKernel.Monsters.TryGetValue(monsterId, out DbMonstertype monster))
                return null;

            int requiredKills = (int)GetStatisticValue(user, RequiredKillsDataType);
            int currentKills = (int)GetStatisticValue(user, CurrentKillsDataType);
            int tier = (int)GetStatisticValue(user, MissionTierDataType);

            if (requiredKills <= 0)
            {
                ClearMission(user);
                return null;
            }

            return BuildMissionState(user, monster, requiredKills, currentKills, tier);
        }

        public static HunterMissionState CreateMission(Character user)
        {
            HunterMissionState activeMission = GetActiveMission(user);
            if (activeMission != null)
                return activeMission;

            DbMonstertype monster = SelectMonsterForUser(user);
            return CreateMission(user, monster);
        }

        public static HunterMissionState CreateMission(Character user, uint monsterId)
        {
            if (!ServerKernel.Monsters.TryGetValue(monsterId, out DbMonstertype monster))
                return null;

            return CreateMission(user, monster);
        }

        public static List<DbMonstertype> GetMissionCandidates(Character user, int amount = 5)
        {
            return GetEligibleMonstersForUser(user)
                .Take(Math.Max(1, amount))
                .ToList();
        }

        private static HunterMissionState CreateMission(Character user, DbMonstertype monster)
        {
            HunterMissionState activeMission = GetActiveMission(user);
            if (activeMission != null)
                return activeMission;

            if (monster == null)
                return null;

            int tier = GetMissionTier(monster.Level);
            int requiredKills = GetRequiredKills(monster.Level, tier);

            SetStatisticValue(user, TargetMonsterDataType, monster.Id);
            SetStatisticValue(user, RequiredKillsDataType, (uint)requiredKills);
            SetStatisticValue(user, CurrentKillsDataType, 0);
            SetStatisticValue(user, MissionTierDataType, (uint)tier);

            return BuildMissionState(user, monster, requiredKills, 0, tier);
        }

        public static HunterMissionState RegisterKill(Character user, DbMonstertype monster)
        {
            HunterMissionState mission = GetActiveMission(user);
            if (mission == null || mission.Monster.Id != monster.Id || mission.IsComplete)
                return mission;

            int currentKills = Math.Min(mission.RequiredKills, mission.CurrentKills + 1);
            SetStatisticValue(user, CurrentKillsDataType, (uint)currentKills);
            HunterMissionState updatedMission = BuildMissionState(user, monster, mission.RequiredKills, currentKills, mission.Tier);

            if (updatedMission.IsComplete)
                user.Send($"Hunting mission complete: {updatedMission.Monster.Name} ({updatedMission.CurrentKills}/{updatedMission.RequiredKills}). Return to the Hunter Master.", ChatTone.TOP_LEFT);
            else
                user.Send($"Hunting mission: {updatedMission.Monster.Name} ({updatedMission.CurrentKills}/{updatedMission.RequiredKills})", ChatTone.TOP_LEFT);

            return updatedMission;
        }

        public static bool ClaimMission(Character user, out string resultMessage)
        {
            HunterMissionState mission = GetActiveMission(user);
            if (mission == null)
            {
                resultMessage = "You do not have an active hunting mission.";
                return false;
            }

            if (!mission.IsComplete)
            {
                resultMessage = $"You still need to hunt {mission.RequiredKills - mission.CurrentKills} more {mission.Monster.Name}.";
                return false;
            }

            if (user.Inventory.RemainingSpace() < 4)
            {
                resultMessage = "You need at least 4 free inventory slots to claim your reward.";
                return false;
            }

            string rewardSummary = AwardMissionRewards(user, mission);
            ClearMission(user);
            resultMessage = rewardSummary;
            return true;
        }

        public static void AbandonMission(Character user)
        {
            ClearMission(user);
        }

        public static string GetMissionSummary(HunterMissionState mission)
        {
            if (mission == null)
                return "No hunting mission is active.";

            return $"{mission.Monster.Name} ({mission.CurrentKills}/{mission.RequiredKills})";
        }

        public static string GetRewardPreview(HunterMissionState mission)
        {
            if (mission == null)
                return "Accept a mission to see the rewards.";

            return $"Reward: {mission.ExperienceReward:N0} EXP, {mission.SilverReward:N0} silver, 1 hunting supply and 1 class equipment reward.";
        }

        private static HunterMissionState BuildMissionState(Character user, DbMonstertype monster, int requiredKills, int currentKills, int tier)
        {
            return new HunterMissionState
            {
                Monster = monster,
                RequiredKills = requiredKills,
                CurrentKills = currentKills,
                Tier = tier > 0 ? tier : GetMissionTier(monster.Level),
                ExperienceReward = CalculateExperienceReward(user, monster, tier > 0 ? tier : GetMissionTier(monster.Level)),
                SilverReward = CalculateSilverReward(monster, requiredKills, tier > 0 ? tier : GetMissionTier(monster.Level))
            };
        }

        private static DbMonstertype SelectMonsterForUser(Character user)
        {
            List<DbMonstertype> candidates = GetEligibleMonstersForUser(user).Take(8).ToList();

            if (candidates.Count == 0)
                return null;

            int topRange = Math.Min(8, candidates.Count);
            return candidates[Calculations.Random.Next(topRange) % topRange];
        }

        private static IEnumerable<DbMonstertype> GetEligibleMonstersForUser(Character user)
        {
            int userLevel = Math.Max(1, (int)user.Level);
            GetMissionLevelRange(userLevel, out int minLevel, out int maxLevel);

            List<DbMonstertype> curatedMonsters = CuratedMonsterIds
                .Where(id => ServerKernel.Monsters.ContainsKey(id))
                .Select(id => ServerKernel.Monsters[id])
                .Where(x => x.Level > 0 && x.Boss == 0 && x.Life > 1 && x.DropMoney > 0)
                .Where(x => !string.IsNullOrEmpty(x.Name))
                .Where(x => !IsIgnoredMonsterName(x.Name))
                .ToList();

            List<DbMonstertype> candidates = curatedMonsters
                .Where(x => x.Level >= minLevel && x.Level <= maxLevel)
                .OrderBy(x => Math.Abs(x.Level - userLevel))
                .ThenBy(x => x.Level)
                .ThenBy(x => x.Name)
                .ToList();

            if (candidates.Count == 0)
            {
                candidates = curatedMonsters
                    .Where(x => x.Level <= Math.Max(5, userLevel + 5))
                    .OrderBy(x => Math.Abs(x.Level - userLevel))
                    .ThenBy(x => x.Level)
                    .ThenBy(x => x.Name)
                    .ToList();
            }

            return candidates;
        }

        private static void GetMissionLevelRange(int userLevel, out int minLevel, out int maxLevel)
        {
            if (userLevel <= 15)
            {
                minLevel = 1;
                maxLevel = 20;
                return;
            }

            if (userLevel <= 40)
            {
                minLevel = Math.Max(1, userLevel - 10);
                maxLevel = userLevel + 8;
                return;
            }

            if (userLevel <= 70)
            {
                minLevel = userLevel - 12;
                maxLevel = userLevel + 10;
                return;
            }

            minLevel = userLevel - 15;
            maxLevel = userLevel + 12;
        }

        private static bool IsIgnoredMonsterName(string name)
        {
            string lower = name.ToLowerInvariant();
            if (name.All(char.IsDigit))
                return true;

            return lower.Contains("guard")
                   || lower.Contains("pole")
                   || lower.Contains("gate")
                   || lower.Contains("statue")
                   || lower.Contains("npc");
        }

        private static int GetMissionTier(int monsterLevel)
        {
            if (monsterLevel <= 30)
                return 1;

            if (monsterLevel <= 70)
                return 2;

            if (monsterLevel <= 110)
                return 3;

            return 4;
        }

        private static int GetRequiredKills(int monsterLevel, int tier)
        {
            if (monsterLevel <= 20)
                return 25;

            if (monsterLevel <= 40)
                return 35;

            if (monsterLevel <= 70)
                return 50;

            if (monsterLevel <= 100)
                return 65;

            return tier >= 4 ? 80 : 70;
        }

        private static long CalculateExperienceReward(Character user, DbMonstertype monster, int tier)
        {
            byte level = (byte)Math.Max(1, Math.Min(140, (int)user.Level));
            if (!ServerKernel.Levelxp.TryGetValue(level, out DbLevexp dbLevexp))
                return Math.Max(5000, monster.Level * 300L);

            switch (tier)
            {
                case 1:
                    return Math.Max(5000L, (long)dbLevexp.Exp / 6);
                case 2:
                    return Math.Max(10000L, (long)dbLevexp.Exp / 5);
                case 3:
                    return Math.Max(15000L, (long)dbLevexp.Exp / 4);
                default:
                    return Math.Max(25000L, (long)dbLevexp.Exp / 3);
            }
        }

        private static int CalculateSilverReward(DbMonstertype monster, int requiredKills, int tier)
        {
            int baseSilver = (int)Math.Max(5000, monster.Level * requiredKills * 35);
            return tier switch
            {
                1 => baseSilver,
                2 => (int)(baseSilver * 1.25f),
                3 => (int)(baseSilver * 1.5f),
                _ => (int)(baseSilver * 1.8f)
            };
        }

        private static string AwardMissionRewards(Character user, HunterMissionState mission)
        {
            user.AwardExperience(mission.ExperienceReward, false, true);
            user.AwardMoney(mission.SilverReward, true);

            uint consumableReward = RollConsumableReward(mission.Tier);
            user.Inventory.Create(consumableReward);

            DbItem equipmentReward = CreateEquipmentReward(user, mission);
            string equipmentName = "class equipment";
            if (equipmentReward != null && user.Inventory.Create(equipmentReward))
            {
                if (ServerKernel.Itemtype.TryGetValue(equipmentReward.Type, out DbItemtype itemtype))
                    equipmentName = itemtype.Name;
            }

            uint completedMissions = GetStatisticValue(user, CompletedMissionsDataType) + 1;
            SetStatisticValue(user, CompletedMissionsDataType, completedMissions);

            var milestoneRewards = new List<string>();
            if (completedMissions % 10 == 0)
            {
                user.Inventory.Create(SpecialItem.TYPE_METEOR);
                milestoneRewards.Add("Meteor");
            }

            if (completedMissions % 50 == 0)
            {
                user.Inventory.Create(SpecialItem.TYPE_DRAGONBALL);
                milestoneRewards.Add("Dragon Ball");
            }

            string consumableName = ServerKernel.Itemtype.TryGetValue(consumableReward, out DbItemtype rewardItem)
                ? rewardItem.Name
                : consumableReward.ToString();

            string milestoneText = milestoneRewards.Count > 0
                ? $" Milestone reward: {string.Join(" and ", milestoneRewards)}."
                : string.Empty;

            return $"Mission completed! You received {mission.ExperienceReward:N0} EXP, {mission.SilverReward:N0} silver, {consumableName} and {equipmentName}.{milestoneText}";
        }

        private static uint RollConsumableReward(int tier)
        {
            int roll = Calculations.Random.Next(100);

            if (tier <= 1)
                return roll < 85 ? SpecialItem.TYPE_METEOR : SpecialItem.TYPE_METEOR_SCROLL;

            if (tier == 2)
            {
                if (roll < 70) return SpecialItem.TYPE_METEOR;
                if (roll < 90) return SpecialItem.TYPE_METEOR_SCROLL;
                return SpecialItem.TYPE_EXP_BALL;
            }

            if (tier == 3)
            {
                if (roll < 55) return SpecialItem.TYPE_METEOR;
                if (roll < 75) return SpecialItem.TYPE_METEOR_SCROLL;
                if (roll < 95) return SpecialItem.TYPE_EXP_BALL;
                return SpecialItem.TYPE_DRAGONBALL;
            }

            if (roll < 40) return SpecialItem.TYPE_METEOR;
            if (roll < 60) return SpecialItem.TYPE_METEOR_SCROLL;
            if (roll < 90) return SpecialItem.TYPE_EXP_BALL;
            return SpecialItem.TYPE_DRAGONBALL;
        }

        private static DbItem CreateEquipmentReward(Character user, HunterMissionState mission)
        {
            int professionGroup = GetProfessionGroup(user.Profession);
            int missionLevel = Math.Max(1, mission?.Monster?.Level ?? (int)user.Level);
            int targetTier = GetBaseTierFromLevel(missionLevel);
            int[] categories = { 0, 2, 4 };

            for (int attempt = 0; attempt < 6; attempt++)
            {
                int category = categories[Calculations.Random.Next(categories.Length) % categories.Length];
                if (TryCreateRewardItemFromCategory(user, professionGroup, missionLevel, targetTier, category, out DbItem item))
                    return item;
            }

            return null;
        }

        private static bool TryCreateRewardItemFromCategory(Character user, int professionGroup, int missionLevel, int targetTier, int category, out DbItem item)
        {
            item = null;
            int[] bases = GetCategoryBases(category);
            if (bases.Length == 0)
                return false;

            var candidates = new List<Tuple<int, int, DbItemtype>>();
            for (int tier = Math.Max(1, targetTier - 1); tier <= Math.Min(9, targetTier + 1); tier++)
            {
                foreach (int baseId in bases)
                {
                    if (TryFindRewardItemtype(baseId, tier, user, professionGroup, missionLevel, out DbItemtype itemtype))
                        candidates.Add(Tuple.Create(baseId, tier, itemtype));
                }
            }

            if (candidates.Count == 0)
                return false;

            candidates = candidates
                .OrderBy(x => Math.Abs(x.Item3.ReqLevel - missionLevel))
                .ThenByDescending(x => x.Item3.ReqLevel)
                .Take(12)
                .ToList();

            Tuple<int, int, DbItemtype> selected = candidates[Calculations.Random.Next(candidates.Count) % candidates.Count];
            uint itemType = ResolveRewardItemType(selected.Item1, selected.Item2);
            if (itemType == 0 || !ServerKernel.Itemtype.TryGetValue(itemType, out DbItemtype finalItemtype))
                return false;

            byte plus = RollPlusReward();
            SocketGem socketOne = SocketGem.NO_SOCKET;
            SocketGem socketTwo = SocketGem.NO_SOCKET;
            RollSocketReward(out socketOne, out socketTwo);

            item = new DbItem
            {
                Type = itemType,
                PlayerId = user.Identity,
                OwnerId = 0,
                Amount = finalItemtype.Amount,
                AmountLimit = finalItemtype.AmountLimit,
                Ident = 0,
                Position = 0,
                Gem1 = (byte)socketOne,
                Gem2 = (byte)socketTwo,
                Magic1 = 0,
                Magic2 = 0,
                Magic3 = plus,
                Data = 0,
                ReduceDmg = 0,
                AddLife = 0,
                AntiMonster = 0,
                ChkSum = 0,
                Plunder = 0,
                RemainingTime = 0,
                Specialflag = 0,
                Color = 3,
                AddlevelExp = 0,
                Monopoly = 0,
                Inscribed = 0,
                ArtifactType = 0,
                ArtifactStart = 0,
                ArtifactExpire = 0,
                ArtifactStabilization = 0,
                StackAmount = 1,
                RefineryType = 0,
                RefineryStart = 0,
                RefineryExpire = 0,
                RefineryStabilization = 0,
                RefineryLevel = 0
            };
            return true;
        }

        private static int[] GetCategoryBases(int category)
        {
            switch (category)
            {
                case 0:
                    return HeadgearBases;
                case 2:
                    return ArmorBases;
                case 4:
                    return WeaponBases;
                default:
                    return Array.Empty<int>();
            }
        }

        private static bool TryFindRewardItemtype(int baseId, int tier, Character user, int professionGroup, int missionLevel, out DbItemtype itemtype)
        {
            int[] qualityDigits = { 4, 3, 6, 7, 8, 9 };
            foreach (int qualityDigit in qualityDigits)
            {
                uint type = (uint)(baseId + (tier * 10) + qualityDigit);
                if (!ServerKernel.Itemtype.TryGetValue(type, out itemtype))
                    continue;

                if (!MatchesProfessionGroup(itemtype.ReqProfession, professionGroup))
                    continue;

                if (!MatchesGender(itemtype.ReqSex, user.Gender))
                    continue;

                if (itemtype.ReqLevel > missionLevel + 5)
                    continue;

                return true;
            }

            itemtype = null;
            return false;
        }

        private static bool MatchesProfessionGroup(byte reqProfession, int professionGroup)
        {
            if (professionGroup == 3)
                return reqProfession >= 100;

            return professionGroup switch
            {
                0 => reqProfession >= 10 && reqProfession <= 15,
                1 => reqProfession >= 20 && reqProfession <= 25,
                2 => reqProfession >= 40 && reqProfession <= 45,
                _ => false
            };
        }

        private static bool MatchesGender(byte reqSex, int gender)
        {
            return reqSex == 0 || reqSex >= 3 || reqSex == gender;
        }

        private static int GetProfessionGroup(int profession)
        {
            if (profession >= 100)
                return 3;

            int normalized = profession / 10 * 10;
            if (normalized >= 40)
                return 2;

            if (normalized >= 20)
                return 1;

            return 0;
        }

        private static int GetBaseTierFromLevel(int level)
        {
            if (level <= 15)
                return 1;

            if (level <= 30)
                return 3;

            if (level <= 50)
                return 5;

            if (level <= 70)
                return 7;

            if (level <= 90)
                return 8;

            return 9;
        }

        private static uint ResolveRewardItemType(int baseId, int tier)
        {
            int roll = Calculations.Random.Next(100);
            int qualityDigit;
            if (roll < 3)
                qualityDigit = 9;
            else if (roll < 15)
                qualityDigit = 8;
            else if (roll < 40)
                qualityDigit = 7;
            else if (roll < 80)
                qualityDigit = 6;
            else
                qualityDigit = Calculations.Random.Next(2) == 0 ? 3 : 4;

            uint type = (uint)(baseId + (tier * 10) + qualityDigit);
            if (ServerKernel.Itemtype.ContainsKey(type))
                return type;

            int[] fallbackDigits = { 6, 7, 8, 9, 4, 3 };
            foreach (int fallbackDigit in fallbackDigits)
            {
                type = (uint)(baseId + (tier * 10) + fallbackDigit);
                if (ServerKernel.Itemtype.ContainsKey(type))
                    return type;
            }

            return 0;
        }

        private static byte RollPlusReward()
        {
            int roll = Calculations.Random.Next(100);
            if (roll < 3)
                return 2;

            if (roll < 15)
                return 1;

            return 0;
        }

        private static void RollSocketReward(out SocketGem socketOne, out SocketGem socketTwo)
        {
            socketOne = SocketGem.NO_SOCKET;
            socketTwo = SocketGem.NO_SOCKET;

            int roll = Calculations.Random.Next(100);
            if (roll < 5)
            {
                socketOne = SocketGem.EMPTY_SOCKET;
                socketTwo = SocketGem.EMPTY_SOCKET;
                return;
            }

            if (roll < 25)
                socketOne = SocketGem.EMPTY_SOCKET;
        }

        private static void ClearMission(Character user)
        {
            SetStatisticValue(user, TargetMonsterDataType, 0);
            SetStatisticValue(user, RequiredKillsDataType, 0);
            SetStatisticValue(user, CurrentKillsDataType, 0);
            SetStatisticValue(user, MissionTierDataType, 0);
        }

        private static uint GetStatisticValue(Character user, uint dataType)
        {
            ulong key = GetStatisticKey(dataType);
            return user.Statistics.TryGetValue(key, out DbStatistic statistic) ? statistic.Data : 0;
        }

        private static void SetStatisticValue(Character user, uint dataType, uint value)
        {
            ulong key = GetStatisticKey(dataType);
            if (!user.Statistics.TryGetValue(key, out DbStatistic statistic))
            {
                statistic = new DbStatistic
                {
                    PlayerIdentity = user.Identity,
                    PlayerName = user.Name,
                    EventType = MissionEventType,
                    DataType = dataType,
                    Data = value,
                    Timestamp = (uint)UnixTimestamp.Timestamp()
                };

                new StatisticRepository().SaveOrUpdate(statistic);
                user.Statistics.TryAdd(key, statistic);
                return;
            }

            statistic.Data = value;
            statistic.Timestamp = (uint)UnixTimestamp.Timestamp();
            new StatisticRepository().SaveOrUpdate(statistic);
        }

        private static ulong GetStatisticKey(uint dataType)
        {
            return MissionEventType + (dataType << 32);
        }
    }
}
