using CatGames.CatMakja.Core;

namespace CatGames.CatMakja.Editor
{
    /// <summary>
    /// 흥분을 못 참는 캐스터의 중계 문구 (CommentaryTone.Excited). 사건마다 글의 수가 엄숙한 쪽(CommentaryLines)과 같고 지키는 규칙도 같다:
    /// 주머니 하나를 두 말투가 나눠 쓰므로 경기 도중에 말투를 바꿔도 번호가 어긋나지 않는다.
    /// </summary>
    internal static class ExcitedCommentaryLines
    {
        internal static (CommentaryKind Kind, string Korean, string English)[] Texts()
        {
            return new[]
            {
                (CommentaryKind.Opening, "왔습니다, 왔습니다! 고양이가! 네 마리나! 전부 다 왔습니다!", "They're here! Cats! Four of them! That's all the cats we have!"),
                (CommentaryKind.Opening, "안녕하십니까아! 아직 시작 안 했는데 벌써 목이 쉬었습니다!", "Hello, everyone! Nothing has happened yet\nand I've lost my voice!"),
                (CommentaryKind.Opening, "저 깃발 보이세요? 생선이에요! 생선이 그려져 있어요!", "Do you see that flag? It's a fish! They put a FISH on it!"),
                (CommentaryKind.Opening, "저 어젯밤에 한숨도 못 잤어요! 선수들은 열여섯 시간 잤답니다!", "I didn't sleep at all last night! The players slept sixteen hours!"),
                (CommentaryKind.Opening, "골목입니다! 그냥 골목이에요! 그런데 왜 이렇게 떨리죠?", "It's an alley! Just an alley! So why am I shaking?"),
                (CommentaryKind.Opening, "제1회입니다! 처음이에요! 그러니까 지금부터 전부 신기록입니다!", "It's the very first one! That means everything today is a record!"),

                (CommentaryKind.SecondHalf, "바뀌었어요! 막던 쪽이 뚫고 뚫던 쪽이 막아요! 저 헷갈려요!", "They switched!\nBlockers run, runners block! I'm so confused!"),
                (CommentaryKind.SecondHalf, "후반! 후반입니다! 저는 쉬는 시간에도 소리 질렀어요!", "Second half! Second half! I yelled straight through the break!"),
                (CommentaryKind.SecondHalf, "기록이 나왔어요! 저걸 넘으면 돼요! 말은 참 쉽죠?", "There's a record to beat! Just beat it! Easy for me to say!"),
                (CommentaryKind.SecondHalf, "다시 갑니다! 물 한 모금 마셨어요! 준비됐습니다!", "Here we go again! I had one sip of water! I'm ready!"),
                (CommentaryKind.SecondHalf, "아까 그 골목이에요! 그런데 느낌이 완전히 달라요!", "Same alley as before! And yet everything feels different!"),
                (CommentaryKind.SecondHalf, "이제 결판이 나요! 못 보겠어요! 아니, 볼 거예요!", "This settles it! I can't watch! No, wait, I'm watching!"),

                (CommentaryKind.Block, "막았어요! 막았습니다! 벽입니다! 털 난 벽이에요!", "Blocked! BLOCKED! It's a wall! A furry wall!"),
                (CommentaryKind.Block, "안 돼요! 못 가요! 지나갈 수가 없어요오!", "Nope! No way! Nobody's getting throoough!"),
                (CommentaryKind.Block, "{0} 선수! 저 앞발 보셨어요? 저는 봤어요! 두 번 볼래요!", "{0}! Did you see that paw? I did! I want to see it again!"),
                (CommentaryKind.Block, "어디 가세요? 거기 아니에요! 뒤로 가고 있어요!", "Where are you going? Not that way! That's backward!"),
                (CommentaryKind.Block, "쾅! 닫혔습니다! 골목 영업 끝났어요!", "SLAM! Closed! This alley is done for the day!"),
                (CommentaryKind.Block, "밀려나요, 밀려나요, 아직도 밀려나요! 어디까지 가요?", "Back, back, still going back! Where does it end?"),
                (CommentaryKind.Block, "{0} 선수가 해냈어요! 제가 다 뿌듯해요! 우리 안 친한데!", "{0} did it! I'm so proud! We've never even met!"),

                (CommentaryKind.Shove, "비켰어요! 아니, 비켜졌어요!", "They moved! Well, they WERE moved!"),
                (CommentaryKind.Shove, "뚫려요, 뚫려요! 길이 보여요! 제 눈에도 보여요!", "It's opening up! I can see the way! I can see it from here!"),
                (CommentaryKind.Shove, "{0} 선수, 밀었어요! 깃발 들고 밀었어요! 손이 몇 개예요?", "{0} shoved them! While holding the flag! How many paws is that?"),
                (CommentaryKind.Shove, "저리 가랍니다! 진짜로 저리 갔어요!", "That says \"go away\"! And they went away!"),
                (CommentaryKind.Shove, "우와, 우와, 우와! 죄송합니다! 말이 안 나와요!", "Whoa, whoa, WHOA! Sorry! I'm out of words!"),
                (CommentaryKind.Shove, "방금 저기 누가 있었거든요? 지금 없어요!", "Somebody was standing right there! Now nobody is!"),

                (CommentaryKind.Charged, "모은다, 모은다, 모은다... 터졌다아!", "Charging, charging, charging... BOOOOM!"),
                (CommentaryKind.Charged, "어디까지 날아가요? 누가 좀 세 주세요! 저 숫자 까먹었어요!", "How far is that? Somebody count! I forgot my numbers!"),
                (CommentaryKind.Charged, "{0} 선수! 저 작은 발에서 저런 게 나와요!", "{0}! All of THAT came out of that tiny paw!"),
                (CommentaryKind.Charged, "방금 바람이 여기까지 왔어요! 제 원고 날아갔습니다!", "I felt that one up here! There goes my script!"),

                (CommentaryKind.Whiff, "밀었습니다아아! 어디를요? 몰라요! 그래도 멋있었어요!", "What a shoooove! At what? No idea! Still looked amazing!"),
                (CommentaryKind.Whiff, "와, 저 힘! 맞았으면 큰일 났어요! 안 맞았지만요!", "The power! Imagine if that had landed! It didn't, but imagine!"),
                (CommentaryKind.Whiff, "저 소리 벌써 질렀는데! 괜찮아요! 또 지를게요!", "I already screamed! That's fine! I'll scream again!"),
                (CommentaryKind.Whiff, "{0} 선수! 공기가 완전히 겁먹었어요!", "{0}! The air is absolutely terrified!"),
                (CommentaryKind.Whiff, "아깝다! 아까워요! 발톱 하나만 길었어도!", "So close! One claw longer and that was it!"),
                (CommentaryKind.Whiff, "다음이에요! 다음 거예요! 저는 믿어요!", "The next one! It'll be the next one! I believe!"),
                (CommentaryKind.Whiff, "연습이죠? 연습 맞죠? 연습도 저렇게 열심히 해요!", "That was practice, right? Look how hard they practice!"),

                (CommentaryKind.Clash, "박았어요! 둘 다요! 똑같이요! 아야! 제가 다 아파요!", "They bonked! Both of them! Ow! I felt that!"),
                (CommentaryKind.Clash, "쿵! 들으셨어요? 저 소리 저 따라 할 수 있어요! 쿵!", "THUNK! Did you hear it? I can do it too! THUNK!"),
                (CommentaryKind.Clash, "안 비켜요! 저쪽도 안 비켜요! 저도 안 비킬래요!", "Neither one's moving! Then I'm not moving either!"),
                (CommentaryKind.Clash, "이마에 별! 별이 떴어요! 낮인데요!", "Stars! I see stars! It's the middle of the day!"),
                (CommentaryKind.Clash, "누가 이겼어요? 둘 다 굴러가요! 누가 이긴 거예요?", "Who won that? They're both rolling! Who WON?"),
                (CommentaryKind.Clash, "힘과 힘! 고집과 고집! 털과 털이에요!", "Strength on strength! Stubborn on stubborn! Fur on fur!"),

                (CommentaryKind.OwnGoal, "날렸다아! 간다, 간다, 어디 가요! 그쪽 아니에요! 그쪽은 골이에요!", "There it goes! Going, going... where? Not there! That's the finish!"),
                (CommentaryKind.OwnGoal, "너무 세요! 힘이 너무 세서 도와줘 버렸어요!", "Too strong! So strong it turned into a favor!"),
                (CommentaryKind.OwnGoal, "{0} 선수! 배송이 시작됐습니다! 빠른 배송이에요!", "{0}! That's a delivery! Express delivery!"),
                (CommentaryKind.OwnGoal, "어, 어, 어! 앞으로 갔어요! 상대가 앞으로 갔어요오!", "Uh, uh, UH! They went forward! You sent them FORWARD!"),

                (CommentaryKind.Bowl, "둘이요! 한 번에 둘이에요! 한 번 밀었는데 둘이라고요!", "TWO! Two at once! One shove and it got TWO!"),
                (CommentaryKind.Bowl, "부딪히고, 또 부딪히고, 다 굴러요! 골목이 굴러요!", "They hit, they hit again,\neverybody's rolling! The alley is rolling!"),
                (CommentaryKind.Bowl, "죄송합니다, 지나가는 고양이예요! 옆 고양이도 같이 갑니다!", "Coming through! Taking this other cat along too!"),
                (CommentaryKind.Bowl, "데굴데굴이에요! 이 말 중계에서 꼭 해 보고 싶었어요!", "Rolly-polly! I've always wanted to say that on air!"),

                (CommentaryKind.Grit, "털! 털! 털이 섰어요! 전부 섰어요! 보세요, 저도 섰습니다!", "Fur! FUR! It's all standing up! Look, mine too!"),
                (CommentaryKind.Grit, "화났어요! 진짜 화났어요! 다들 비키세요! 저도 비킬게요!", "Now they've done it! Everybody move! I'm moving too!"),
                (CommentaryKind.Grit, "{0} 선수가 커졌어요! 풍선이에요? 아니에요! 근성이에요!", "{0} got bigger! A balloon? No! That's GRIT!"),
                (CommentaryKind.Grit, "온다, 온다, 왔다아! 이건 아무도 못 막아요!", "It's coming, it's coming, it's HERE! Nobody stops this!"),

                (CommentaryKind.Cucumber, "오이다! 오이예요! 저도 놀랐어요! 저 지금 책상 위에 있습니다!", "CUCUMBER! It got me too! I'm standing on my desk!"),
                (CommentaryKind.Cucumber, "초록색! 길쭉한 거! 저거 뭐예요? 오이래요! 으아악!", "It's green! It's long! What IS it? A cucumber! Aaagh!"),
                (CommentaryKind.Cucumber, "{0} 선수 뛰었어요! 제가 본 것 중에 제일 높아요!", "{0} jumped! Highest I've ever seen! Over a vegetable!"),
                (CommentaryKind.Cucumber, "누가 저걸 저기 뒀어요! 너무해요! 너무 재밌어요!", "Who put that there? That's awful! That's wonderful!"),

                (CommentaryKind.OwnCucumber, "잠깐만요! 저거 본인 오이예요! 본인이 놨어요! 저 봤어요!", "Hold on! That's their own cucumber! They put it there! I saw it!"),
                (CommentaryKind.OwnCucumber, "{0} 선수, 까먹었어요! 저도 까먹고 있었어요! 우리 똑같아요!", "{0} forgot! So did I! We're the same!"),
                (CommentaryKind.OwnCucumber, "함정이 너무 좋았어요! 너무 잘 만들었어요! 그게 문제예요!", "The trap was too good! That's the whole problem! Too good!"),

                (CommentaryKind.BoxCollapse, "우르르르! 무너져요! 길이에요! 길이 생겼어요!", "Crash, rumble, crash! It's down! It's a road! We have a road!"),
                (CommentaryKind.BoxCollapse, "상자가 날아가요! 하나만 저 주세요! 들어가고 싶어요!", "Boxes everywhere! Save me one! I want to sit in it!"),
                (CommentaryKind.BoxCollapse, "저걸 부숴요? 저걸요? 부쉈어요오!", "Through THAT? They're going through it? They went THROUGH!"),
                (CommentaryKind.BoxCollapse, "저기 막힌 데 아니었어요? 이제 아니에요!", "Wasn't that blocked? Not anymore!"),

                (CommentaryKind.Fall, "떨어졌... 괜찮아요? 괜찮대요! 휴우! 심장이야!", "They fell! Are they okay? They're okay! Phew! My heart!"),
                (CommentaryKind.Fall, "발밑! 발밑이요! 아아, 제가 조금 늦었습니다!", "Watch your step! Your step! Ohh, I said it too late!"),
                (CommentaryKind.Fall, "{0} 선수가 사라졌어요! 어디... 저기 있다! 손 흔들어요!", "{0} is gone! Where... there! Down there! Hi!"),
                (CommentaryKind.Fall, "고양이는 착지합니다! 봐요! 했어요! 완벽해요!", "Cats always land! Watch! See? Perfect landing!"),

                (CommentaryKind.Vacuum, "청소기예요! 위이이잉! 온다! 도망쳐요! 저도 도망칠래요!", "The vacuum! VRRRRR! It's coming! Run! I'm running too!"),
                (CommentaryKind.Vacuum, "{0} 선수가 탔어요! 타도 되는 거였어요? 저도 탈래요!", "{0} is riding it! You can RIDE those? I want a turn!"),
                (CommentaryKind.Vacuum, "빨라요! 깨끗해요! 빠르고 깨끗해요!", "It's fast! It's clean! It's fast AND clean!"),
                (CommentaryKind.Vacuum, "비켜요, 비켜! 저 동그란 건 브레이크가 없어요!", "Out of the way! That round thing has no brakes!"),

                (CommentaryKind.Spring, "뿅! 날았어요! 안 내려와요! 아직도 안 내려와요!", "BOING! Up they go! Not coming down! Still not coming down!"),
                (CommentaryKind.Spring, "{0} 선수랑 눈이 마주쳤어요! 여기 담장 위인데요!", "I just made eye contact with {0}! And I'm up on a wall!"),
                (CommentaryKind.Spring, "고양이가 납니다! 여러분, 고양이가 난다고요!", "The cat is flying! Everyone! The cat is FLYING!"),
                (CommentaryKind.Spring, "높다, 높다, 높다! 이제 내려온다아!", "High, higher, HIGHER! And here comes the ground!"),

                (CommentaryKind.Yarn, "털실이 굴러요! 데굴, 데굴, 명중이에요!", "Yarn on the loose! Rolling, rolling... direct hit!"),
                (CommentaryKind.Yarn, "저거 놀아도 되는 거 아니었어요? 무서운 거였어요!", "I thought yarn was for playing! Yarn is SCARY!"),
                (CommentaryKind.Yarn, "{0} 선수가 감겼어요! 포근해 보여요! 부러워요!", "{0} is all wrapped up! Looks cozy! I'm jealous!"),
                (CommentaryKind.Yarn, "피해요! 털실이에요! 아, 늦었다! 포근하게 맞았어요!", "Dodge! It's yarn! Too late! What a cozy way to go!"),

                (CommentaryKind.Hazard, "방금 뭐예요? 뭐가 지나갔어요? 엄청 컸어요!", "What was that? Something went by! Something BIG!"),
                (CommentaryKind.Hazard, "조심하라고 했는데! 제가 속으로 했어요! 죄송해요!", "I said watch out! In my head! I'm so sorry!"),
                (CommentaryKind.Hazard, "{0} 선수! 옆을 봐요! 옆을... 네, 그거였어요!", "{0}! Look left! No, look... yes, that! That was it!"),
                (CommentaryKind.Hazard, "골목이 공격해요! 골목도 선수였어요!", "The alley is fighting back! The alley is playing too!"),

                (CommentaryKind.Nap, "자요! 자고 있어요! 이 소리에도 자요! 대단해요!", "They're asleep! Through all this yelling! Incredible!"),
                (CommentaryKind.Nap, "{0} 선수, 일어나요! 아니다, 깨우지 마요! 너무 귀여워요!", "Wake up, {0}! No, wait, don't! It's too cute!"),
                (CommentaryKind.Nap, "누웠어요! 경기 중에 누웠어요! 저 저거 해 보고 싶었어요!", "Lying down! Mid-match! That's my dream!"),
                (CommentaryKind.Nap, "쉿! 쉬이잇! 제가 제일 시끄럽네요! 죄송합니다!", "Shh! SHHHH! Oh, that's me! I'm the loud one! Sorry!"),

                (CommentaryKind.Rush, "십 초! 십 초! 숨을 못 쉬겠어요! 누가 저 대신 좀 쉬어 주세요!", "Ten seconds! TEN! I can't breathe! Somebody breathe for me!"),
                (CommentaryKind.Rush, "빨간색이에요! 시계가 빨개요! 저도 빨개요!", "It's red! The clock is red! I'm red too!"),
                (CommentaryKind.Rush, "어떡해, 어떡해! 다 됐어요! 거의 다 됐어요!", "Oh no, oh no! It's almost over! It's almost OVER!"),
                (CommentaryKind.Rush, "지금이에요! 지금 다 쓰세요! 남기지 마세요!", "NOW! Use everything! Don't save any for later!"),

                (CommentaryKind.Quiet, "조용해요! 조용하니까 더 떨려요! 제가 좀 떠들게요!", "It's quiet! Quiet makes it worse! I'll do the talking!"),
                (CommentaryKind.Quiet, "참새 여러분! 거기 잘 보여요? 저도 잘 보여요!", "Hello, sparrows! Good view over there? Mine's great!"),
                (CommentaryKind.Quiet, "아무 일도 없어요! 그런데 왜 이렇게 재밌죠?", "Nothing is happening! Why is it still so exciting?"),
                (CommentaryKind.Quiet, "저 꼬리 좀 보세요! 방금 살랑했어요! 살랑!", "Look at that tail! It swished! Just now! Swish!"),
                (CommentaryKind.Quiet, "간식이 왔는데 못 먹겠어요! 눈을 뗄 수가 없어요!", "My snack is here and I can't eat it! I can't look away!"),
                (CommentaryKind.Quiet, "저 사실 오늘이 첫 중계예요! 티 나요?", "This is my first broadcast ever! Can you tell?"),
                (CommentaryKind.Quiet, "다들 눈치 봐요! 누가 먼저예요? 누구예요?", "They're sizing each other up! Who's first? Who is it?"),
                (CommentaryKind.Quiet, "발소리 들려요? 안 들리죠? 고양이니까요!", "Can you hear the footsteps? No? Because they're cats!"),

                (CommentaryKind.Finish, "들어온다, 들어온다, 들어왔다! 생선! 깃발! 생서어언!", "They're coming, they're coming,\nthey're IN! Fish! Flag! FIIISH!"),
                (CommentaryKind.Finish, "{1}초! {1}초예요! 제가 쟀어요! 시계가 쟀어요!", "{1} seconds! {1} SECONDS! I timed it! The clock did!"),
                (CommentaryKind.Finish, "{0} 선수! 해냈어요! 저 우는 거 아니에요! 털 들어간 거예요!", "{0} did it! I'm not crying! There's fur in my eye!"),
                (CommentaryKind.Finish, "끝까지 갔어요! 정말 끝까지요! 끝이 저기였어요!", "All the way! The whole alley! They found the end of it!"),
                (CommentaryKind.Finish, "만세! 만세에! 담장에서 떨어질 뻔했어요!", "Hooray! HOORAAAY! I almost fell off the wall!"),
                (CommentaryKind.Finish, "{0} 선수, 안 멈춰요! 이제 멈춰도 돼요! 들려요?", "{0} isn't stopping! You can stop now! Can you hear me?"),

                (CommentaryKind.Held, "버텼어요! 버텼습니다! 끝까지 버텼어요오!", "They held! They HELD! All the way to the end!"),
                (CommentaryKind.Held, "못 지나가요! 오늘은 안 돼요! 내일도 몰라요!", "Nobody gets by! Not today! Maybe not tomorrow!"),
                (CommentaryKind.Held, "땡! 시간 끝! 골목 만세! 수비 만세!", "DING! Time's up! Hooray for the alley! Hooray for the blockers!"),
                (CommentaryKind.Held, "저 둘 좀 보세요! 둘이서 골목을 다 막았어요!", "Look at those two! Two cats plugged a whole alley!"),

                (CommentaryKind.Overtake, "넘었어요! {1}초 남기고 넘었어요! 저 시계 봤어요!", "Past it! With {1} seconds left! I was watching the clock!"),
                (CommentaryKind.Overtake, "기록선 밟았다! 넘었다! 이거예요, 이거!", "On the line! Over the line! That's it! THAT'S IT!"),
                (CommentaryKind.Overtake, "{0} 선수, 딱 거기까지! 딱 거기면 됐어요!", "{0}, right there! Right there is all it takes!"),

                (CommentaryKind.CloseCall, "{1}초! {1}초 차이요! 저 방금 눈 깜빡였어요! 못 봤어요!", "{1} seconds! Only {1}! I blinked! I missed it!"),
                (CommentaryKind.CloseCall, "수염이에요! 수염만큼이에요! 수염 만세!", "By a whisker! An actual whisker! Hooray for whiskers!"),
                (CommentaryKind.CloseCall, "누가 빨랐어요? {1}초래요! 그게 얼마나 짧은지 아세요? 벌써 지났어요!", "By {1} seconds! Do you know\nhow short that is? It's already gone!"),

                (CommentaryKind.Lost, "졌어요! 그런데 저 왜 박수 치고 있죠? 멋있었으니까요!", "We lost! So why am I clapping? Because that was great!"),
                (CommentaryKind.Lost, "한 번 더! 한 번 더 해요! 저 시간 많아요!", "Again! Let's go again! I've got all day!"),
                (CommentaryKind.Lost, "크으! 그래도 아까 그 장면! 저 집에 가서 또 얘기할 거예요!", "Ohhhh! But that one play! I'm telling everyone at home!"),
                (CommentaryKind.Lost, "괜찮아요! 저 목소리 남았어요! 다음 판 것도 있어요!", "It's okay! I saved some voice! There's enough for the next one!"),

                (CommentaryKind.Tie, "똑같아요! 똑같다고요! 이런 게 돼요?", "It's the same! The exact SAME! Can that even happen?"),
                (CommentaryKind.Tie, "둘 다요! 둘 다예요! 아니, 잠깐, 둘 다 아니에요?", "It's both! Both of them! Wait, or is it neither?"),
                (CommentaryKind.Tie, "다시 재요! 똑같아요! 한 번 더! 또 똑같아요오!", "Measure again! Same! Once more! STILL the same!"),

                (CommentaryKind.Overtaken, "넘어갔어요! {1}초 남기고요! 다음엔 우리가 더 멀리 가요!", "They passed us! With {1} seconds left! Next time we go farther!"),
                (CommentaryKind.Overtaken, "{0} 선수가 넘었어요! 괜찮아요! 기록은 또 세우면 돼요!", "{0} is past our record! It's okay! We'll set another one!"),
                (CommentaryKind.Overtaken, "으아! 기록이 넘어갔어요! 저 벌써 다음 판 생각해요!", "Aaah! There goes our record! I'm already thinking about the next match!"),

                (CommentaryKind.RivalGone, "{0} 선수가 자리를 비웠어요! 여기서부터는 AI 선수가 이어 뛰어요!", "{0} stepped away! An AI cat is running it from here!"),
                (CommentaryKind.RivalGone, "어, {0} 선수가 안 보여요! AI 선수가 대신 뜁니다!", "Oh, {0} is gone! An AI cat is filling in!"),
                (CommentaryKind.RivalGone, "선수 교체예요! {0} 선수 자리에 AI 선수가 들어와요!", "Substitution! An AI cat is in for {0}!"),

                (CommentaryKind.HostGone, "앗, 방장과 끊겼어요! 그래도 끝까지 뛰어요!", "Whoa, we lost the host! We're still running to the end!"),
                (CommentaryKind.HostGone, "연결이 끊겼어요! 남은 경기는 여기서 마저 해요!", "The connection dropped! We'll finish the rest right here!"),
                (CommentaryKind.HostGone, "방장의 신호가 사라졌어요! 경기는 여기서 계속돼요!", "The host's signal is gone! The match keeps going here!"),

                (CommentaryKind.AllyGone, "우리 편 {0} 선수가 자리를 비웠어요! AI 선수가 같이 뛰어요!", "Our teammate {0} stepped away! An AI cat is on our side now!"),
                (CommentaryKind.AllyGone, "어, 같은 편 {0} 선수가 안 보여요! AI 선수가 대신 뜁니다!", "Oh, our teammate {0} is gone! An AI cat is filling in!"),
                (CommentaryKind.AllyGone, "우리 편 선수 교체예요! {0} 선수 자리에 AI 선수가 들어와요!", "Substitution on our side! An AI cat is in for {0}!"),
            };
        }
    }
}
