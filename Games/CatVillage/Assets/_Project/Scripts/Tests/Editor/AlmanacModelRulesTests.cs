using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 도감의 순수 모델과 저장 DTO, 이벤트가 지키는 경계를 소스 글자로 확인한다. 주석에 적은 것도 센다 (주석과 코드를 가르지 않아야 검사가 단순하다).
    /// 경로는 Application.dataPath 에서만 얻는다.
    /// </summary>
    public sealed class AlmanacModelRulesTests
    {
        private const string ScriptsFolder = "_Project/Scripts";
        private const string RuntimeFolderName = "Runtime";
        private const string CoreFolderName = "Core";
        private const string GameplayFolderName = "Gameplay";
        private const string UiFolderName = "UI";

        private const string LedgerFileName = "AlmanacLedger.cs";
        private const string CodecFileName = "AlmanacSaveCodec.cs";
        private const string SaveDataFileName = "AlmanacSaveData.cs";
        private const string GiftSaveDataFileName = "AlmanacGiftSaveData.cs";
        private const string ControllerFileName = "AlmanacController.cs";
        private const string PanelFileName = "AlmanacPanel.cs";
        private const string DayCycleFileName = "DayCycle.cs";
        private const string NoticeFileName = "NoticeHud.cs";
        private const string WorkControllerFileName = "WorkController.cs";
        private const string ResidentControllerFileName = "ResidentController.cs";
        private const string AlmanacWord = "Almanac";
        private const string GiftPublishWord = "new GiftGiven(";
        private const string GiftSubscribeWord = "Subscribe<GiftGiven>";

        // Runtime 전체의 async void: 기존 다섯 그대로다 (도감은 하나도 더하지 않는다).
        private const int AsyncVoidCount = 5;
        private const string AsyncVoidWord = "async void";

        private const string DiscoveredPublishWord = "new AlmanacItemDiscovered(";
        private const string DiscoveredSubscribeWord = "Subscribe<AlmanacItemDiscovered>";
        private const string LiveWord = "_isLive";
        private const string LiveOnWord = "_isLive = true";
        private const string LiveOffWord = "_isLive = false";
        private const string LiveGuardWord = "if (_isLive)";
        private const string SweepCallWord = "Sweep();";
        private const string MaxFrameFractionWord = "MaxFrameFraction";
        private const string BagAddWord = "_inventory.TryAdd(";
        private const string ClaimHandlerSignature = "void OnAlmanacClaimRequested(";

        // 발행의 줄에서 가드까지 거슬러 볼 줄의 수 (가드의 줄과 여는 중괄호의 줄).
        private const int GuardLookBackLines = 2;

        private const string StaticWord = "static";
        private const string PublicWord = "public";
        private const string WrapperIdFieldWord = " _id";
        private const string ReadonlyStructPrefix = "public readonly struct ";
        private const string SourceExtension = ".cs";

        [Test]
        public void Ledger_AndCodec_DoNotUseUnity()
        {
            // 기록의 규칙과 복원 검증을 전부 가진 순수 파일들. EditMode 테스트만으로 닫히려면 엔진을 몰라야 한다.
            string[] fileNames = { LedgerFileName, CodecFileName };
            string[] forbiddenWords = { "UnityEngine", "MonoBehaviour" };

            List<string> offenders = FindWordsIn(GameplayFolderName, fileNames, forbiddenWords);

            Assert.IsEmpty(offenders, "순수 모델과 코덱에 쓰지 않는 글자가 있다 (주석 포함): " + string.Join(", ", offenders));
        }

        [Test]
        public void Ledger_HasNoRemoveOrClear()
        {
            // 도감이 저장한 기록은 줄지 않는다 (팔아도, 먹어도, 주어도). 지우는 길을 만들지 않는다.
            string[] fileNames = { LedgerFileName };
            string[] forbiddenWords = { "Remove(", "Clear(" };

            List<string> offenders = FindWordsIn(GameplayFolderName, fileNames, forbiddenWords);

            Assert.IsEmpty(offenders, LedgerFileName + " 에 쓰지 않는 글자가 있다 (주석 포함): " + string.Join(", ", offenders));
        }

        [Test]
        public void SaveDtos_HaveNoWrapperIdOrPublicField()
        {
            // 필드 이름 _id 는 쓰지 않는다: 섹션의 수를 세는 기존 테스트가 그 글자를 센다.
            // 필드는 전부 [SerializeField] private 이다. public 으로 시작하는 줄은 생성자(괄호), 타입 선언(다음 줄의 중괄호 앞이라 class 가 있다), 프로퍼티(=>)뿐이다.
            string[] fileNames = { SaveDataFileName, GiftSaveDataFileName };
            var offenders = new List<string>();

            foreach (string fileName in fileNames)
            {
                string[] lines = ReadLines(GameplayFolderName, fileName);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i];
                    if (line.Contains(WrapperIdFieldWord))
                    {
                        offenders.Add(fileName + ":" + (i + 1) + " 의" + WrapperIdFieldWord);
                    }

                    if (!line.TrimStart().StartsWith(PublicWord, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    bool isAllowed = line.Contains("(") || line.Contains("{") || line.Contains("=>") || line.Contains("class");
                    if (!isAllowed)
                    {
                        offenders.Add(fileName + ":" + (i + 1) + " 의 public 필드");
                    }
                }
            }

            Assert.IsEmpty(offenders, "저장 DTO 에 쓰지 않는 선언이 있다 (주석 포함): " + string.Join(", ", offenders));
        }

        [Test]
        public void AlmanacFiles_HaveNoStatics()
        {
            // 이 마일스톤의 새 런타임 파일. 정적인 것은 메서드, 클래스, 상수뿐이다 (플레이 사이에 남는 상태가 없다).
            string[] relativePaths =
            {
                "Core/BookshelfRequested.cs",
                "Core/AlmanacTabRequested.cs",
                "Core/AlmanacClaimRequested.cs",
                "Core/AlmanacRewardClaimed.cs",
                "Core/GiftGiven.cs",
                "Core/AlmanacItemDiscovered.cs",
                "Core/AlmanacClaimState.cs",
                "Data/AlmanacCategoryKind.cs",
                "Data/AlmanacCategory.cs",
                "Data/AlmanacResident.cs",
                "Data/AlmanacSettings.cs",
                "Gameplay/AlmanacLedger.cs",
                "Gameplay/AlmanacSaveData.cs",
                "Gameplay/AlmanacGiftSaveData.cs",
                "Gameplay/AlmanacSaveCodec.cs",
                "Gameplay/Bookshelf.cs",
                "UI/AlmanacPanel.cs",
                "Gameplay/AlmanacController.cs",
            };
            string folder = Path.Combine(Application.dataPath, ScriptsFolder, RuntimeFolderName);
            var offenders = new List<string>();

            foreach (string relativePath in relativePaths)
            {
                string path = Path.Combine(folder, relativePath);
                Assert.IsTrue(File.Exists(path), "파일이 없다: " + path);

                string[] lines = File.ReadAllLines(path);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i];
                    if (!line.Contains(StaticWord))
                    {
                        continue;
                    }

                    bool isAllowed = line.Contains("(") || line.Contains("class") || line.Contains("const");
                    if (!isAllowed)
                    {
                        offenders.Add(relativePath + ":" + (i + 1));
                    }
                }
            }

            Assert.IsEmpty(offenders, "정적 필드로 보이는 줄이 있다 (주석 포함): " + string.Join(", ", offenders));
        }

        [Test]
        public void Events_AreReadonlyStructs()
        {
            // 버스의 값은 바뀌지 않는 구조체다 (발행에 할당이 없고, 듣는 쪽이 고칠 수 없다).
            string[] eventNames =
            {
                "BookshelfRequested",
                "AlmanacTabRequested",
                "AlmanacClaimRequested",
                "AlmanacRewardClaimed",
                "GiftGiven",
                "AlmanacItemDiscovered",
            };

            foreach (string eventName in eventNames)
            {
                string fileName = eventName + SourceExtension;
                string source = ReadSource(CoreFolderName, fileName);

                Assert.IsTrue(
                    source.Contains(ReadonlyStructPrefix + eventName), fileName + " 에 없다: " + ReadonlyStructPrefix + eventName);
                Assert.IsFalse(source.Contains("class "), fileName + " 에 클래스가 있다");
            }
        }

        [Test]
        public void Panel_DoesNotKnowGameplay()
        {
            // 창은 받은 값을 그대로 그린다. 게임플레이도, 아이템과 도감의 표도 모른다 (주인이 풀어서 넘긴다).
            string[] fileNames = { PanelFileName };
            string[] forbiddenWords = { "CatVillage.Gameplay", "ItemDefinition", "AlmanacSettings" };

            List<string> offenders = FindWordsIn(UiFolderName, fileNames, forbiddenWords);

            Assert.IsEmpty(offenders, PanelFileName + " 에 쓰지 않는 글자가 있다 (주석 포함): " + string.Join(", ", offenders));
        }

        [Test]
        public void Controller_HasNoPerFrameMessages()
        {
            // 도감은 이벤트와 창을 여는 때에만 일한다. 프레임마다 도는 메시지가 없다.
            string[] forbiddenWords = { "void Update", "void LateUpdate", "void FixedUpdate" };

            List<string> offenders = FindWordsIn(GameplayFolderName, new[] { ControllerFileName }, forbiddenWords);
            offenders.AddRange(FindWordsIn(UiFolderName, new[] { PanelFileName }, forbiddenWords));

            Assert.IsEmpty(offenders, "프레임마다 도는 메시지가 있다 (주석 포함): " + string.Join(", ", offenders));
        }

        [Test]
        public void Controller_WritesBagOnlyInClaim()
        {
            // 도감은 읽기만 한다. 가방에 쓰는 곳은 기념 가구를 받는 한 줄뿐이고, 가방에서 빼거나 재화를 쓰는 길은 없다.
            string source = ReadSource(GameplayFolderName, ControllerFileName);

            Assert.AreEqual(1, CountOf(source, BagAddWord), ControllerFileName + " 의 " + BagAddWord + " (주석 포함)");
            Assert.IsTrue(
                MethodBody(source, ControllerFileName, ClaimHandlerSignature).Contains(BagAddWord),
                "가방에 넣는 줄이 받기의 처리 밖에 있다");
            string[] forbiddenWords = { "TryExchange", "TryRemoveAt", "TryConsumeSelected", "TrySpend" };
            foreach (string word in forbiddenWords)
            {
                Assert.AreEqual(0, CountOf(source, word), ControllerFileName + " 의 " + word + " (주석 포함)");
            }
        }

        [Test]
        public void Runtime_AsyncVoidCount_IsStillFive()
        {
            int count = 0;
            var found = new List<string>();
            foreach (string path in RuntimeSourcePaths())
            {
                int inFile = CountOf(File.ReadAllText(path), AsyncVoidWord);
                if (inFile > 0)
                {
                    count += inFile;
                    found.Add(Path.GetFileName(path));
                }
            }

            Assert.AreEqual(AsyncVoidCount, count, "Runtime 의 " + AsyncVoidWord + " (주석 포함): " + string.Join(", ", found));
        }

        [Test]
        public void DayCycle_KnowsAlmanacOnlyThroughShowAsync()
        {
            // 하루의 주인은 도감의 창을 띄우는 것만 안다. 기록도 진행도 묻지 않는다.
            string source = ReadSource(GameplayFolderName, DayCycleFileName);

            Assert.AreEqual(1, CountOf(source, "_almanac."), DayCycleFileName + " 의 _almanac. (주석 포함)");
            Assert.AreEqual(1, CountOf(source, "_almanac.ShowAsync("), DayCycleFileName + " 의 _almanac.ShowAsync(");
        }

        [Test]
        public void ItemDiscovered_HasOnePublisherAndThreeSubscribers()
        {
            // 발견은 도감의 주인이 처음 기록할 때 한 곳에서만 낸다. 듣는 곳은 셋이다: 새 항목의 안내, 반짝 소리 (M10e S4), 그리고
            // 공방의 첫 가공품을 처음 손에 든 때를 아는 일꾼의 주인 (M11b S18: 그때 맡기는 곳을 한 번 일러 준다. "처음"이 저장에 남는 곳이 도감뿐이다).
            var publishers = new List<string>();
            var subscribers = new List<string>();
            int publishCount = 0;
            foreach (string path in RuntimeSourcePaths())
            {
                string text = File.ReadAllText(path);
                int inFile = CountOf(text, DiscoveredPublishWord);
                if (inFile > 0)
                {
                    publishCount += inFile;
                    publishers.Add(Path.GetFileName(path));
                }

                if (text.Contains(DiscoveredSubscribeWord))
                {
                    subscribers.Add(Path.GetFileName(path));
                }
            }

            Assert.AreEqual(1, publishCount, "발견을 내는 곳의 수: " + string.Join(", ", publishers));
            CollectionAssert.AreEqual(new[] { ControllerFileName }, publishers, "발견을 내는 파일");
            CollectionAssert.AreEquivalent(new[] { NoticeFileName, WorkControllerFileName, "EventSounds.cs" }, subscribers, "발견을 듣는 파일");

            // 훑기와 복원은 조용히 기록한다.
            string controller = ReadSource(GameplayFolderName, ControllerFileName);
            Assert.IsFalse(
                MethodBody(controller, ControllerFileName, "void Sweep()").Contains(DiscoveredPublishWord), "훑기가 발견을 낸다");
            Assert.IsFalse(
                MethodBody(controller, ControllerFileName, "void RestoreState(").Contains(DiscoveredPublishWord), "복원이 발견을 낸다");

            // 안내는 온 자리에서 띄우지 않는다 (떠 있는 안내를 덮지 않고 기다리게 둔다).
            string notice = ReadSource(UiFolderName, NoticeFileName);
            string handler = MethodBody(notice, NoticeFileName, "void OnAlmanacItemDiscovered(");
            Assert.IsFalse(handler.Contains("Show("), "발견의 핸들러가 그 자리에서 안내를 띄운다");
        }

        [Test]
        public void LiveFlag_IsSetOnceAfterSweepAndGuardsPublish()
        {
            string source = ReadSource(GameplayFolderName, ControllerFileName);

            Assert.AreEqual(1, CountOf(source, LiveOnWord), ControllerFileName + " 의 " + LiveOnWord);
            Assert.AreEqual(0, CountOf(source, LiveOffWord), ControllerFileName + " 의 " + LiveOffWord);

            // 켤 때의 훑기가 끝난 뒤에야 알린다. 두 Start 의 순서에 기대지 않는다.
            string start = MethodBody(source, ControllerFileName, "void Start()");
            int sweepIndex = start.IndexOf(SweepCallWord, StringComparison.Ordinal);
            int liveIndex = start.IndexOf(LiveOnWord, StringComparison.Ordinal);
            Assert.GreaterOrEqual(sweepIndex, 0, "Start 가 훑지 않는다");
            Assert.GreaterOrEqual(liveIndex, 0, "Start 가 " + LiveWord + " 를 켜지 않는다");
            Assert.Less(sweepIndex, liveIndex, "훑기보다 먼저 " + LiveWord + " 를 켠다");

            // 발행은 가드 안에 있다: 그 줄이나, 바로 위의 가드 줄(과 여는 중괄호)에 "if (_isLive)" 가 글자 그대로 있다 (뒤집힌 가드는 통과하지 못한다).
            string[] lines = ReadLines(GameplayFolderName, ControllerFileName);
            int publishLine = -1;
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Contains(DiscoveredPublishWord))
                {
                    publishLine = i;
                }
            }

            Assert.GreaterOrEqual(publishLine, 0, "발견을 내는 줄이 없다");
            bool isGuarded = false;
            for (int i = Math.Max(0, publishLine - GuardLookBackLines); i <= publishLine; i++)
            {
                isGuarded |= lines[i].Contains(LiveGuardWord);
            }

            Assert.IsTrue(isGuarded, "발견을 내는 줄이 " + LiveGuardWord + " 안에 있지 않다: " + (publishLine + 1));
        }

        [Test]
        public void NoticeUpdate_CapsFrameSeconds()
        {
            // 긴 프레임 하나가 안내를 그려지기도 전에 지나가게 하지 않는다. Update 만 자르고 Advance 의 뜻은 그대로다.
            string source = ReadSource(UiFolderName, NoticeFileName);
            string update = MethodBody(source, NoticeFileName, "void Update()");

            Assert.IsTrue(update.Contains("Mathf.Min(Time.unscaledDeltaTime"), "Update 가 프레임의 시간을 자르지 않는다");
            Assert.IsFalse(source.Contains("Advance(Time.unscaledDeltaTime)"), "자르지 않은 프레임의 시간을 그대로 흘린다");

            string declaration = null;
            foreach (string line in ReadLines(UiFolderName, NoticeFileName))
            {
                if (line.Contains(MaxFrameFractionWord + " ="))
                {
                    declaration = line;
                }
            }

            Assert.IsNotNull(declaration, MaxFrameFractionWord + " 의 선언이 없다");
            Assert.IsTrue(declaration.Contains("const float"), MaxFrameFractionWord + " 가 상수가 아니다: " + declaration);

            int valueStart = declaration.IndexOf('=') + 1;
            int valueEnd = declaration.IndexOf("f;", valueStart, StringComparison.Ordinal);
            Assert.Greater(valueEnd, valueStart, MaxFrameFractionWord + " 의 값을 읽지 못했다: " + declaration);
            float value = float.Parse(
                declaration.Substring(valueStart, valueEnd - valueStart).Trim(), NumberStyles.Float, CultureInfo.InvariantCulture);
            Assert.Greater(value, 0f, MaxFrameFractionWord);
            Assert.Less(value, 1f, MaxFrameFractionWord);
        }

        [Test]
        public void ResidentController_DoesNotNameAlmanac()
        {
            // 주민의 주인은 선물이 건네졌다는 것만 한 곳에서 알린다. 누가 듣는지 모른다.
            string source = ReadSource(GameplayFolderName, ResidentControllerFileName);

            Assert.AreEqual(0, CountOf(source, AlmanacWord), ResidentControllerFileName + " 의 " + AlmanacWord + " (주석 포함)");
            Assert.AreEqual(1, CountOf(source, GiftPublishWord), ResidentControllerFileName + " 의 " + GiftPublishWord);
        }

        [Test]
        public void OnlyAlmanac_SubscribesGiftGiven()
        {
            var subscribers = new List<string>();
            foreach (string path in RuntimeSourcePaths())
            {
                if (File.ReadAllText(path).Contains(GiftSubscribeWord))
                {
                    subscribers.Add(Path.GetFileName(path));
                }
            }

            CollectionAssert.AreEqual(new[] { ControllerFileName }, subscribers, "선물이 건네졌음을 듣는 파일");
        }

        // Runtime 아래 그 폴더의 파일을 읽는다. 파일이 없으면 실패한다.
        private static string ReadSource(string folderName, string fileName)
        {
            string path = Path.Combine(Application.dataPath, ScriptsFolder, RuntimeFolderName, folderName, fileName);
            Assert.IsTrue(File.Exists(path), "파일이 없다: " + path);
            return File.ReadAllText(path);
        }

        private static string[] ReadLines(string folderName, string fileName)
        {
            string path = Path.Combine(Application.dataPath, ScriptsFolder, RuntimeFolderName, folderName, fileName);
            Assert.IsTrue(File.Exists(path), "파일이 없다: " + path);
            return File.ReadAllLines(path);
        }

        // Runtime 아래 그 폴더의 그 파일들에서 금지한 글자를 찾아 "파일 의 글자" 로 돌려준다. 파일이 없으면 실패한다.
        private static List<string> FindWordsIn(string folderName, string[] fileNames, string[] forbiddenWords)
        {
            var offenders = new List<string>();
            foreach (string fileName in fileNames)
            {
                string source = ReadSource(folderName, fileName);
                foreach (string word in forbiddenWords)
                {
                    if (source.Contains(word))
                    {
                        offenders.Add(fileName + " 의 " + word);
                    }
                }
            }

            return offenders;
        }

        // Runtime 아래의 모든 소스 파일.
        private static string[] RuntimeSourcePaths()
        {
            string folder = Path.Combine(Application.dataPath, ScriptsFolder, RuntimeFolderName);
            string[] paths = Directory.GetFiles(folder, "*" + SourceExtension, SearchOption.AllDirectories);
            Assert.IsNotEmpty(paths, "소스 파일이 없다: " + folder);
            return paths;
        }

        private static int CountOf(string text, string word)
        {
            int count = 0;
            int index = text.IndexOf(word, StringComparison.Ordinal);
            while (index >= 0)
            {
                count++;
                index = text.IndexOf(word, index + word.Length, StringComparison.Ordinal);
            }

            return count;
        }

        // 그 선언(signature)의 메서드의 본문: 선언 뒤 첫 여는 중괄호부터 짝이 맞는 닫는 중괄호까지. 선언이 없거나 둘 이상이면 실패한다.
        private static string MethodBody(string source, string fileName, string signature)
        {
            Assert.AreEqual(1, CountOf(source, signature), fileName + " 의 선언의 수: " + signature);
            int open = source.IndexOf('{', source.IndexOf(signature, StringComparison.Ordinal));
            Assert.GreaterOrEqual(open, 0, fileName + " 의 본문이 없다: " + signature);

            int depth = 0;
            for (int i = open; i < source.Length; i++)
            {
                if (source[i] == '{')
                {
                    depth++;
                }
                else if (source[i] == '}')
                {
                    depth--;
                    if (depth == 0)
                    {
                        return source.Substring(open, i - open + 1);
                    }
                }
            }

            Assert.Fail(fileName + " 의 본문이 닫히지 않았다: " + signature);
            return string.Empty;
        }
    }
}
