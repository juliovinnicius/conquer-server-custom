using MsgServer.Network.GameServer.Npcs;
using MsgServer.Structures;
using MsgServer.Structures.Entities;
using ServerCore.Networking.Packets;

namespace MsgServer.Network.GameServer.Npcs.Dialogs
{
    public class HunterMasterNpc : INpcDialogHandler
    {
        public uint NpcId => HunterMissionService.HunterNpcId;

        public void HandleDialog(Character user, MsgTaskDialog msg, TQDialog dialog)
        {
            dialog.SetAvatar(30);
            byte controlId = msg.OptionId;

            switch (controlId)
            {
                case 0:
                    ShowMainDialog(user, dialog);
                    break;

                case 1:
                    AcceptMission(user, dialog);
                    break;

                case 2:
                    ClaimMission(user, dialog);
                    break;

                case 3:
                    ShowRewardPreview(user, dialog);
                    break;

                case 4:
                    AbandonMission(user, dialog);
                    break;

                case 5:
                    ShowMissionChoices(user, dialog, 0);
                    break;

                case 20:
                case 21:
                case 22:
                case 23:
                case 24:
                case 25:
                case 26:
                case 27:
                    AcceptSelectedMission(user, dialog, 0, controlId - 20);
                    break;

                case 30:
                case 31:
                case 32:
                case 33:
                    ShowMissionChoices(user, dialog, controlId - 30);
                    break;

                case 40:
                case 41:
                case 42:
                case 43:
                case 44:
                case 45:
                case 46:
                case 47:
                    AcceptSelectedMission(user, dialog, 1, controlId - 40);
                    break;

                case 50:
                case 51:
                case 52:
                case 53:
                case 54:
                case 55:
                case 56:
                case 57:
                    AcceptSelectedMission(user, dialog, 2, controlId - 50);
                    break;

                case 60:
                case 61:
                case 62:
                case 63:
                case 64:
                case 65:
                case 66:
                case 67:
                    AcceptSelectedMission(user, dialog, 3, controlId - 60);
                    break;
            }
        }

        private static void ShowMainDialog(Character user, TQDialog dialog)
        {
            HunterMissionState mission = HunterMissionService.GetActiveMission(user);
            if (mission == null)
            {
                dialog.AddText($"Hunter, the lands are dangerous and full of prey. If you want fast progress, I can assign a hunting mission scaled to your level.");
                dialog.AddText("\nComplete it and you will receive EXP, silver, hunting supplies and a class equipment reward.");
                dialog.AddOption("Give me a random mission", 1);
                dialog.AddOption("Let me choose the target", 5);
                dialog.AddOption("Maybe later", 255);
                dialog.Show();
                return;
            }

            dialog.AddText($"Your current hunt target is {mission.Monster.Name}.");
            dialog.AddText($"\nProgress: {mission.CurrentKills}/{mission.RequiredKills}.");
            dialog.AddText($"\n{HunterMissionService.GetRewardPreview(mission)}");

            if (mission.IsComplete)
            {
                dialog.AddOption("Claim my reward", 2);
            }
            else
            {
                dialog.AddOption("Show reward again", 3);
                dialog.AddOption("Abandon mission", 4);
            }

            dialog.AddOption("Close", 255);
            dialog.Show();
        }

        private static void AcceptMission(Character user, TQDialog dialog)
        {
            HunterMissionState mission = HunterMissionService.CreateMission(user);
            if (mission == null)
            {
                dialog.AddText("I could not find a suitable target for you right now. Try again in a moment.");
                dialog.AddOption("Alright", 255);
                dialog.Show();
                return;
            }

            dialog.AddText($"Your hunt has begun. Defeat {mission.RequiredKills} {mission.Monster.Name}.");
            dialog.AddText($"\nRecommended prey level: {mission.Monster.Level}.");
            dialog.AddText($"\n{HunterMissionService.GetRewardPreview(mission)}");
            dialog.AddOption("I will return victorious", 255);
            dialog.Show();
        }

        private static void ShowMissionChoices(Character user, TQDialog dialog, int page)
        {
            HunterMissionState activeMission = HunterMissionService.GetActiveMission(user);
            if (activeMission != null)
            {
                dialog.AddText("You already have an active hunting mission. Finish or abandon it before choosing another target.");
                dialog.AddOption("Back", 0);
                dialog.Show();
                return;
            }

            var candidates = HunterMissionService.GetMissionCandidates(user, 30);
            if (candidates.Count == 0)
            {
                dialog.AddText("I could not find any suitable hunting targets for your level right now.");
                dialog.AddOption("Back", 0);
                dialog.Show();
                return;
            }

            const int pageSize = 8;
            int totalPages = (candidates.Count + pageSize - 1) / pageSize;
            page = page < 0 ? 0 : page >= totalPages ? totalPages - 1 : page;
            int startIndex = page * pageSize;
            int count = System.Math.Min(pageSize, candidates.Count - startIndex);

            dialog.AddText($"Choose the prey you want to hunt. Page {page + 1}/{totalPages}:");
            for (int i = 0; i < count; i++)
            {
                var monster = candidates[startIndex + i];
                dialog.AddOption($"{monster.Name} (Lv {monster.Level})", (byte)(20 + (page * 10) + i));
            }

            if (page > 0)
                dialog.AddOption("Previous page", (byte)(30 + (page - 1)));

            if (page < totalPages - 1)
                dialog.AddOption("Next page", (byte)(30 + (page + 1)));

            dialog.AddOption("Back", 0);
            dialog.Show();
        }

        private static void AcceptSelectedMission(Character user, TQDialog dialog, int page, int pageOffset)
        {
            var candidates = HunterMissionService.GetMissionCandidates(user, 30);
            int candidateIndex = (page * 8) + pageOffset;
            if (candidateIndex < 0 || candidateIndex >= candidates.Count)
            {
                dialog.AddText("That hunting target is no longer available. Please choose again.");
                dialog.AddOption("Back", (byte)(30 + page));
                dialog.Show();
                return;
            }

            HunterMissionState mission = HunterMissionService.CreateMission(user, candidates[candidateIndex].Id);
            if (mission == null)
            {
                dialog.AddText("I could not create that mission right now. Please try again.");
                dialog.AddOption("Back", (byte)(30 + page));
                dialog.Show();
                return;
            }

            dialog.AddText($"Your hunt has begun. Defeat {mission.RequiredKills} {mission.Monster.Name}.");
            dialog.AddText($"\nRecommended prey level: {mission.Monster.Level}.");
            dialog.AddText($"\n{HunterMissionService.GetRewardPreview(mission)}");
            dialog.AddOption("I will return victorious", 255);
            dialog.Show();
        }

        private static void ClaimMission(Character user, TQDialog dialog)
        {
            if (HunterMissionService.ClaimMission(user, out string resultMessage))
            {
                dialog.AddText(resultMessage);
                dialog.AddOption("Excellent", 255);
            }
            else
            {
                dialog.AddText(resultMessage);
                dialog.AddOption("Understood", 255);
            }

            dialog.Show();
        }

        private static void ShowRewardPreview(Character user, TQDialog dialog)
        {
            HunterMissionState mission = HunterMissionService.GetActiveMission(user);
            if (mission == null)
            {
                dialog.AddText("You do not have an active hunt.");
                dialog.AddOption("Okay", 255);
                dialog.Show();
                return;
            }

            dialog.AddText($"Target: {mission.Monster.Name}");
            dialog.AddText($"\nProgress: {mission.CurrentKills}/{mission.RequiredKills}");
            dialog.AddText($"\n{HunterMissionService.GetRewardPreview(mission)}");
            dialog.AddOption("Back", 0);
            dialog.Show();
        }

        private static void AbandonMission(Character user, TQDialog dialog)
        {
            HunterMissionService.AbandonMission(user);
            dialog.AddText("Your current hunting mission has been abandoned. You may accept a new one anytime.");
            dialog.AddOption("Fine", 255);
            dialog.Show();
        }
    }
}
