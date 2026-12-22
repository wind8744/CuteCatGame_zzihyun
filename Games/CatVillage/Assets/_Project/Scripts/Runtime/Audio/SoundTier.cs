namespace CatGames.CatVillage.Audio
{
    /// <summary>
    /// 소리의 크기 층 (M10e §2.1). 크기는 파일에 구워 있고, 여기서는 같은 프레임에 겹친 소리 가운데 무엇이 나는지, 음악이 얼마나 비켜 주는지, 손에 진동이 오는지를 정한다.
    /// 뒤의 것이 이긴다. 에셋에 번호로 저장된다.
    /// </summary>
    public enum SoundTier
    {
        /// <summary>걸음처럼 가장 작은 것 (핫바 고르기, 빈 거둠).</summary>
        Step = 0,

        /// <summary>단추, 창, 받아들였지만 안 된 일.</summary>
        Ui = 1,

        /// <summary>손일, 줍기, 동전.</summary>
        Small = 2,

        /// <summary>잡기, 완성, 납품.</summary>
        Mid = 3,

        /// <summary>하루의 징글 (잠, 정산, 아침).</summary>
        Day = 4,

        /// <summary>큰 보상의 징글.</summary>
        Big = 5,
    }
}
