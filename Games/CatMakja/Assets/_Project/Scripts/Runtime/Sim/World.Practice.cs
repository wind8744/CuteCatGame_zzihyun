using System;

namespace CatGames.CatMakja.Sim
{
    /// <summary>
    /// 연습 장면 (허브 §11.1). 몸과 힘의 규칙은 경기와 같고, 시계와 시간 제한과 집사의 손이 없다: 읽고 해 보는 동안 쫓기지 않는다.
    /// 경기에서는 아무것도 부르지 않으므로 경기의 결과를 바꾸지 않는다.
    /// </summary>
    public sealed partial class World
    {
        private bool _isPractice;
        private bool _hasPracticeGrit;

        /// <summary>Begin 바로 뒤에 부른다. 출발 신호 없이 시작하고, hasGrit 이 거짓이면 근성이 쌓이지 않는다.</summary>
        public void StartPractice(bool hasGrit)
        {
            _isPractice = true;
            _hasPracticeGrit = hasGrit;
            _prepTicks = 0;
            _phase = TurnPhase.Run;
        }

        /// <summary>그 고양이를 그 자리에 세운다. StartPractice 뒤, 첫 Step 앞에 부른다.</summary>
        public void Place(int cat, float x, float y)
        {
            if (!_isPractice) throw new InvalidOperationException("연습 장면에서만 고양이를 옮긴다");
            CatBody body = _cats[cat];
            body.X = x;
            body.Y = y;
            body.PrevX = x;
            body.PrevY = y;
            if (cat != RunnerIndex) return;
            _bestY = y;

            // 이미 지나온 길목은 세지 않는다 (지났다는 사건이 한꺼번에 나지 않게)
            float clear = _course.ChokeThickness * 0.5f + _t.CatRadius;
            while (_chokesPassed < _course.Chokes.Length && y > _course.Chokes[_chokesPassed].Y + clear) _chokesPassed++;
        }

        private void VisitPractice<TV>(ref TV v) where TV : struct, IStateVisitor
        {
            _isPractice = v.Bool(_isPractice);
            _hasPracticeGrit = v.Bool(_hasPracticeGrit);
        }

        private void StepPractice()
        {
            _clockTicks++;
            CatBody r = _cats[RunnerIndex];
            if (r.Y > _bestY) _bestY = r.Y;
            StepChokePass(r);
            if (_hasPracticeGrit) StepGrit(r);
        }
    }
}
