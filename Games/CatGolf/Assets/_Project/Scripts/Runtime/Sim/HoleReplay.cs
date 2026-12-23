using System.Collections.Generic;

namespace CatGames.CatGolf.Sim
{
    /// <summary>기록한 입력으로 한 홀을 다시 굴린다 (어제의 나, 다시 보기).</summary>
    public static class HoleReplay
    {
        /// <summary>처음부터 끝까지 다시 굴린다. 기록대로 덮칠 수 없으면 false 다: 규칙이나 수치가 바뀐 기록이니 버린다.</summary>
        public static bool Run(HoleSession session, IReadOnlyList<StrokeRecord> records)
        {
            session.Restart();
            for (int i = 0; i < records.Count; i++)
            {
                if (!session.Tap(records[i].Shot)) return false;
                while (session.IsRolling)
                {
                    if (!Feed(session, records[i])) return false;
                    session.Tick();
                }

                if (records[i].Pounce.Kind != PounceKind.None && !session.Stroke.HasPounced) return false;
            }

            return true;
        }

        /// <summary>이 틱에 기록된 덮치기가 있으면 넣는다. 한 틱씩 돌리는 뷰가 Tick 앞에 부른다.</summary>
        public static bool Feed(HoleSession session, StrokeRecord record)
        {
            if (record.Pounce.Kind == PounceKind.None || session.Stroke.CurrentTick != record.PounceTick) return true;
            return session.TryPounce(record.Pounce);
        }
    }
}
