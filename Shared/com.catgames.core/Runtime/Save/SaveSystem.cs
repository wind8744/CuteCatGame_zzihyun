using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace CatGames.Core.Save
{
    /// <summary>
    /// 폴더 하나에 세이브 파일 하나(슬롯 하나)를 읽고 쓴다. 만들어질 때 파일을 읽는다.
    /// 메인 스레드 전용이고 모든 동작이 동기다. 저장 폴더는 만드는 쪽이 정해 주고, 받은 폴더 밖은 읽지도 쓰지도 않는다.
    /// </summary>
    public sealed class SaveSystem
    {
        /// <summary>이 빌드가 읽고 쓰는 엔벨로프 형식의 버전.</summary>
        public const int FormatVersion = 1;

        /// <summary>내용이 같은 저장을 다시 쓰지 않는 간격 (초).</summary>
        public const int MinRewriteIntervalSeconds = 2;

        /// <summary>세이브 파일 이름.</summary>
        public const string FileName = "save.json";

        private const string BackupSuffix = ".bak";
        private const string TempSuffix = ".tmp";
        private const string CorruptTag = "corrupt";
        private const string NewerTag = "newer";
        private const string UnreadTag = "unread";
        private const string LogPrefix = "[SaveSystem] ";

        private readonly string _directory;
        private readonly string _mainPath;
        private readonly string _backupPath;
        private readonly string _tempPath;
        private readonly Func<long> _utcNow;
        private readonly List<SectionData> _sections = new List<SectionData>();
        private readonly List<ISaveable> _saveables = new List<ISaveable>();

        private long _savedAtUnix;
        private string _lastWrittenSignature;
        private long _lastWriteUnix;
        private string _pendingMainTag;
        private string _pendingBackupTag;
        private bool _isSourceBackup;
        private bool _keepsSourceInPlace;
        private bool _hasWrittenSinceLoad;
        private bool _isBusy;

        /// <summary>directory 의 세이브를 읽어 들인 상태로 만들어진다. utcNow 는 UTC 유닉스 초를 돌려준다.</summary>
        public SaveSystem(string directory, Func<long> utcNow = null)
        {
            if (string.IsNullOrEmpty(directory))
            {
                throw new ArgumentException("세이브 폴더 경로가 비어 있다", nameof(directory));
            }

            _directory = directory;
            _mainPath = Path.Combine(directory, FileName);
            _backupPath = _mainPath + BackupSuffix;
            _tempPath = _mainPath + TempSuffix;
            _utcNow = utcNow ?? GetSystemUnixSeconds;
            Load();
        }

        /// <summary>세이브 파일의 전체 경로 (directory/save.json).</summary>
        public string FilePath => _mainPath;

        /// <summary>메모리에 섹션이 하나라도 있으면 true.</summary>
        public bool HasSave => _sections.Count > 0;

        /// <summary>마지막으로 읽었거나 쓴 저장의 UTC 유닉스 초. 없으면 0.</summary>
        public long SavedAtUnix => _savedAtUnix;

        /// <summary>읽을 때 생긴 일 가운데 가장 무거운 것. 섹션의 문제는 그 주인을 Register 한 뒤에 드러난다.</summary>
        public SaveLoadProblem LoadProblem { get; private set; }

        /// <summary>마지막 쓰기가 실패한 채다 (디스크가 찼거나 쓸 수 없다). 다음 Save 가 쓰면 풀린다. 게임은 이것을 보고 플레이어에게 알린다.</summary>
        public bool IsFailing { get; private set; }

        /// <summary>섹션의 주인을 등록하고, 저장된 섹션이 있으면 이 호출 안에서 바로 복원한다. 복원했으면 true.</summary>
        public bool Register(ISaveable saveable)
        {
            if (saveable == null)
            {
                throw new ArgumentNullException(nameof(saveable));
            }

            string id = saveable.SaveId;
            if (string.IsNullOrEmpty(id))
            {
                throw new ArgumentException("SaveId 가 비어 있다", nameof(saveable));
            }

            if (saveable.SaveVersion < 1)
            {
                throw new ArgumentException("SaveVersion 은 1 이상이어야 한다: " + id, nameof(saveable));
            }

            ThrowIfBusy();

            int existing = FindSaveable(id);
            if (existing >= 0)
            {
                if (ReferenceEquals(_saveables[existing], saveable))
                {
                    CatLog.Warn(LogPrefix + "AlreadyRegistered: 같은 객체를 다시 등록했다: " + id);
                    return false;
                }

                CatLog.Warn(LogPrefix + "ReplacedSaveable: 같은 id 의 새 객체가 이전 객체를 대신한다: " + id);
                _saveables[existing] = saveable;
            }
            else
            {
                _saveables.Add(saveable);
            }

            int index = FindSection(id);
            if (index < 0)
            {
                return false;
            }

            SectionData section = _sections[index];
            if (section.Version > saveable.SaveVersion)
            {
                CatLog.Error(LogPrefix + "NewerSection: 더 새 버전이 쓴 섹션이라 복원하지 않는다: " + id);
                MarkSourceForPreservation(NewerTag);
                Note(SaveLoadProblem.NewerVersion);
                return false;
            }

            _isBusy = true;
            try
            {
                saveable.RestoreState(section.Version, section.Json);
                return true;
            }
            catch (Exception exception)
            {
                // 섹션 하나를 읽지 못해도 게임은 시작해야 한다. 그 주인은 기본 상태로 남고 원본 파일은 덮어쓰기 전에 보존한다.
                CatLog.Exception(exception);
                MarkSourceForPreservation(CorruptTag);
                Note(SaveLoadProblem.Damaged);
                return false;
            }
            finally
            {
                _isBusy = false;
            }
        }

        /// <summary>같은 객체가 등록돼 있을 때만 등록을 해제한다. 캡처하지 않으며 메모리의 섹션은 그대로 둔다.</summary>
        public void Unregister(ISaveable saveable)
        {
            ThrowIfBusy();
            for (int i = 0; i < _saveables.Count; i++)
            {
                if (ReferenceEquals(_saveables[i], saveable))
                {
                    _saveables.RemoveAt(i);
                    return;
                }
            }
        }

        /// <summary>등록된 객체를 캡처해 파일에 쓴다. 파일을 새로 썼으면 true. 입출력 오류로 던지지 않는다.</summary>
        public bool Save()
        {
            ThrowIfBusy();

            // 등록된 주인이 없으면 새로 담을 것이 없다. 저장 시각만 바뀐 파일을 쓰지 않는다 (타이틀 씬, 씬을 불러오는 중).
            if (_saveables.Count == 0)
            {
                return false;
            }

            Capture();
            if (_sections.Count == 0)
            {
                return false;
            }

            long now = ClampedNow();
            string signature = JsonUtility.ToJson(new FileData(FormatVersion, 0L, _sections));
            long sinceLastWrite = now - _lastWriteUnix;
            if (signature == _lastWrittenSignature && sinceLastWrite >= 0L && sinceLastWrite < MinRewriteIntervalSeconds)
            {
                return false;
            }

            string json = JsonUtility.ToJson(new FileData(FormatVersion, now, _sections));
            IsFailing = !TryWrite(json);
            if (IsFailing)
            {
                return false;
            }

            _lastWrittenSignature = signature;
            _lastWriteUnix = now;
            _savedAtUnix = now;
            _hasWrittenSinceLoad = true;
            return true;
        }

        /// <summary>메모리의 섹션을 전부 버린다 (새 게임). 파일과 등록된 객체는 건드리지 않는다.</summary>
        public void Clear()
        {
            ThrowIfBusy();
            _sections.Clear();
            _savedAtUnix = 0L;
        }

        private static long GetSystemUnixSeconds()
        {
            return DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }

        private static FileState Inspect(string path, out FileData data)
        {
            data = null;
            if (!File.Exists(path))
            {
                return FileState.Missing;
            }

            string text;
            try
            {
                text = File.ReadAllText(path);
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                CatLog.Error(LogPrefix + "ReadFailed: 세이브 파일을 읽지 못했다: " + path + " (" + exception.Message + ")");
                return FileState.ReadFailed;
            }

            FileData parsed;
            try
            {
                parsed = JsonUtility.FromJson<FileData>(text);
            }
            catch (ArgumentException)
            {
                // JsonUtility 는 잘못된 JSON 에 전부 ArgumentException 을 던진다. 내용이 깨진 파일이다.
                return FileState.Corrupt;
            }

            if (parsed == null)
            {
                return FileState.Corrupt;
            }

            if (parsed.FormatVersion > FormatVersion)
            {
                return FileState.Newer;
            }

            if (parsed.FormatVersion < 1 || !HasValidSections(parsed.Sections))
            {
                return FileState.Corrupt;
            }

            data = parsed;
            return FileState.Readable;
        }

        // 이 클래스가 쓴 파일이라면 생길 수 없는 섹션이 하나라도 있으면 파일 전체를 깨진 것으로 본다.
        private static bool HasValidSections(List<SectionData> sections)
        {
            if (sections == null || sections.Count == 0)
            {
                return false;
            }

            for (int i = 0; i < sections.Count; i++)
            {
                SectionData section = sections[i];
                if (section == null
                    || string.IsNullOrEmpty(section.Id)
                    || section.Version < 1
                    || string.IsNullOrEmpty(section.Json))
                {
                    return false;
                }

                for (int j = 0; j < i; j++)
                {
                    if (sections[j].Id == section.Id)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        private void Load()
        {
            FileState mainState = Inspect(_mainPath, out FileData main);
            FileState backupState = Inspect(_backupPath, out FileData backup);
            _pendingMainTag = SettleUnreadable(_mainPath, mainState);
            _pendingBackupTag = SettleUnreadable(_backupPath, backupState);

            FileData source = null;
            if (mainState == FileState.Readable)
            {
                source = main;
            }
            else if (mainState != FileState.Newer && backupState == FileState.Readable)
            {
                // 주 파일이 없거나, 깨졌거나, 읽을 수 없으면 백업으로 물러난다.
                // 더 새 형식일 때만 물러나지 않는다 (사용자가 모르게 옛 진행으로 이어지고 다음 저장이 그것을 굳힌다).
                source = backup;
                _isSourceBackup = true;

                // 주 파일이 없는 것은 이름을 바꾸다 꺼진 자국이다. 잃은 것이 마지막 저장 하나뿐이라 알리지 않는다.
                if (mainState != FileState.Missing) Note(SaveLoadProblem.UsedBackup);
            }
            else if (mainState == FileState.Newer || backupState == FileState.Newer)
            {
                Note(SaveLoadProblem.NewerVersion);
            }
            else if (mainState != FileState.Missing || backupState != FileState.Missing)
            {
                Note(SaveLoadProblem.Damaged);
            }

            if (source == null)
            {
                return;
            }

            _sections.AddRange(source.Sections);
            _savedAtUnix = Math.Max(0L, source.SavedAtUnix);
        }

        private void Note(SaveLoadProblem problem)
        {
            if (problem > LoadProblem) LoadProblem = problem;
        }

        // 읽지 못한 파일을 어떻게 남길지 정한다. 돌려주는 값은 다음 쓰기 직전에 치워 둘 때의 태그이고, 할 일이 없으면 null 이다.
        private string SettleUnreadable(string path, FileState state)
        {
            switch (state)
            {
                case FileState.Corrupt:
                    if (!TryMoveAside(path, CorruptTag, out string target))
                    {
                        return CorruptTag;
                    }

                    CatLog.Error(LogPrefix + "Corrupt: 읽을 수 없는 세이브 파일을 옮겨 두었다: " + target);
                    return null;
                case FileState.Newer:
                    CatLog.Error(LogPrefix + "NewerFormat: 더 새 버전이 쓴 세이브 파일이다. 덮어쓰기 직전까지 건드리지 않는다: " + path);
                    return NewerTag;
                case FileState.ReadFailed:
                    return UnreadTag;
                default:
                    return null;
            }
        }

        private void MarkSourceForPreservation(string tag)
        {
            if (_hasWrittenSinceLoad)
            {
                return;
            }

            if (_isSourceBackup)
            {
                _pendingBackupTag ??= tag;
            }
            else
            {
                _pendingMainTag ??= tag;
            }

            // 메모리에 올린 파일은 지금의 진행을 담고 있다. 옮기지 않고 사본만 남긴다 (TrySetAsidePending).
            _keepsSourceInPlace = true;
        }

        private void Capture()
        {
            _isBusy = true;
            try
            {
                for (int i = 0; i < _saveables.Count; i++)
                {
                    ISaveable saveable = _saveables[i];
                    string json;
                    try
                    {
                        json = saveable.CaptureState();
                    }
                    catch (Exception exception)
                    {
                        // 섹션 하나의 캡처 실패가 다른 섹션의 저장을 막지 않게 한다. 그 섹션은 직전 값을 유지한다.
                        CatLog.Exception(exception);
                        continue;
                    }

                    if (!string.IsNullOrEmpty(json))
                    {
                        SetSection(saveable.SaveId, saveable.SaveVersion, json);
                    }
                }
            }
            finally
            {
                _isBusy = false;
            }
        }

        private void SetSection(string id, int version, string json)
        {
            int index = FindSection(id);
            if (index >= 0)
            {
                _sections[index].Set(version, json);
            }
            else
            {
                _sections.Add(new SectionData(id, version, json));
            }
        }

        private bool TryWrite(string json)
        {
            try
            {
                Directory.CreateDirectory(_directory);
                byte[] bytes = new UTF8Encoding(false).GetBytes(json);
                using (var stream = new FileStream(_tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(true);
                }

                // 읽지 못한 파일이 제자리에 남아 있으면 그 위에 쓰지 않는다. 먼저 고유한 이름으로 옮긴다.
                if (!TrySetAsidePending())
                {
                    return false;
                }

                if (File.Exists(_mainPath))
                {
                    File.Delete(_backupPath);
                    File.Move(_mainPath, _backupPath);
                }

                File.Move(_tempPath, _mainPath);
                return true;
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                CatLog.Error(LogPrefix + "WriteFailed: 세이브 파일을 쓰지 못했다: " + _mainPath + " (" + exception.Message + ")");
                return false;
            }
        }

        private bool TrySetAsidePending()
        {
            // 메모리에 올린 원본(읽을 수는 있었지만 어떤 섹션이 복원되지 않은 파일)은 제자리에 두고 사본을 남긴다.
            // 옮겨 버리면 새 파일을 놓기 전에 죽었을 때 save.json 과 save.json.bak 어디에도 직전 세대가 없다.
            // 읽지 못한 파일은 올린 적이 없으므로 그대로 옮긴다.
            if (_pendingMainTag != null)
            {
                bool keepsInPlace = _keepsSourceInPlace && !_isSourceBackup;
                if (!TrySetAside(_mainPath, _pendingMainTag, keepsInPlace, out string target))
                {
                    return false;
                }

                if (target != null)
                {
                    CatLog.Warn(LogPrefix + "SetAside: 덮어쓰기 전에 원본을 남겨 두었다: " + target);
                }

                _pendingMainTag = null;
            }

            if (_pendingBackupTag != null)
            {
                bool keepsInPlace = _keepsSourceInPlace && _isSourceBackup;
                if (!TrySetAside(_backupPath, _pendingBackupTag, keepsInPlace, out string target))
                {
                    return false;
                }

                if (target != null)
                {
                    CatLog.Warn(LogPrefix + "SetAside: 덮어쓰기 전에 원본을 남겨 두었다: " + target);
                }

                _pendingBackupTag = null;
            }

            _keepsSourceInPlace = false;
            return true;
        }

        private bool TrySetAside(string path, string tag, bool keepsInPlace, out string target)
        {
            return keepsInPlace ? TryCopyAside(path, tag, out target) : TryMoveAside(path, tag, out target);
        }

        // 파일을 지우지 않고 겹치지 않는 이름으로 옮긴다. 파일이 없으면 할 일이 없다 (target 은 null).
        private bool TryMoveAside(string path, string tag, out string target)
        {
            target = null;
            if (!File.Exists(path))
            {
                return true;
            }

            string candidate = PickAsideName(path, tag);
            try
            {
                File.Move(path, candidate);
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                CatLog.Error(LogPrefix + "AsideFailed: 세이브 파일을 옮기지 못했다: " + path + " (" + exception.Message + ")");
                return false;
            }

            target = candidate;
            return true;
        }

        // 파일을 제자리에 둔 채 겹치지 않는 이름의 사본을 남긴다. 파일이 없으면 할 일이 없다 (target 은 null).
        private bool TryCopyAside(string path, string tag, out string target)
        {
            target = null;
            if (!File.Exists(path))
            {
                return true;
            }

            string candidate = PickAsideName(path, tag);
            string staging = candidate + TempSuffix;
            try
            {
                // 반쯤 복사된 파일이 치워 둔 이름으로 보이지 않게 임시 이름으로 복사한 뒤 이름을 바꾼다.
                File.Copy(path, staging, true);
                File.Move(staging, candidate);
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                CatLog.Error(LogPrefix + "AsideFailed: 세이브 파일의 사본을 남기지 못했다: " + path + " (" + exception.Message + ")");
                return false;
            }

            target = candidate;
            return true;
        }

        private string PickAsideName(string path, string tag)
        {
            string stem = path + "." + tag + "-" + ClampedNow().ToString(CultureInfo.InvariantCulture);
            string candidate = stem;
            for (int suffix = 2; File.Exists(candidate); suffix++)
            {
                candidate = stem + "-" + suffix.ToString(CultureInfo.InvariantCulture);
            }

            return candidate;
        }

        private long ClampedNow()
        {
            return Math.Max(0L, _utcNow());
        }

        private int FindSection(string id)
        {
            for (int i = 0; i < _sections.Count; i++)
            {
                if (_sections[i].Id == id)
                {
                    return i;
                }
            }

            return -1;
        }

        private int FindSaveable(string id)
        {
            for (int i = 0; i < _saveables.Count; i++)
            {
                if (_saveables[i].SaveId == id)
                {
                    return i;
                }
            }

            return -1;
        }

        private void ThrowIfBusy()
        {
            if (_isBusy)
            {
                throw new InvalidOperationException("CaptureState 나 RestoreState 안에서 SaveSystem 을 다시 부를 수 없다");
            }
        }

        private enum FileState
        {
            Missing = 0,
            Readable = 1,
            Corrupt = 2,
            Newer = 3,
            ReadFailed = 4,
        }

        [Serializable]
        private sealed class FileData
        {
            [SerializeField] private int _formatVersion;
            [SerializeField] private long _savedAtUnix;
            [SerializeField] private List<SectionData> _sections = new List<SectionData>();

            public FileData()
            {
            }

            public FileData(int formatVersion, long savedAtUnix, List<SectionData> sections)
            {
                _formatVersion = formatVersion;
                _savedAtUnix = savedAtUnix;
                _sections = sections;
            }

            public int FormatVersion => _formatVersion;

            public long SavedAtUnix => _savedAtUnix;

            public List<SectionData> Sections => _sections;
        }

        [Serializable]
        private sealed class SectionData
        {
            [SerializeField] private string _id;
            [SerializeField] private int _version;
            [SerializeField] private string _json;

            public SectionData()
            {
            }

            public SectionData(string id, int version, string json)
            {
                _id = id;
                _version = version;
                _json = json;
            }

            public string Id => _id;

            public int Version => _version;

            public string Json => _json;

            public void Set(int version, string json)
            {
                _version = version;
                _json = json;
            }
        }
    }
}
