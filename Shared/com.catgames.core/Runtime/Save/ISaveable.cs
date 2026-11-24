namespace CatGames.Core.Save
{
    /// <summary>세이브 파일의 섹션 하나를 맡는 객체.</summary>
    public interface ISaveable
    {
        /// <summary>섹션 id. 파일 안에서 유일하다. 한번 정하면 바꾸지 않는다.</summary>
        string SaveId { get; }

        /// <summary>CaptureState 가 내놓는 JSON 의 현재 형식 버전. 1부터 시작한다.</summary>
        int SaveVersion { get; }

        /// <summary>현재 상태를 JSON 문자열로 돌려준다. 아직 저장할 상태가 없으면 null.</summary>
        string CaptureState();

        /// <summary>저장돼 있던 버전과 JSON 으로 상태를 되돌린다. version 은 1 이상 SaveVersion 이하다.</summary>
        void RestoreState(int version, string json);
    }
}
