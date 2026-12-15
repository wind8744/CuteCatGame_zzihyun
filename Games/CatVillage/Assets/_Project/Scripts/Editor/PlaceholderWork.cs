using System;
using System.Collections.Generic;
using UnityEngine;
using CatGames.CatVillage.Data;
using static CatGames.CatVillage.Editor.EditorAssetUtil;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor
{
    /// <summary>일꾼의 임시 에셋: 수치 SO 하나. 표의 상수가 에셋 값의 원본이다. 반복 실행해도 같은 결과다.</summary>
    internal static class PlaceholderWork
    {
        internal const string SettingsAssetPath = PlaceholderWorldBuilder.DataFolder + "/SO_WorkSettings_Main.asset";

        /// <summary>일꾼 창이 가진 줄과 한 줄의 버튼 수. 씬 빌더가 이만큼 만든다.</summary>
        internal const int PanelRowCount = 3;
        internal const int PanelColumnCount = 3;

        // 표의 일의 수 (설계의 전부).
        private const int AllJobCount = 3;

        // 에셋에 넣는 일의 수: 표의 앞에서부터.
        private const int ActiveJobCount = 3;

        // 일을 맡길 수 있는 호감도의 가장 낮은 단계.
        private const int MinFriendshipLevel = 2;

        // 받는 상자의 상한 (M11 R2: 60 → 80). 끝 단계의 축사 (여덟 마리) 에서 자고 끈 뒤 사흘을 비워도 넘치지 않는다 (4 × 18 = 72, ValidateCrate).
        // 공방 일꾼이 붙는 M11b S14 의 수치 단계에서 공방의 하루치와 함께 다시 맞춘다.
        private const int CrateCapacity = 80;

        // 채집 일꾼의 하루치: 물고기의 수, 첫 물고기의 분과 그 뒤의 간격 (주사위의 입력), 채집 자리의 수 (자리 0 부터).
        private const int FishPerDay = 6;
        private const int FirstFishMinute = 420;
        private const int FishMinuteStep = 120;
        private const int ForageSpotCount = 4;

        // 일당의 상한과 창에 적는 이름의 길이 (창의 글자 상자가 이만큼을 담는다).
        private const int MaxWage = 999;
        private const int MaxLabelLength = 7;
        private const int MinutesPerDay = 1440;

        private const int WaterWage = 30;
        private const int RanchWage = 60;
        private const int GatherWage = 40;

        // 인쇄 가능한 ASCII 의 양 끝.
        private const char FirstPrintable = ' ';
        private const char LastPrintable = '~';

        /// <summary>일의 표 셋 (설계의 전부): 종류, 일당, 창에 적는 이름. 이 순서가 창의 줄이고 하루치의 순서다.</summary>
        internal static JobSpec[] CreateAllJobs()
        {
            return new[]
            {
                new JobSpec { Job = WorkJob.Water, Wage = WaterWage, Label = "Water" },
                new JobSpec { Job = WorkJob.Ranch, Wage = RanchWage, Label = "Animals" },
                new JobSpec { Job = WorkJob.Gather, Wage = GatherWage, Label = "Gather" },
            };
        }

        /// <summary>에셋에 들어가는 일 (표의 앞 ActiveJobCount 개).</summary>
        internal static JobSpec[] CreateJobs()
        {
            JobSpec[] all = CreateAllJobs();
            var jobs = new JobSpec[Math.Min(ActiveJobCount, all.Length)];
            Array.Copy(all, jobs, jobs.Length);
            return jobs;
        }

        /// <summary>일꾼이 될 주민의 id. 주민의 표의 순서 그대로다 (Mochi, Nabi, Kkami).</summary>
        internal static string[] CreateWorkerIds()
        {
            PlaceholderResidents.ResidentSpec[] residents = PlaceholderResidents.CreateSpecs();
            var ids = new string[residents.Length];
            for (int i = 0; i < residents.Length; i++)
            {
                ids[i] = residents[i].Id;
            }

            return ids;
        }

        /// <summary>채집 일꾼이 번갈아 낚시하는 연못의 지역.</summary>
        internal static string[] CreateFishRegionIds()
        {
            return new[] { PlaceholderRegions.VillageId, PlaceholderRegions.FarmId };
        }

        /// <summary>표가 틀리면 에셋을 건드리기 전에 멈춘다 (InvalidOperationException).</summary>
        internal static void Validate(PlaceholderRegions.RegionSpec[] specs)
        {
            ValidateJobs(CreateAllJobs());
            ValidateWorkers(CreateWorkerIds());
            ValidateFriendship();
            ValidateFishing(specs, CreateFishRegionIds());
            ValidateForage(CreateFishRegionIds());
            ValidateCrate();
            ValidateArt();
        }

        internal static void BuildDataAssets()
        {
            string[] workerIds = CreateWorkerIds();
            var workers = new List<Object>();
            for (int i = 0; i < workerIds.Length; i++)
            {
                workers.Add(LoadRequiredAsset<ResidentDefinition>(PlaceholderResidents.GetResidentAssetPath(workerIds[i])));
            }

            JobSpec[] jobs = CreateJobs();
            var kinds = new int[jobs.Length];
            var wages = new int[jobs.Length];
            for (int i = 0; i < jobs.Length; i++)
            {
                kinds[i] = (int)jobs[i].Job;
                wages[i] = jobs[i].Wage;
            }

            WorkSettings settings = LoadOrCreateAsset<WorkSettings>(SettingsAssetPath);
            SetInt(settings, "_minFriendshipLevel", MinFriendshipLevel);
            SetObjectArray(settings, "_workers", workers);
            SetIntArray(settings, "_jobs", kinds);
            SetIntArray(settings, "_wages", wages);
            SetInt(settings, "_crateCapacity", CrateCapacity);
            SetObject(settings, "_wild", LoadRequiredAsset<WildSettings>(PlaceholderWilds.SettingsAssetPath));
            SetStringArray(settings, "_fishRegionIds", CreateFishRegionIds());
            SetInt(settings, "_fishPerDay", FishPerDay);
            SetInt(settings, "_firstFishMinute", FirstFishMinute);
            SetInt(settings, "_fishMinuteStep", FishMinuteStep);
            SetInt(settings, "_forageSpotCount", ForageSpotCount);
        }

        // ------------------------------------------------------------------ 검증

        // 규칙 1: 표의 일은 셋이고 종류가 서로 다르다. 에셋에 넣는 수, 일당, 창에 적는 이름.
        private static void ValidateJobs(JobSpec[] jobs)
        {
            if (jobs.Length != AllJobCount)
            {
                throw Invalid("표의 일의 수가 다르다: " + jobs.Length + " != " + AllJobCount);
            }

            if (ActiveJobCount < 1 || ActiveJobCount > PanelRowCount)
            {
                throw Invalid("에셋에 넣는 일의 수가 창의 줄 수를 벗어난다: " + ActiveJobCount + " (1 ~ " + PanelRowCount + ")");
            }

            var kinds = new HashSet<WorkJob>();
            for (int i = 0; i < jobs.Length; i++)
            {
                JobSpec job = jobs[i];
                if (!kinds.Add(job.Job))
                {
                    throw Invalid("일의 종류가 겹친다: " + job.Job);
                }

                if (job.Wage < 1 || job.Wage > MaxWage)
                {
                    throw Invalid("일당이 범위 밖이다: " + job.Job + " = " + job.Wage + " (1 ~ " + MaxWage + ")");
                }

                if (string.IsNullOrEmpty(job.Label))
                {
                    throw Invalid("일의 이름이 없다: " + job.Job);
                }

                if (job.Label.Length > MaxLabelLength)
                {
                    throw Invalid("일의 이름이 너무 길다: " + job.Label + " > " + MaxLabelLength + " 글자");
                }

                if (!IsPrintableAscii(job.Label))
                {
                    throw Invalid("일의 이름에 인쇄 가능한 ASCII 가 아닌 글자가 있다: " + job.Job);
                }
            }
        }

        // 규칙 2: 주민은 창의 버튼 열보다 많지 않고 서로 다르다 (주민의 표에서 나오므로 전부 있는 주민이다).
        private static void ValidateWorkers(string[] workerIds)
        {
            if (workerIds.Length > PanelColumnCount)
            {
                throw Invalid("주민이 창의 버튼 열보다 많다: " + workerIds.Length + " > " + PanelColumnCount);
            }

            var ids = new HashSet<string>();
            for (int i = 0; i < workerIds.Length; i++)
            {
                if (!ids.Add(workerIds[i]))
                {
                    throw Invalid("주민의 id 가 겹친다: " + workerIds[i]);
                }
            }
        }

        // 규칙 3: 문턱은 닿을 수 있는 단계다.
        private static void ValidateFriendship()
        {
            if (MinFriendshipLevel < 1 || MinFriendshipLevel > PlaceholderResidents.MaxFriendshipLevel)
            {
                throw Invalid(
                    "호감도의 문턱이 범위 밖이다: " + MinFriendshipLevel + " (1 ~ " + PlaceholderResidents.MaxFriendshipLevel + ")");
            }
        }

        // 규칙 4: 연못의 지역은 전부 있고 물 칸이 있다. 주사위의 자리(분)가 하루 안이고 서로 다르다.
        private static void ValidateFishing(PlaceholderRegions.RegionSpec[] specs, string[] regionIds)
        {
            for (int i = 0; i < regionIds.Length; i++)
            {
                PlaceholderRegions.RegionSpec region = FindRegion(specs, regionIds[i]);
                if (region == null)
                {
                    throw Invalid("연못의 지역이 없다: " + regionIds[i]);
                }

                if (PlaceholderRegions.FindWaterCells(region).Count < 1)
                {
                    throw Invalid("연못의 지역에 물 칸이 없다: " + regionIds[i]);
                }
            }

            if (FishPerDay < 0)
            {
                throw Invalid("물고기의 수가 음수다: " + FishPerDay);
            }

            if (FishMinuteStep < 1)
            {
                throw Invalid("물고기의 분 간격이 1 보다 작다: " + FishMinuteStep);
            }

            int lastMinute = FirstFishMinute + (FishPerDay - 1) * FishMinuteStep;
            if (lastMinute >= MinutesPerDay)
            {
                throw Invalid("마지막 물고기의 분이 하루를 넘는다: " + lastMinute + " >= " + MinutesPerDay);
            }
        }

        // 규칙 5: 채집 일꾼이 도는 자리는 표의 앞쪽이고 전부 첫 연못의 지역(마을)의 것이다.
        private static void ValidateForage(string[] regionIds)
        {
            PlaceholderWilds.SpotSpec[] spots = PlaceholderWilds.CreateSpots();
            if (ForageSpotCount < 0 || ForageSpotCount > spots.Length)
            {
                throw Invalid("채집 자리의 수가 범위 밖이다: " + ForageSpotCount + " (0 ~ " + spots.Length + ")");
            }

            if (ForageSpotCount > 0 && regionIds.Length < 1)
            {
                throw Invalid("채집 자리의 지역을 정할 연못이 없다");
            }

            for (int i = 0; i < ForageSpotCount; i++)
            {
                if (spots[i].RegionId != regionIds[0])
                {
                    throw Invalid("채집 자리가 " + regionIds[0] + " 의 것이 아니다: 자리 " + i + " → " + spots[i].RegionId);
                }
            }
        }

        // 규칙 6: 자고 끈 뒤 상한까지 비워도 빈 상자가 넘치지 않는다 (아침이 비운 날 + 1 번이다).
        private static void ValidateCrate()
        {
            int mornings = PlaceholderWorldBuilder.MaxAwayDays + 1;

            // 동물은 끝 단계의 축사의 수 (여덟 마리) 로 센다 (M11 R2 에서 되돌렸다. S4 는 상자를 60 으로 둔 채 넓히지 않은 축사로 세었다): 4 × 18 = 72.
            // 공방 일꾼이 붙으면 (M11b S14) 그 하루치를 여기에 더하고 상자를 다시 맞춘다.
            int perMorning = FishPerDay + ForageSpotCount + PlaceholderRanch.CountSpotsAt(PlaceholderRanch.FindMaxLevel());
            if (CrateCapacity < mornings * perMorning)
            {
                throw Invalid(
                    "받는 상자가 비운 날들의 하루치보다 작다: " + CrateCapacity + " < " + mornings + " × " + perMorning);
            }
        }

        // 규칙 7: 게시판은 그것이 놓이는 벽, 같은 방의 화덕과 침대와 바닥, 그리고 같은 모양의 다른 대상(의뢰 게시판, 좌판, 출하 상자)과 달라야 한다.
        // 그림을 메모리에만 그려 본다.
        private static void ValidateArt()
        {
            Color32[] board = PlaceholderArt.PaintWorkBoard();
            RequireBoardDiffers(board, PlaceholderArt.PaintInnerWall(), "InnerWall");
            RequireBoardDiffers(board, PlaceholderArt.PaintStove(), "Stove");
            RequireBoardDiffers(board, PlaceholderArt.PaintBed(), "Bed");
            RequireBoardDiffers(board, PlaceholderArt.PaintFloor(), "Floor");
            RequireBoardDiffers(board, PlaceholderArt.PaintQuestBoard(), "QuestBoard");
            RequireBoardDiffers(board, PlaceholderArt.PaintShopStall(), "ShopStall");
            RequireBoardDiffers(board, PlaceholderArt.PaintShippingBin(), "ShippingBin");
        }

        private static void RequireBoardDiffers(Color32[] board, Color32[] other, string otherName)
        {
            if (PlaceholderFarming.AreSamePixels(board, other))
            {
                throw Invalid("일꾼 게시판의 타일이 다른 타일과 같다: " + otherName);
            }
        }

        private static bool IsPrintableAscii(string text)
        {
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] < FirstPrintable || text[i] > LastPrintable)
                {
                    return false;
                }
            }

            return true;
        }

        private static PlaceholderRegions.RegionSpec FindRegion(PlaceholderRegions.RegionSpec[] specs, string regionId)
        {
            for (int i = 0; i < specs.Length; i++)
            {
                if (specs[i].Id == regionId)
                {
                    return specs[i];
                }
            }

            return null;
        }

        private static InvalidOperationException Invalid(string problem)
        {
            return new InvalidOperationException("[PlaceholderWork] " + problem);
        }

        /// <summary>일의 표의 한 줄.</summary>
        internal sealed class JobSpec
        {
            public WorkJob Job { get; set; }

            public int Wage { get; set; }

            public string Label { get; set; }
        }
    }
}
