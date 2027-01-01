using UnityEngine;
using CatGames.CatPool.Core;
using CatGames.Core;
using CatGames.Core.Save;
using TMPro;

namespace CatGames.CatPool.UI
{
    /// <summary>
    /// 저장에 생긴 일을 타이틀과 벽시계에서 말하는 한 줄 (허브 §17). 읽을 때의 일은 켠 뒤 한 번, 접힌 판은 접힌 뒤 한 번, 쓰지 못하는 것은 다시 쓸 수 있을 때까지다.
    /// 누름을 받지 않는다: 알고도 그냥 놀 수 있다.
    /// </summary>
    public sealed class SaveNotice : MonoBehaviour
    {
        [SerializeField] private TMP_Text _line;

        // 이 화면에서 말하고 있는 지난 일. 앱이 다녀와도 그대로 남는다.
        private string _past;

        /// <summary>말할 것이 있으면 보이고 없으면 치운다. 화면이 열릴 때와 앱이 돌아올 때 부른다. 쓰지 못한 저장은 여기서 한 번 더 써 본다.</summary>
        public void Refresh()
        {
            string key = FindLine(Services.Get<SaveSystem>(), Services.Get<SessionNotes>());
            _line.gameObject.SetActive(key != null);
            if (key != null) _line.text = GameText.Find(key);
        }

        /// <summary>화면을 떠났다. 지난 일은 다시 말하지 않는다.</summary>
        public void Forget()
        {
            _past = null;
        }

        // 쓰지 못하는 것이 먼저다: 지금 할 수 있는 일이 있다
        private string FindLine(SaveSystem saves, SessionNotes notes)
        {
            if (saves.IsFailing) saves.Save();
            if (saves.IsFailing) return GameText.SaveFailed;
            if (notes.IsMatchLost)
            {
                notes.IsMatchLost = false;
                _past = GameText.SaveMatchLost;
            }
            else if (!notes.IsLoadProblemTold)
            {
                notes.IsLoadProblemTold = true;
                _past = LineOf(saves.LoadProblem);
            }

            return _past;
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
