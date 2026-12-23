namespace CatGames.CatVillage.Audio
{
    /// <summary>한 입이 할 말의 무게. 무거운 말은 하던 가벼운 말을 끊고, 같거나 가벼운 말은 하던 말과 쉬는 시간에 밀려 나지 않는다.</summary>
    public enum VoiceRank
    {
        /// <summary>혼자 내는 작은 소리: 가까이 온 고양이에게 하는 인사, 동물의 가끔 소리. 누가 말하는 중이면 나지 않는다.</summary>
        Call = 0,

        /// <summary>건넨 말에 대한 답: 말 걸기, 이미 만진 동물, 되풀이하는 쓰다듬기.</summary>
        Talk = 1,

        /// <summary>한 번뿐인 일에 대한 답: 선물, 첫 손길, 먹이, 친구가 됨.</summary>
        Reaction = 2,
    }
}
