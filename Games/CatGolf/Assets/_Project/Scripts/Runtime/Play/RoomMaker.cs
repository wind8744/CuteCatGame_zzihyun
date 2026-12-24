using System;
using System.Threading.Tasks;
using CatGames.CatGolf.Sim;
using CatGames.Core;

namespace CatGames.CatGolf.Play
{
    /// <summary>
    /// 다음 홀의 방 하나를 뒤 스레드에서 미리 만든다 (허브 §16.3). 뒤에서는 Unity 를 부르지 않는다: 글과 수치만 건너간다.
    /// 뒤에서 난 예외는 앞 스레드에서 로그로 남기고, 그 방은 없던 것으로 친다: 부른 쪽이 그 자리에서 만든다.
    /// </summary>
    internal sealed class RoomMaker
    {
        private string _text;
        private Task<HoleRoom> _task;

        /// <summary>미리 만든 (또는 만들고 있는) 방이 있다.</summary>
        public bool HasRoom => _task != null;

        /// <summary>다 만들었다.</summary>
        public bool IsReady => _task != null && _task.IsCompleted;

        /// <summary>그 배치의 방을 만들기 시작한다. 이미 그 방이면 그대로 두고, 다른 방이면 앞의 것을 잊는다.</summary>
        public void Prepare(string text, ShotTuning tuning)
        {
            if (_text == text) return;
            _text = text;
            _task = Task.Run(() => new HoleRoom(HoleText.Parse(text), tuning));
            Watch(_task);
        }

        /// <summary>그 배치의 방을 꺼내고 잊는다. 덜 됐으면 기다린다 (처음부터 만드는 것보다 짧다). 미리 만든 것이 아니거나 만들다 실패했으면 false 다.</summary>
        public bool TryTake(string text, out HoleRoom room)
        {
            Task<HoleRoom> task = _text == text ? _task : null;
            Forget();
            room = null;
            if (task == null) return false;

            // Wait 와 달리 뒤에서 난 예외를 여기서 다시 던지지 않는다
            Task.WaitAny(task);
            if (task.Status == TaskStatus.RanToCompletion) room = task.Result;
            return room != null;
        }

        /// <summary>미리 만든 것을 버린다. 만드는 중이면 혼자 끝나고 거두어진다 (길어야 0.2초).</summary>
        public void Forget()
        {
            _text = null;
            _task = null;
        }

        // 꺼내지 않고 버린 방의 예외도 놓치지 않는다
        private static async void Watch(Task task)
        {
            try
            {
                await task;
            }
            catch (Exception exception)
            {
                CatLog.Exception(exception);
            }
        }
    }
}
