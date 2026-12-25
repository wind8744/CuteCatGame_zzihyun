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
    }
}
