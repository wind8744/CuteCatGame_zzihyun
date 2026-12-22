using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 축제의 순수 모델, 저장 DTO, 이벤트, 주인이 지키는 경계를 소스 글자로 확인한다. 주석에 적은 것도 센다 (주석과 코드를 가르지 않아야 검사가 단순하다).
    /// 가드는 쓰인 꼴 그대로를 찾는다 (뒤집힌 조건은 통과하지 못한다). 경로는 Application.dataPath 에서만 얻는다.
    /// </summary>
    public sealed class FestivalModelRulesTests
    {
        private const string ScriptsFolder = "_Project/Scripts";
        private const string RuntimeFolderName = "Runtime";
        private const string CoreFolderName = "Core";
        private const string GameplayFolderName = "Gameplay";
        private const string UiFolderName = "UI";

        private const string CalendarFileName = "FestivalCalendar.cs";
        private const string JudgeFileName = "FestivalJudge.cs";
        private const string LedgerFileName = "FestivalLedger.cs";
        private const string CodecFileName = "FestivalSaveCodec.cs";
        private const string SaveDataFileName = "FestivalSaveData.cs";
        private const string ControllerFileName = "FestivalController.cs";
        private const string PanelFileName = "FestivalPanel.cs";
        private const string HudFileName = "FestivalHud.cs";
        private const string DayCycleFileName = "DayCycle.cs";
        private const string NoticeFileName = "NoticeHud.cs";
        private const string FestivalWord = "Festival";

        // Runtime 전체의 async void: 기존 다섯 그대로다 (축제는 하나도 더하지 않는다).
        private const int AsyncVoidCount = 5;
        private const string AsyncVoidWord = "async void";

        private const string StaticWord = "static";
        private const string PublicWord = "public";
        private const string ReadonlyStructPrefix = "public readonly struct ";
        private const string SourceExtension = ".cs";

        // 주인의 핸들러와 그 안의 줄.
        private const string ClockHandlerSignature = "void OnClockChanged(";
        private const string PickHandlerSignature = "void OnFestivalPickRequested(";
        private const string EnterHandlerSignature = "void OnFestivalEnterRequested(";
        private const string BuyHandlerSignature = "void OnFestivalBuyRequested(";
        private const string DropSelectionSignature = "void DropEmptySelection()";
        private const string RestoreSignature = "void RestoreState(";
        private const string BagRemoveWord = ".TryRemoveAt(";
        private const string BagAddWord = ".TryAdd(";
        private const string BagToggleWord = ".ToggleSelection(";
        private const string DropSelectionCallWord = "DropEmptySelection();";
        private const string LedgerEnterWord = "_ledger.Enter(";
        private const string LedgerSpendWord = "_ledger.TrySpend(";
        private const string LedgerRestoreWord = "_ledger.Restore(";
        private const string CodecRestoreWord = "FestivalSaveCodec.Restore(";

        // 요청의 가드. 쓰인 꼴 그대로다.
        private const string WindowGuardWord = "if (!_panel.IsOpen)";
        private const string PhaseGuardWord = "if (_phase != FestivalPhase.Open)";
        private const string EnteredGuardWord = "if (_ledger.HasEntered(_day))";
        private const string TicketGuardWord = "if (_ledger.Tickets < cost)";
        private const string RoomGuardWord = "if (!_inventory.CanAdd(item, 1))";
        private const int RequestHandlerCount = 3;

        // 전날 안내.
        private const string EveKindWord = "FestivalNoticeKind.Eve";
        private const string AnnounceCallWord = "AnnounceEve();";
        private const string MovedGuardWord = "if (moved)";
        private const string QueueEveSignature = "void QueueEve(";
        private const string WaitingEveClearWord = "_waiting &= ~Waiting.FestivalEve";
        private const string ShowCallWord = "Show(";

        // 발행의 줄에서 가드까지 거슬러 볼 줄의 수 (가드의 줄과 여는 중괄호의 줄).
        private const int GuardLookBackLines = 2;

        [Test]
        public void PureFiles_InSource_DoNotUseUnity()
        {
            // 날·품평·장부·복원 검증을 가진 순수 파일들. EditMode 테스트만으로 닫히려면 엔진을 몰라야 한다.
            // 저장 DTO 는 SerializeField 때문에 뺀다.
            string[] forbiddenWords = { "UnityEngine", "MonoBehaviour" };

            List<string> offenders = FindWordsIn(CoreFolderName, new[] { CalendarFileName, JudgeFileName }, forbiddenWords);
            offenders.AddRange(FindWordsIn(GameplayFolderName, new[] { LedgerFileName, CodecFileName }, forbiddenWords));

            Assert.IsEmpty(offenders, "순수 파일에 쓰지 않는 글자가 있다 (주석 포함): " + string.Join(", ", offenders));
        }

        [Test]
        public void Ledger_InSource_HasNoRemoveOrClear()
        {
            // 표와 출품의 기록을 지우는 길을 만들지 않는다.
            string[] forbiddenWords = { "Clear(", "Reset(", "Remove(" };

            List<string> offenders = FindWordsIn(GameplayFolderName, new[] { LedgerFileName }, forbiddenWords);

            Assert.IsEmpty(offenders, LedgerFileName + " 에 쓰지 않는 글자가 있다 (주석 포함): " + string.Join(", ", offenders));
        }

        [Test]
        public void SaveDto_InSource_HasNoPublicFieldOrId()
        {
            // 필드는 전부 [SerializeField] private 이다. public 으로 시작하는 줄은 생성자(괄호), 타입 선언(class), 프로퍼티(=>)뿐이다.
            // 출품한 물건의 id 는 저장하지 않는다 (점수만 저장한다): Id 로 끝나는 필드가 없다.
            string[] lines = ReadLines(GameplayFolderName, SaveDataFileName);
            var offenders = new List<string>();
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                if (line.Contains("Id;") || line.Contains("Id ="))
                {
                    offenders.Add(SaveDataFileName + ":" + (i + 1) + " 의 Id 로 끝나는 이름");
                }

                if (!line.TrimStart().StartsWith(PublicWord, StringComparison.Ordinal))
                {
                    continue;
                }

                bool isAllowed = line.Contains("(") || line.Contains("{") || line.Contains("=>") || line.Contains("class");
                if (!isAllowed)
                {
                    offenders.Add(SaveDataFileName + ":" + (i + 1) + " 의 public 필드");
                }
            }

            Assert.IsEmpty(offenders, "저장 DTO 에 쓰지 않는 선언이 있다 (주석 포함): " + string.Join(", ", offenders));
        }

        [Test]
        public void FestivalFiles_InSource_HaveNoStaticState()
        {
            // 이 마일스톤의 새 런타임 파일 열아홉. 정적인 것은 메서드, 클래스, 상수뿐이다 (플레이 사이에 남는 상태가 없다).
            string[] relativePaths =
            {
                "Core/FestivalPhase.cs",
                "Core/FestivalCalendar.cs",
                "Core/FestivalJudge.cs",
                "Core/FestivalNoticeKind.cs",
                "Core/FestivalBoothRequested.cs",
                "Core/FestivalPickRequested.cs",
                "Core/FestivalEnterRequested.cs",
                "Core/FestivalBuyRequested.cs",
                "Core/FestivalNotice.cs",
                "Core/FestivalPhaseChanged.cs",
                "Data/FestivalDefinition.cs",
                "Data/FestivalSettings.cs",
                "Gameplay/FestivalBooth.cs",
                "Gameplay/FestivalLedger.cs",
                "Gameplay/FestivalSaveData.cs",
                "Gameplay/FestivalSaveCodec.cs",
                "Gameplay/FestivalController.cs",
                "UI/FestivalPanel.cs",
                "UI/FestivalHud.cs",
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

                    // 메서드인지는 '=' 의 앞부분으로만 본다. 이니셜라이저의 괄호(new List<int>())와 => 의 식은 메서드가 아니다.
                    string head = line.Split('=')[0];
                    bool isAllowed = head.Contains("(") || line.Contains("class") || line.Contains("const");
                    if (!isAllowed)
                    {
                        offenders.Add(relativePath + ":" + (i + 1));
                    }
                }
            }

            Assert.IsEmpty(offenders, "정적 필드로 보이는 줄이 있다 (주석 포함): " + string.Join(", ", offenders));
        }

        [Test]
        public void Events_InSource_AreReadonlyStructs()
        {
            // 버스의 값은 바뀌지 않는 구조체다 (발행에 할당이 없고, 듣는 쪽이 고칠 수 없다).
            string[] eventNames =
            {
                "FestivalBoothRequested",
                "FestivalPickRequested",
                "FestivalEnterRequested",
                "FestivalBuyRequested",
                "FestivalNotice",
                "FestivalPhaseChanged",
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
        public void PanelAndHud_InSource_DoNotKnowGameplay()
        {
            // 창과 깃발은 받은 값을 그대로 그린다. 안내는 종류·계절·값과 설정의 이름만 안다.
            List<string> offenders = FindWordsIn(UiFolderName, new[] { PanelFileName, HudFileName }, new[] { "Gameplay" });
            offenders.AddRange(
                FindWordsIn(UiFolderName, new[] { NoticeFileName }, new[] { "FestivalController", "FestivalLedger" }));

            Assert.IsEmpty(offenders, "UI 에 쓰지 않는 글자가 있다 (주석 포함): " + string.Join(", ", offenders));
        }

        [Test]
        public void Controller_InSource_HasNoPerFrameMessages()
        {
            // 축제의 주인은 이벤트와 창을 여는 때에만 일한다. 프레임마다 도는 메시지도 Start 도 없다.
            string[] forbiddenWords = { "void Update(", "void LateUpdate(", "void FixedUpdate(", "void Start(" };

            List<string> offenders = FindWordsIn(GameplayFolderName, new[] { ControllerFileName }, forbiddenWords);

            Assert.IsEmpty(offenders, "쓰지 않는 Unity 메시지가 있다 (주석 포함): " + string.Join(", ", offenders));
        }

        [Test]
        public void Controller_InSource_WritesBagOnlyInEnterAndBuy()
        {
            string source = ReadSource(GameplayFolderName, ControllerFileName);

            // 가방에 쓰는 곳: 출품이 하나 빼고, 구매가 하나 넣고, 그 직전에 빈 칸의 선택을 한 번 푼다.
            AssertCount(source, 1, BagRemoveWord);
            AssertCount(source, 1, BagAddWord);
            AssertCount(source, 1, BagToggleWord);
            AssertCount(source, 1, DropSelectionCallWord);
            AssertCount(source, 0, "TryExchange");
            AssertCount(source, 0, "TryConsumeSelected");

            // 장부를 바꾸는 곳: 출품, 구매, 그리고 코덱을 거치는 복원.
            AssertCount(source, 1, LedgerEnterWord);
            AssertCount(source, 1, LedgerSpendWord);
            AssertCount(source, 0, LedgerRestoreWord);
            AssertCount(source, 1, CodecRestoreWord);

            string enter = MethodBody(source, ControllerFileName, EnterHandlerSignature);
            string buy = MethodBody(source, ControllerFileName, BuyHandlerSignature);
            string pick = MethodBody(source, ControllerFileName, PickHandlerSignature);
            Assert.IsTrue(enter.Contains(BagRemoveWord), "가방에서 빼는 줄이 출품의 처리 밖에 있다");
            Assert.IsTrue(enter.Contains(LedgerEnterWord), "출품을 적는 줄이 출품의 처리 밖에 있다");
            Assert.IsTrue(buy.Contains(BagAddWord), "가방에 넣는 줄이 구매의 처리 밖에 있다");
            Assert.IsTrue(buy.Contains(LedgerSpendWord), "표를 빼는 줄이 구매의 처리 밖에 있다");
            Assert.IsTrue(buy.Contains(DropSelectionCallWord), "빈 칸의 선택을 푸는 호출이 구매의 처리 밖에 있다");
            Assert.IsTrue(
                MethodBody(source, ControllerFileName, DropSelectionSignature).Contains(BagToggleWord),
                "선택을 바꾸는 줄이 빈 칸의 선택을 푸는 메서드 밖에 있다");
            Assert.IsTrue(
                MethodBody(source, ControllerFileName, RestoreSignature).Contains(CodecRestoreWord), "복원이 코덱을 거치지 않는다");

            // 요청 셋은 창이 열렸는가와 단계를 요청마다 다시 본다. 가드는 쓰인 꼴 그대로이고 (뒤집히면 글자가 달라진다) 쓰는 줄보다 앞이다.
            AssertCount(source, RequestHandlerCount, WindowGuardWord);
            AssertCount(source, RequestHandlerCount, PhaseGuardWord);
            AssertOrder(pick, WindowGuardWord, PhaseGuardWord, "고르기");
            AssertOrder(pick, PhaseGuardWord, EnteredGuardWord, "고르기");
            AssertOrder(pick, EnteredGuardWord, "_pick =", "고르기");
            AssertOrder(enter, WindowGuardWord, PhaseGuardWord, "출품");
            AssertOrder(enter, PhaseGuardWord, EnteredGuardWord, "출품");
            AssertOrder(enter, EnteredGuardWord, BagRemoveWord, "출품");
            AssertOrder(enter, BagRemoveWord, LedgerEnterWord, "출품");
            AssertOrder(buy, WindowGuardWord, PhaseGuardWord, "구매");
            AssertOrder(buy, PhaseGuardWord, TicketGuardWord, "구매");
            AssertOrder(buy, TicketGuardWord, RoomGuardWord, "구매");
            AssertOrder(buy, RoomGuardWord, LedgerSpendWord, "구매");
            AssertOrder(buy, LedgerSpendWord, DropSelectionCallWord, "구매");
            AssertOrder(buy, DropSelectionCallWord, BagAddWord, "구매");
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
        public void DayCycle_InSource_KnowsFestivalOnlyThroughShowAsync()
        {
            // 하루의 주인은 축제의 창을 띄우는 것만 안다. 날도 표도 묻지 않는다. 시계를 멈추고 입력을 잠그는 곳은 여전히 하나다.
            string source = ReadSource(GameplayFolderName, DayCycleFileName);

            AssertCount(source, 1, "_festival.");
            AssertCount(source, 1, "_festival.ShowAsync(");
            AssertCount(source, 2, "Flow.Festival");
            AssertCount(source, 1, "TryBeginFlow(Flow.Festival");
            AssertCount(source, 1, "case Flow.Festival:");
            AssertCount(source, 1, "_player.enabled = false");
        }

        [Test]
        public void FestivalNotice_InRuntime_HasOnePublisherFileAndTwoSubscribers()
        {
            const string publishWord = "new FestivalNotice(";
            const string subscribeWord = "Subscribe<FestivalNotice>";
            const string phaseSubscribeWord = "Subscribe<FestivalPhaseChanged>";
            var publishers = new List<string>();
            var subscribers = new List<string>();
            var phaseSubscribers = new List<string>();
            int subscribeCount = 0;
            int phaseSubscribeCount = 0;
            foreach (string path in RuntimeSourcePaths())
            {
                string text = File.ReadAllText(path);
                string fileName = Path.GetFileName(path);
                if (text.Contains(publishWord))
                {
                    publishers.Add(fileName);
                }

                int inFile = CountOf(text, subscribeWord);
                if (inFile > 0)
                {
                    subscribeCount += inFile;
                    subscribers.Add(fileName);
                }

                int phaseInFile = CountOf(text, phaseSubscribeWord);
                if (phaseInFile > 0)
                {
                    phaseSubscribeCount += phaseInFile;
                    phaseSubscribers.Add(fileName);
                }
            }

            // 새 안내는 축제의 주인 한 파일에서만 나고, 안내와 소리 (M10e S4) 만 듣는다. 단계는 깃발과 곡의 지휘 (M10e S6) 만 듣는다.
            CollectionAssert.AreEqual(new[] { ControllerFileName }, publishers, "축제의 안내를 내는 파일");
            CollectionAssert.AreEquivalent(new[] { NoticeFileName, "EventSounds.cs" }, subscribers, "축제의 안내를 듣는 파일");
            Assert.AreEqual(2, subscribeCount, "축제의 안내를 듣는 곳의 수");
            CollectionAssert.AreEquivalent(new[] { HudFileName, "MusicDirector.cs" }, phaseSubscribers, "축제의 단계를 듣는 파일");
            Assert.AreEqual(2, phaseSubscribeCount, "축제의 단계를 듣는 곳의 수");
        }

        [Test]
        public void OtherControllers_InSource_DoNotNameFestival()
        {
            // 축제는 가방과 세계만 안다. 다른 주인들은 축제를 모른다 (가구는 다른 가구와 똑같이 놓인다).
            string[] fileNames =
            {
                "ResidentController.cs",
                "DecorController.cs",
                "AlmanacController.cs",
                "EconomyController.cs",
                "PlayerController.cs",
                "Region.cs",
            };

            List<string> offenders = FindWordsIn(GameplayFolderName, fileNames, new[] { FestivalWord });

            Assert.IsEmpty(offenders, "축제를 모르는 파일에 그 낱말이 있다 (주석 포함): " + string.Join(", ", offenders));
        }

        [Test]
        public void EveNotice_InSource_IsQueuedAndNeverSaved()
        {
            string source = ReadSource(GameplayFolderName, ControllerFileName);

            // 전날 안내는 한 곳에서만 나고, 그 호출은 시계의 핸들러 안의 "시계가 움직였다" 가드 아래 하나뿐이다.
            AssertCount(source, 1, EveKindWord);
            AssertCount(source, 1, AnnounceCallWord);
            string clock = MethodBody(source, ControllerFileName, ClockHandlerSignature);
            Assert.IsTrue(clock.Contains(AnnounceCallWord), "전날 안내의 호출이 시계의 핸들러 밖에 있다");
            AssertCount(source, 0, "Subscribe<DayStarted>");
            AssertCount(source, 0, "Subscribe<DayEnded>");

            string[] lines = ReadLines(GameplayFolderName, ControllerFileName);
            int callLine = -1;
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Contains(AnnounceCallWord))
                {
                    callLine = i;
                }
            }

            Assert.GreaterOrEqual(callLine, 0, "전날 안내의 호출이 없다");
            bool isGuarded = false;
            for (int i = Math.Max(0, callLine - GuardLookBackLines); i <= callLine; i++)
            {
                isGuarded |= lines[i].Contains(MovedGuardWord);
            }

            Assert.IsTrue(isGuarded, "전날 안내의 호출이 " + MovedGuardWord + " 안에 있지 않다: " + (callLine + 1));

            // 안내한 날을 저장하지 않는다. 짧은 낱말로 찾지 않는다 (Event, Every 에 걸린다).
            string[] savedFileNames = { SaveDataFileName, CodecFileName, LedgerFileName };
            string[] needles = { "_eveNoticeDay", "NoEveDay", "EveDay", EveKindWord, "IsFestivalEve" };
            List<string> offenders = FindWordsIn(GameplayFolderName, savedFileNames, needles);
            Assert.IsEmpty(offenders, "저장하는 쪽에 전날 안내의 글자가 있다 (주석 포함): " + string.Join(", ", offenders));

            // 안내는 온 자리에서 띄우지 않는다 (떠 있는 안내를 덮지 않고 기다리게 둔다). 날이 넘어가면 기다리던 것을 버린다.
            string notice = ReadSource(UiFolderName, NoticeFileName);
            string queue = MethodBody(notice, NoticeFileName, QueueEveSignature);
            Assert.IsFalse(queue.Contains(ShowCallWord), "전날 안내를 온 자리에서 띄운다");
            Assert.AreEqual(1, CountOf(notice, WaitingEveClearWord), NoticeFileName + " 의 " + WaitingEveClearWord);
        }

        private static void AssertCount(string source, int expected, string word)
        {
            Assert.AreEqual(expected, CountOf(source, word), "소스의 " + word + " 의 수 (주석 포함)");
        }

        // 본문에 first 와 second 가 둘 다 있고 first 가 먼저다.
        private static void AssertOrder(string body, string first, string second, string what)
        {
            int firstIndex = body.IndexOf(first, StringComparison.Ordinal);
            int secondIndex = body.IndexOf(second, StringComparison.Ordinal);
            Assert.GreaterOrEqual(firstIndex, 0, what + " 의 처리에 없다: " + first);
            Assert.GreaterOrEqual(secondIndex, 0, what + " 의 처리에 없다: " + second);
            Assert.Less(firstIndex, secondIndex, what + " 의 처리에서 순서가 바뀌었다: " + first + " → " + second);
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
