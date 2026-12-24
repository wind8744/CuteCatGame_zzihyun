using UnityEngine;
using UnityEngine.Localization.Components;
using CatGames.CatGolf.Core;
using CatGames.Core;
using CatGames.Core.Save;

namespace CatGames.CatGolf.UI
{
    /// <summary>
    /// 저장에 생긴 일을 타이틀에서 말하는 한 줄 (허브 §16.4). 읽을 때의 일은 켠 뒤 첫 타이틀에서만, 쓰지 못하는 것은 다시 쓸 수 있을 때까지다.
    /// 누름을 받지 않는다: 알고도 그냥 놀 수 있다.
    /// </summary>
    public sealed class SaveNotice : MonoBehaviour
    {
        [SerializeField] private LocalizeStringEvent _line;

        // 이 타이틀에서 말하고 있는 읽기의 일. 앱이 다녀와도 그대로 남는다.
        private string _loadLine;

        /// <summary>말할 것이 있으면 보이고 없으면 치운다. 타이틀이 열릴 때와 앱이 돌아올 때 부른다. 쓰지 못한 저장은 여기서 한 번 더 써 본다.</summary>
        public void Refresh()
        {
            string key = FindLine(Services.Get<SaveSystem>(), Services.Get<GameFlow>());
            gameObject.SetActive(key != null);
            if (key != null) LabelText.Show(_line, key);
        }

        // 쓰지 못하는 것이 먼저다: 지금 할 수 있는 일이 있다
        private string FindLine(SaveSystem saves, GameFlow flow)
        {
            if (saves.IsFailing) saves.Save();
            if (saves.IsFailing) return GameText.SaveFailed;
            if (flow.IsLoadProblemTold) return _loadLine;
            flow.IsLoadProblemTold = true;
            _loadLine = LineOf(saves.LoadProblem);
            return _loadLine;
        }

        private static string LineOf(SaveLoadProblem problem)
        {
            switch (problem)
            {
                case SaveLoadProblem.None: return null;
                case SaveLoadProblem.UsedBackup: return GameText.SaveUsedBackup;
                case SaveLoadProblem.NewerVersion: return GameText.SaveNewer;
                default: return GameText.SaveDamaged;
            }
        }
    }
}
