#if UNITY_EDITOR || UNITY_STANDALONE
using System;
using System.IO;
using System.Linq;
using System.Text;

namespace CatGames.CatPool.Proto
{
    /// <summary>창구가 밖과 주고받는 폴더: 물음 ask.txt, 답 answer.txt, 번호를 매긴 그림과 필름. 두 창구가 같이 쓴다.</summary>
    internal sealed class TalkMail
    {
        private const string AskFile = "ask.txt";
        private const string AnswerFile = "answer.txt";

        private readonly string _folder;
        private readonly TalkPhone _phone;
        private int _turn;

        public TalkMail(string folder, TalkPhone phone)
        {
            _folder = folder;
            _phone = phone;
        }

        private string PicturePath => Path.Combine(_folder, _turn.ToString("000") + "_now.png");
        private string FilmStart => Path.Combine(_folder, _turn.ToString("000") + "_film");

        /// <summary>앞에 쓰던 폴더면 번호를 이어 간다: 새 그림이 앞의 그림을 덮지 않는다.</summary>
        public void Resume()
        {
            string last = Directory.GetFiles(_folder, "*_now.png").Select(Path.GetFileName).OrderBy(name => name, StringComparer.Ordinal).LastOrDefault();
            if (last != null) _turn = int.Parse(last.Substring(0, last.IndexOf('_'))) + 1;
        }

        /// <summary>물음이 와 있으면 꺼낸다.</summary>
        public bool TryTake(out string text)
        {
            string path = Path.Combine(_folder, AskFile);
            text = null;
            if (!File.Exists(path)) return false;
            text = File.ReadAllText(path);
            File.Delete(path);
            return true;
        }

        /// <summary>지금 화면을 필름의 다음 칸에 넣는다.</summary>
        public void Shoot() => _phone.Shoot(FilmStart);

        /// <summary>필름을 맺고 그 이름들을 적는다.</summary>
        public string NameFilms()
        {
            int sheets = _phone.EndFilm(FilmStart);
            var names = new StringBuilder();
            for (int i = 0; i < sheets; i++) names.Append("\n필름: ").Append(TalkPhone.SheetPath(FilmStart, i));
            return names.ToString();
        }

        /// <summary>지금 화면을 남기고 그 이름을 적는다.</summary>
        public string TakePicture()
        {
            string path = PicturePath;
            _phone.Save(path);
            return "지금: " + path;
        }

        /// <summary>답한다. 다 쓴 뒤에 이름을 바꾼다: 기다리는 쪽이 반만 쓴 답을 읽지 않는다.</summary>
        public void Answer(string text)
        {
            const string Unfinished = ".part";
            string path = Path.Combine(_folder, AnswerFile);
            File.WriteAllText(path + Unfinished, text + "\n");
            if (File.Exists(path)) File.Delete(path);
            File.Move(path + Unfinished, path);
            _turn++;
        }
    }
}
#endif
