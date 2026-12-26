using System;
using System.Collections.Generic;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;

namespace CatGames.CatMakja.Editor
{
    /// <summary>
    /// 중계의 문구 (허브 §12.1). 여기 있는 것은 엄숙한 말투이고, 흥분한 말투는 ExcitedCommentaryLines 다. 사건마다 몇 줄이고, 자리(`CommentarySetAsset.KeyOf`)가 그대로 표의 키다. 한 번 표에 들어간 뒤에는 표의 글이 주인이다 (MakjaStrings).
    /// {0} 은 고양이의 이름, {1} 은 초다. 이름 뒤에는 조사를 바로 붙이지 않는다 ("{0} 선수"): 받침에 따라 어긋난다.
    /// 문장이 길어 문장 사이에서 줄이 나뉘지 않는 글은 줄 바꿀 자리를 \n 으로 적는다 (CommentaryTexts.BreakRows). 말 덩어리를 끊지 않는다.
    /// 플레이어의 실수는 놀리지 않고 태도를 높이 산다.
    /// </summary>
    internal static class CommentaryLines
    {
        /// <summary>표에 넣을 줄들. 번호는 사건마다 0 부터 이어진다.</summary>
        public static MakjaLine[] Lines(CommentaryTone tone)
        {
            var next = new Dictionary<CommentaryKind, int>();
            return Array.ConvertAll(tone == CommentaryTone.Excited ? ExcitedCommentaryLines.Texts() : Texts(), text =>
            {
                next.TryGetValue(text.Kind, out int variant);
                next[text.Kind] = variant + 1;
                return new MakjaLine(CommentarySetAsset.KeyOf(text.Kind, variant, tone), text.Korean, text.English);
            });
        }

        /// <summary>그 사건의 글의 수. 두 말투가 같다.</summary>
        public static int Count(CommentaryKind kind)
        {
            return Array.FindAll(Texts(), text => text.Kind == kind).Length;
        }

        private static (CommentaryKind Kind, string Korean, string English)[] Texts()
        {
            return new[]
            {
                (CommentaryKind.Opening, "올해 참가 선수는 넷입니다. 대진표는 최선을 다해 짰습니다.", "Four cats entered this year. The bracket did its best."),
                (CommentaryKind.Opening, "깃발에 그린 생선은 먹는 것이 아닙니다. 선수 전원에게 두 번 공지했습니다.", "The fish on the flag is not edible. All cats were notified. Twice."),
                (CommentaryKind.Opening, "중계석은 오늘도 담장 위입니다. 내려가는 방법은 경기 뒤에 찾겠습니다.", "We join you from the top of the wall. How we get down is a matter for later."),
                (CommentaryKind.Opening, "규칙은 하나, 끝까지 가면 됩니다. 나머지는 선수들이 방금 지어냈습니다.", "One rule: get to the end. The players made up the rest just now."),
                (CommentaryKind.Opening, "선수 입장이 조금 늦었습니다.\n전원이 문 앞에 서서 나갈지 말지를 고민했습니다.", "The players were slow to enter.\nEach one stopped in the doorway to think."),
                (CommentaryKind.Opening, "관중 여러분, 까치발은 삼가 주십시오. 뒤에 앉은 참새가 안 보입니다.", "Spectators, please do not stand on tiptoe. The sparrows behind you cannot see."),

                (CommentaryKind.SecondHalf, "공수가 바뀌었습니다. 방금까지 막던 분이 이제는 뚫겠다고 합니다.", "Sides have switched. The cat\nwho blocked everyone now wants through."),
                (CommentaryKind.SecondHalf, "같은 골목, 반대 입장입니다. 억울한 쪽도 바뀌었습니다.", "Same alley, opposite opinions. The grievances have also changed sides."),
                (CommentaryKind.SecondHalf, "후반입니다. 쉬는 시간에 전원이 앞발을 핥았습니다.\n컨디션은 완벽합니다.", "Second half. All paws were licked\nat the break. Conditions are perfect."),
                (CommentaryKind.SecondHalf, "넘어야 할 기록이 생겼습니다. 조금 전까지는 다 같이 평화로웠습니다.", "There is now a record to beat. It was peaceful while it lasted."),
                (CommentaryKind.SecondHalf, "작전 회의가 끝났습니다. 양 팀 모두 자기 꼬리에 대해 이야기했습니다.", "The team talks are over. Both teams discussed their own tails."),
                (CommentaryKind.SecondHalf, "후반을 시작합니다. 전반을 기억하는 선수는 아직 없습니다.", "The second half begins. No player appears to remember the first."),

                (CommentaryKind.Block, "막았습니다! 이 골목에는 주인이 있습니다.", "Denied! This alley has an owner."),
                (CommentaryKind.Block, "날아갑니다. 생각보다 멀리 갑니다.", "And away it goes. Farther than expected."),
                (CommentaryKind.Block, "{0} 선수, 통행료를 받았습니다.", "{0} collects the toll."),
                (CommentaryKind.Block, "돌아가는 길을 몸으로 안내했습니다. 친절합니다.", "Shown the way back, personally. Such service."),
                (CommentaryKind.Block, "{0} 선수, 문이었습니다. 방금 닫혔습니다.", "{0} was a door all along. The door is now closed."),
                (CommentaryKind.Block, "마음은 결승선에 있습니다. 몸은 방금 출발선 쪽으로 떠났습니다.", "The heart is at the finish line. The body has just left for the start."),
                (CommentaryKind.Block, "지나가겠다는 의견은 잘 들었습니다. 기각입니다.", "The request to pass has been reviewed. It was not approved."),

                (CommentaryKind.Shove, "{0} 선수, 양해를 구했습니다. 앞발로 구했습니다.", "{0} asked politely. With both paws."),
                (CommentaryKind.Shove, "비켜 달라는 말을 건너뛰었습니다. 시간이 아까웠나 봅니다.", "Skipped the \"excuse me.\"\nThere is a clock, after all."),
                (CommentaryKind.Shove, "길이 열렸습니다. 길 위에 있던 고양이는 저쪽에 있습니다.", "The way is clear. The cat who was in it is over there."),
                (CommentaryKind.Shove, "깃발을 든 채로 밀었습니다. 품위는 떨어뜨리지 않았습니다.", "A shove, with the flag still upright. Dignity intact."),
                (CommentaryKind.Shove, "수비가 한 마리 줄었습니다. 잠시 뒤에 다시 늘어납니다.", "One fewer defender. The number is expected to recover."),
                (CommentaryKind.Shove, "벽인 줄 알았는데 고양이였습니다. 고양이는 밀립니다.", "That looked like a wall. It was a cat. Cats can be moved."),

                (CommentaryKind.Charged, "모았습니다, 모았습니다, 보냈습니다!", "Winding up, winding up... and sent!"),
                (CommentaryKind.Charged, "저 정도면 옆 골목까지 갑니다.", "That one lands in the next alley over."),
                (CommentaryKind.Charged, "{0} 선수, 참았다가 한꺼번에 말했습니다.", "{0} saved it all up\nand said it at once."),
                (CommentaryKind.Charged, "발바닥에 기합이 들어갔습니다. 받는 쪽에는 예고가 없었습니다.", "Everything went into that paw. The recipient was not consulted."),

                (CommentaryKind.Whiff, "허공을 갈랐습니다. 허공은 무사합니다.", "A mighty swing at the air. The air is unharmed."),
                (CommentaryKind.Whiff, "아무도 없는 곳을 밀었습니다. 자신감은 좋았습니다.", "Shoved absolutely no one. The confidence was excellent."),
                (CommentaryKind.Whiff, "방금 것은 준비 운동이었다고 합니다.", "We are told that one was a warm-up."),
                (CommentaryKind.Whiff, "{0} 선수, 자세는 교과서입니다. 상대만 있었으면 실렸을 겁니다.", "Textbook form from {0}. All it lacked was an opponent."),
                (CommentaryKind.Whiff, "바람이 일었습니다. 덕분에 골목이 시원해졌습니다.", "A pleasant breeze. The alley is grateful."),
                (CommentaryKind.Whiff, "빗나간 것이 아닙니다. 조금 이른 것입니다.", "That was not a miss. That was early."),
                (CommentaryKind.Whiff, "닿지 않았습니다. 뜻은 전해졌습니다.", "No contact. The message got through."),

                (CommentaryKind.Clash, "머리와 머리가 만났습니다. 양쪽 다 양보가 없습니다.", "Head meets head. Neither side yields."),
                (CommentaryKind.Clash, "두 선수의 생각이 같았습니다. 그래서 둘 다 뒤로 갔습니다.", "Both cats had the same idea. Both are now going backward."),
                (CommentaryKind.Clash, "정면충돌입니다. 심판은 눈을 감고 있었습니다.", "Head-on. The referee had both eyes closed."),
                (CommentaryKind.Clash, "쿵 소리가 났습니다. 어느 쪽 머리인지는 조사 중입니다.", "There was a thud. We are looking into whose head it was."),
                (CommentaryKind.Clash, "무승부입니다. 이마는 양쪽 다 졌습니다.", "Call it a draw. Both foreheads lost."),
                (CommentaryKind.Clash, "골목은 넓습니다. 방금 두 선수는 그 사실을 쓰지 않았습니다.", "It is a wide alley. Neither cat used that information."),

                (CommentaryKind.OwnGoal, "밀었습니다! 그런데 방향이, 방향이 결승선 쪽입니다!", "A huge shove! Toward... the finish line!"),
                (CommentaryKind.OwnGoal, "상대를 도왔습니다. 스포츠 정신입니다.", "Helping the opponent along. True sportsmanship."),
                (CommentaryKind.OwnGoal, "{0} 선수의 힘은 진짜입니다. 방향은 힘이 정했습니다.", "{0}'s strength is real. The strength picked the direction."),
                (CommentaryKind.OwnGoal, "막으러 와서 배웅하고 갑니다. 정이 많은 선수입니다.", "Came to block, stayed to see them off. A warm-hearted athlete."),

                (CommentaryKind.Bowl, "한 마리로 두 마리를 치웠습니다. 계산이 맞습니다.", "One cat, two cats down. The math checks out."),
                (CommentaryKind.Bowl, "동료를 맞혔습니다. 사과는 경기 뒤에 하겠습니다.", "Hit a teammate. Apologies will follow the match."),
                (CommentaryKind.Bowl, "연쇄 충돌입니다. 골목에서는 이것을 협동이라고 부릅니다.", "A chain reaction. In this alley we call it teamwork."),
                (CommentaryKind.Bowl, "날아가던 고양이가 서 있던 고양이를 만났습니다. 둘은 아는 사이입니다.", "A flying cat met a standing cat. They know each other."),

                (CommentaryKind.Grit, "근성입니다! 세 번은 안 당합니다!", "That's grit! Not a third time!"),
                (CommentaryKind.Grit, "털이 섰습니다. 이제 아무도 못 막습니다.", "The fur is up. Nobody is stopping this cat now."),
                (CommentaryKind.Grit, "{0} 선수, 두 배로 커졌습니다. 전부 털입니다.", "{0} has doubled in size. It is all fur."),
                (CommentaryKind.Grit, "참을 만큼 참았다고 꼬리가 말하고 있습니다.", "Patience has run out. The tail said so."),

                (CommentaryKind.Cucumber, "오이입니다. 설명은 필요 없습니다.", "It's a cucumber. No further explanation needed."),
                (CommentaryKind.Cucumber, "오이는 그냥 누워 있었을 뿐입니다.", "The cucumber was simply lying there."),
                (CommentaryKind.Cucumber, "{0} 선수, 오이와 눈이 마주쳤습니다. 오이가 이겼습니다.", "{0} locked eyes with a cucumber. The cucumber won."),
                (CommentaryKind.Cucumber, "채소 한 개가 경기의 흐름을 바꿨습니다. 처음 있는 일은 아닙니다.", "One vegetable has turned the match. Not for the first time."),

                (CommentaryKind.OwnCucumber, "본인이 놓은 오이입니다. 본인도 몰랐던 것 같습니다.", "That was their own cucumber. A surprise to everyone involved."),
                (CommentaryKind.OwnCucumber, "함정은 완벽했습니다. 놓은 선수까지 속았습니다.", "A flawless trap. It fooled even its maker."),
                (CommentaryKind.OwnCucumber, "{0} 선수, 방금 그 오이와 초면이 아닙니다.", "{0} and that cucumber had met before."),

                (CommentaryKind.BoxCollapse, "길이 없으면 만듭니다. 상자는 잘못이 없습니다.", "No road? Make one. The boxes did nothing wrong."),
                (CommentaryKind.BoxCollapse, "상자가 무너졌습니다. 고양이 넷의 별장이 사라졌습니다.", "The boxes are down. Four cats just lost a summer home."),
                (CommentaryKind.BoxCollapse, "지름길이 생겼습니다. 골목 지도는 다시 그리겠습니다.", "A shortcut is born. We will have to redraw the map."),
                (CommentaryKind.BoxCollapse, "며칠을 쌓은 상자입니다. 치우는 데는 앞발 하나면 됐습니다.", "Those boxes took days to stack. One paw to unstack."),

                (CommentaryKind.Fall, "잠시 아래층에 다녀오겠습니다.", "A brief visit downstairs."),
                (CommentaryKind.Fall, "떨어졌습니다. 고양이라 괜찮습니다.", "Over the edge. It's a cat. It's fine."),
                (CommentaryKind.Fall, "{0} 선수, 높이를 직접 재러 갔습니다. 열정입니다.", "{0} has gone to measure the height\nin person. Such dedication."),
                (CommentaryKind.Fall, "발밑이 먼저 끝났습니다. 발은 끝까지 최선을 다했습니다.", "The ground ended first. The paws gave it everything."),

                (CommentaryKind.Vacuum, "청소기가 지나갑니다. 청소기는 누구의 편도 아닙니다.", "The vacuum passes through. The vacuum takes no sides."),
                (CommentaryKind.Vacuum, "{0} 선수, 탔습니다. 면허는 묻지 않겠습니다.", "{0} is aboard. We will not ask about the license."),
                (CommentaryKind.Vacuum, "경기 중에 골목이 깨끗해지고 있습니다. 규정 위반은 아닙니다.", "The alley is getting cleaner mid-match. The rules allow it."),
                (CommentaryKind.Vacuum, "달리는 고양이보다 앉아 있는 고양이가 빠릅니다. 문명입니다.", "The sitting cat is now faster\nthan the running cats. Civilization."),

                (CommentaryKind.Spring, "{0} 선수, 경기장을 위에서 보고 있습니다.", "{0} is now viewing\nthe match from above."),
                (CommentaryKind.Spring, "발판이 할 일을 했습니다. 이제 땅이 할 차례입니다.", "The springboard did its part. The ground is up next."),
                (CommentaryKind.Spring, "날았습니다. 고양이는 원래 조금 날 줄 압니다.", "Airborne.\nCats have always known how to fly a little."),
                (CommentaryKind.Spring, "이 높이에서는 아래의 다툼이 사소해 보입니다.", "From up there,\nour quarrels must look very small."),

                (CommentaryKind.Yarn, "털실에 맞았습니다. 부드러운 것치고는 단호했습니다.", "Struck by yarn. Soft, but firm."),
                (CommentaryKind.Yarn, "털실과 놀 시간이 아니었습니다. 털실의 생각은 달랐습니다.", "This was no time to play with yarn. The yarn disagreed."),
                (CommentaryKind.Yarn, "굴러온 털실이 박힌 고양이를 뺐습니다.", "A rolling ball of yarn gathers no moss. It gathered a cat."),
                (CommentaryKind.Yarn, "{0} 선수, 스웨터가 될 뻔했습니다.", "{0} was very nearly a sweater."),

                (CommentaryKind.Hazard, "지나가던 것에 치였습니다. 지나가던 것은 계속 지나갑니다.", "Hit by something passing through. It is still passing through."),
                (CommentaryKind.Hazard, "골목은 선수만의 것이 아니었습니다.", "The alley, it turns out, is shared."),
                (CommentaryKind.Hazard, "{0} 선수, 교통 상황을 몸으로 확인했습니다.", "{0} with a hands-on traffic report."),
                (CommentaryKind.Hazard, "이쪽은 경기 중인데 저쪽은 볼일 중이었습니다.", "We were having a match. It was running an errand."),

                (CommentaryKind.Nap, "{0} 선수, 자고 있습니다. 경기 중입니다.", "{0} is asleep. During the match."),
                (CommentaryKind.Nap, "수비수가 누웠습니다. 전술인지 낮잠인지 확인하겠습니다.", "A defender is lying down. Tactic or nap, we will confirm."),
                (CommentaryKind.Nap, "코 고는 소리가 들립니다. 중계석도 목소리를 낮추겠습니다.", "There is snoring. We will keep our voices down."),
                (CommentaryKind.Nap, "{0} 선수, 꿈에서는 이미 막았습니다.", "In the dream,\n{0} has already made the block."),

                (CommentaryKind.Rush, "십 초 남았습니다. 낮잠으로는 짧고, 골목으로는 깁니다.", "Ten seconds left. Short for a nap. Long for an alley."),
                (CommentaryKind.Rush, "마지막입니다. 지금부터는 꼬리까지 씁니다.", "This is it. From here on, even the tail is running."),
                (CommentaryKind.Rush, "시계가 붉어졌습니다. 선수들은 숫자를 읽지 못합니다.", "The clock has turned red. None of the players can read it."),
                (CommentaryKind.Rush, "골목이 조용해졌습니다. 참새들도 그만 먹고 보고 있습니다.", "A hush over the alley. Even the sparrows have stopped eating."),

                (CommentaryKind.Quiet, "지금 골목의 온도는 적당합니다. 낮잠에 적당합니다.", "Conditions in the alley are ideal. Ideal for napping."),
                (CommentaryKind.Quiet, "오늘 관중은 참새 여섯 마리입니다. 전석 매진입니다.", "Today's crowd: six sparrows. A full house."),
                (CommentaryKind.Quiet, "기록을 위해 말씀드립니다. 여기까지는 모두 계획대로라고 합니다.", "For the record,\nboth teams insist this is going to plan."),
                (CommentaryKind.Quiet, "이 골목의 최고 기록은\n어제 지나간 생선 트럭이 갖고 있습니다.", "The course record is held\nby yesterday's fish truck."),
                (CommentaryKind.Quiet, "중계석에 간식이 도착했습니다. 중계에는 지장이 없습니다.", "Snacks have reached the commentary box. Coverage will not be affected."),
                (CommentaryKind.Quiet, "심판은 어디에 있느냐는 문의가 많습니다. 저희도 찾고 있습니다.", "Many viewers ask where the referee is. We are looking too."),
                (CommentaryKind.Quiet, "이 대회의 역사는 깊습니다. 제1회입니다.", "This is a contest with a long history. It is the first one."),
                (CommentaryKind.Quiet, "수염은 경기 내내 앞을 향하고 있습니다. 진심이라는 뜻입니다.", "Whiskers forward the whole way. That means they are serious."),

                (CommentaryKind.Finish, "들어옵니다! 생선 깃발이 골목 끝에 닿았습니다!", "Across the line!\nThe fish flag reaches the end of the alley!"),
                (CommentaryKind.Finish, "뚫었습니다! 기록은 {1}초!", "Broken through! {1} seconds!"),
                (CommentaryKind.Finish, "{0} 선수, 도착했습니다. 왜 달렸는지는 잊은 표정입니다.", "{0} has arrived,\nand has clearly forgotten why."),
                (CommentaryKind.Finish, "{1}초입니다. 간식 봉지 소리를 들었을 때보다 조금 느립니다.", "{1} seconds. Only slightly slower\nthan for a rustling snack bag."),
                (CommentaryKind.Finish, "{0} 선수, 결승선을 지났습니다. 멈추는 법은 생각해 두지 않았습니다.", "{0} is over the line. Stopping was never part of the plan."),
                (CommentaryKind.Finish, "골목을 끝까지 갔습니다. 돌아오는 길은 아직 아무도 말하지 않았습니다.", "All the way to the end of the alley. Nobody has mentioned the way back."),

                (CommentaryKind.Held, "버텼습니다! 이 골목은 오늘도 통행금지입니다.", "They held! The alley stays closed today."),
                (CommentaryKind.Held, "시간이 다 됐습니다. 깃발은 결승선을 멀리서 봤습니다.", "Time. The flag got\na fine view of the finish line."),
                (CommentaryKind.Held, "수비 둘이 골목 하나를 지켰습니다. 골목은 고맙다는 말이 없습니다.", "Two cats guarded one alley. The alley has not said thank you."),
                (CommentaryKind.Held, "끝까지 안 비켰습니다. 고양이가 제일 잘하는 일입니다.", "They would not move. It is what cats do best."),

                (CommentaryKind.Overtake, "{1}초를 남기고 넘었습니다. 남은 시간은 낮잠에 쓰겠습니다.", "Past the record with {1} seconds left. They will be spent napping."),
                (CommentaryKind.Overtake, "기록선을 넘었습니다! 결승선은 다음 기회에 인사하겠습니다.", "Past the record! The finish line\nwill have to wait to be introduced."),
                (CommentaryKind.Overtake, "{0} 선수, 필요한 만큼만 달렸습니다. 고양이답습니다.", "{0} ran exactly as far as necessary. Very much a cat."),

                (CommentaryKind.CloseCall, "{1}초 차이! 수염 한 가닥 차이입니다!", "By {1} seconds! Won by a whisker!"),
                (CommentaryKind.CloseCall, "{1}초가 갈랐습니다. 눈을 감았다 뜨면 없어지는 시간입니다.", "Decided by {1} seconds. Blink, and that was it."),
                (CommentaryKind.CloseCall, "사진을 판독했습니다. 사진에는 엉덩이가 찍혔습니다.", "We checked the photo. It is a picture of a cat's behind."),

                (CommentaryKind.Lost, "기록은 졌고 구경은 이겼습니다. 다시 갑니다.", "Lost on the clock, won the crowd. Once more."),
                (CommentaryKind.Lost, "졌습니다. 다만 오늘 골목이 가장 시끄러웠던 순간은\n이 선수의 것이었습니다.", "A loss. But the loudest moment\nin the alley today belonged to this cat."),
                (CommentaryKind.Lost, "오늘은 여기까지입니다. 발바닥은 하나도 부끄럽지 않습니다.", "That's all for today. Those paws have nothing to be ashamed of."),
                (CommentaryKind.Lost, "상대의 발이 먼저였습니다. 착지는 이쪽이 더 예뻤습니다.", "The other side got there first. The landings were better on this side."),

                (CommentaryKind.Tie, "똑같습니다. 다시 재도 똑같습니다. 이제 재는 쪽을 의심하고 있습니다.", "A dead heat. We measured it twice. We now suspect the measuring."),
                (CommentaryKind.Tie, "두 팀이 사이좋게 같은 기록입니다. 사이는 좋지 않습니다.", "Both teams share the same record. They share nothing else."),
                (CommentaryKind.Tie, "비겼습니다. 판정단이 귀를 맞대고 회의 중입니다.", "A tie. The judges have put their ears together."),

                (CommentaryKind.Overtaken, "상대가 {1}초를 남기고 기록을 넘었습니다. 골목은 다음 도전을 받습니다.", "Our record fell with {1} seconds left. The alley is taking new challenges."),
                (CommentaryKind.Overtaken, "{0} 선수, 우리 기록을 지났습니다. 그 앞의 골목은 아직 비어 있습니다.", "{0} has gone past our record. The rest of the alley is still open."),
                (CommentaryKind.Overtaken, "기록이 넘어갔습니다. 다음에는 더 먼 곳에 놓겠습니다.", "The record has been passed. Next time we will leave it farther away."),

                // 온라인 경기의 사람 일. 떠난 사람을 탓하지 않고 일어난 일만 알린다.
                (CommentaryKind.RivalGone, "{0} 선수, 자리를 비웠습니다. 남은 경기는 AI 선수가 이어 뜁니다.", "{0} has left the alley. An AI cat will run the rest."),
                (CommentaryKind.RivalGone, "{0} 선수가 경기장을 나섰습니다. 그 자리는 AI 선수가 맡습니다.", "{0} has stepped out. An AI cat takes over that spot."),
                (CommentaryKind.RivalGone, "선수 교체입니다. {0} 선수의 자리에 AI 선수가 들어옵니다.", "A substitution. An AI cat comes in for {0}."),

                (CommentaryKind.HostGone, "방장과의 연결이 끊겼습니다. 남은 경기는 이 골목에서 따로 치릅니다.", "The link to the host is down. The match finishes here, on its own."),
                (CommentaryKind.HostGone, "연결이 끊겼습니다. 경기는 이 자리에서 끝까지 갑니다.", "The connection is lost. The match carries on here to the end."),
                (CommentaryKind.HostGone, "방장의 신호가 끊겼습니다. 여기서는 경기를 끝까지 이어갑니다.", "The host's signal is gone. Play goes on here to the finish."),

                (CommentaryKind.AllyGone, "우리 편 {0} 선수가 자리를 비웠습니다. 남은 경기는 AI 선수가 함께 뜁니다.", "Our teammate {0} has stepped out. An AI cat joins our side."),
                (CommentaryKind.AllyGone, "같은 편 {0} 선수가 경기장을 나섰습니다. 그 자리는 AI 선수가 맡습니다.", "{0}, on our side, has left. An AI cat takes over that spot."),
                (CommentaryKind.AllyGone, "우리 편의 선수 교체입니다. {0} 선수의 자리에 AI 선수가 들어옵니다.", "A substitution on our side. An AI cat comes in for {0}."),
            };
        }
    }
}
