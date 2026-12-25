namespace CatGames.Net
{
    /// <summary>
    /// 그 서비스의 방 코드가 어떻게 생겼는가. 방 화면이 글쇠판 (숫자만인가) 과 "들어가기" 단추를 켜는 때를 여기서 읽는다.
    /// 모양이 맞다고 그런 방이 있다는 뜻은 아니다. 코드는 서비스가 주는 데이터라 화면이 번역하지 않는다.
    /// </summary>
    public readonly struct RoomCodeShape
    {
        public RoomCodeShape(int minLength, int maxLength, bool isDigitsOnly)
        {
            MinLength = minLength;
            MaxLength = maxLength;
            IsDigitsOnly = isDigitsOnly;
        }

        public int MinLength { get; }
        public int MaxLength { get; }

        /// <summary>숫자로만 된 코드인가. 아니면 영문자와 숫자다 (대소문자는 가리지 않는다).</summary>
        public bool IsDigitsOnly { get; }

        /// <summary>앞뒤의 빈칸을 뺀 code 가 이 모양에 맞는가 (길이, 글자의 종류).</summary>
        public bool Fits(string code)
        {
            if (code == null) return false;
            int start = 0;
            int end = code.Length;
            while (start < end && code[start] == ' ') start++;
            while (end > start && code[end - 1] == ' ') end--;
            int length = end - start;
            if (length < MinLength || length > MaxLength || length == 0) return false;
            for (int i = start; i < end; i++)
            {
                char c = code[i];
                bool isDigit = c >= '0' && c <= '9';
                bool isLetter = (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z');
                if (!isDigit && (IsDigitsOnly || !isLetter)) return false;
            }

            return true;
        }

        /// <summary>
        /// 글 속에서 이 모양의 코드를 찾는다 (메신저에서 초대 문장을 통째로 복사해 온 것). 앞뒤의 빈칸과 줄바꿈을 뗀 글 전체가 모양에 맞으면 그것이 코드다.
        /// 아니면 영문자·숫자가 아닌 것으로 끊은 토막 가운데 모양에 맞는 것이 꼭 하나일 때 그것이다 (같은 토막이 되풀이된 것은 하나로 센다).
        /// 영문자가 섞이는 코드는 소문자가 없는 토막만 본다: 서비스가 주는 코드는 대문자라, 문장의 낱말을 코드로 읽지 않는다.
        /// 없거나 여럿이면 null 이다: 짐작해서 틀린 방을 두드리지 않는다.
        /// </summary>
        public string Find(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            string whole = text.Trim();
            if (Fits(whole)) return whole;

            string found = null;
            int start = -1;
            for (int i = 0; i <= whole.Length; i++)
            {
                bool isPart = i < whole.Length && IsCodeChar(whole[i]);
                if (isPart)
                {
                    if (start < 0) start = i;
                    continue;
                }

                if (start < 0) continue;
                string piece = whole.Substring(start, i - start);
                start = -1;
                if (!Fits(piece) || HasLowercase(piece)) continue;
                if (found != null && found != piece) return null;
                found = piece;
            }

            return found;
        }

        private static bool IsCodeChar(char c)
        {
            return (c >= '0' && c <= '9') || (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z');
        }

        private static bool HasLowercase(string piece)
        {
            for (int i = 0; i < piece.Length; i++)
            {
                if (piece[i] >= 'a' && piece[i] <= 'z') return true;
            }

            return false;
        }
    }
}
